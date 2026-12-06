using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.Serialization;
using VRC.Dynamics;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual), RequireComponent(typeof(VRCPickup)), RequireComponent(typeof(Rigidbody)), RequireComponent(typeof(SphereCollider)), DefaultExecutionOrder(100)]
    public class GolfBallController : UdonSharpBehaviour
    {
        #region Public Settings

        [OpenPuttDescription("Controls the golf ball's physics - rolling, bouncing off walls and slopes, ground snapping, respawning when it leaves the course, and being picked up or thrown by the player.")]
        [OpenPuttFoldoutGroup("References")]
        public GolfClub club;

        [OpenPuttFoldoutGroup("References")]
        [FormerlySerializedAs("puttSync")]
        public OpenPuttSync openPuttSync;

        [OpenPuttFoldoutGroup("References")]
        public VRCPickup pickup;
        [OpenPuttFoldoutGroup("References")]
        public GolfBallStartLineController startLine;
        [OpenPuttFoldoutGroup("References")]
        public MaterialPropertyBlock materialPropertyBlock;
        [OpenPuttFoldoutGroup("References")]
        public MaterialPropertyBlock ghostMaterialPropertyBlock;

        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Identifies a wall collider for bouncing")]
        public PhysicMaterial wallMaterial;

        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Identifies whether the ball stopped on the course")]
        public PhysicMaterial floorMaterial;

        [OpenPuttFoldoutGroup("References")]
        public PlayerManager playerManager;

        [OpenPuttFoldoutGroup("References")]
        [SerializeField]
        private TrailRenderer trail;

        [OpenPuttFoldoutGroup("References")]
        public Rigidbody ballRigidbody;

        [OpenPuttFoldoutGroup("References")]
        [SerializeField]
        private SphereCollider ballCollider;

        [Space]
        [OpenPuttFoldoutGroup("General Settings")]
        [Tooltip("Let players pick up their ball any time it's not moving")]
        public bool allowBallPickup;

        [OpenPuttFoldoutGroup("General Settings")]
        [Tooltip("Let players pick up the ball when not playing a course and it's not moving")]
        public bool allowBallPickupWhenNotPlaying = true;

        [OpenPuttFoldoutGroup("General Settings")]
        [Tooltip("Let players hit the ball while it's moving (default off: only when not playing a course)")]
        public bool allowBallHitWhileMoving;

        [Space]
        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Gravity direction applied to the ball")]
        public Vector3 gravityDirection = Vector3.down;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Gravity strength applied to the ball. Overwritten from Physics.gravity at Start, so this is only the value used before that or if the project gravity is unset")]
        public float gravityMagnitude = 9.81f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("Caps spin (Magnus) force to this fraction of ball weight - stops backspin shots looping. 1 = matches gravity (max float), lower = less float/curve")]
        public float maxLiftGravityFraction = 0.85f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0, .5f), Tooltip("Rolling drag force on floors with no friction set on their physic material (drag areas and the dev menu override it)")]
        public float defaultBallDrag = .055f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0, 1), Tooltip("Overrides the default drag above")]
        public float ballDragOverride = 0;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Air resistance - helps the ball slow down in the air and on the ground")]
        public bool enableAirResistance = true;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, .2f), Tooltip("Below this speed (m/s) the ball counts as 'not moving' and stops after the time below")]
        public float minBallSpeed = 0.03f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, .2f), Tooltip("Below this speed (m/s) a hit ball counts as 'not moving'")]
        public float minBallHitSpeed = 0.1f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("How long the ball can keep rolling below the minimum speed")]
        public float minBallSpeedMaxTime = 1f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("How long a ball can roll before auto-stopping (seconds)")]
        public float maxBallRollingTime = 30f;

        [Space]
        [OpenPuttFoldoutGroup("Ball Physics")]
        [SerializeField, Min(0f), Tooltip("Extra buffer for the grounded check (meters)")]
        float groundRaycastDistance = 0.02f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [SerializeField, Min(0f), Tooltip("How far below the ball the snapping probe looks for the surface to hold it against (meters). Keep this close to the grounded check above - a longer reach holds the ball against floors it has already left, over edges and steps")]
        float groundSnappingProbeDistance = 0.02f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(-1, 10), Tooltip("Consecutive grounded frames before script-driven ground snapping engages, so a just-landed ball's bounce plays out first. -1 turns snapping off entirely (pure Unity physics), 0 = snap immediately, higher = longer grace. Wired to the dev-menu 'ball snapping' slider")]
        public int snapMinGroundedSteps = 3;

        public int DefaultSnapMinGroundedSteps { get; private set; }

        [OpenPuttFoldoutGroup("Ball Physics")]
        [SerializeField]
        LayerMask groundSnappingProbeMask = -1;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Probe along the surface the ball last touched instead of straight down, so banked tracks, walls and loops still read as ground. On a flat course the two directions are the same and nothing changes")]
        public bool enableSurfaceRelativeGround = true;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0, 10), Tooltip("Physics steps the probe can miss before the ball forgets the surface it was on and goes back to probing straight down. Too high and a ball that left a banked track keeps probing sideways")]
        public int surfaceNormalResetSteps = 3;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Sweep the ball's path each step to catch SetGravity zones it moved clean past. Unity only samples trigger overlap once per physics step, so a hard shot can cross a thin plane without ever registering inside it and no trigger fires at all. Only runs on steps where the ball moved further than its own width")]
        public bool enableForceZoneSweep = true;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [SerializeField, Tooltip("Layers the force-zone sweep looks on. Leave as Everything unless force zones live on a known layer")]
        LayerMask forceZoneSweepMask = -1;

        [Space]
        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Master toggle for script-driven wall bounces. Off = pure Unity physics, which won't bounce slow balls off walls at all. Wall hit sounds still play either way")]
        public bool enableWallReflections = true;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0.1f, 1f), Tooltip("Fraction of speed kept on a dead-on wall hit, for walls that don't set their own. Shallow hits keep more, because only the part of the velocity driving into the wall is damped. Capped at 1 so a bounce can never hand the ball energy")]
        public float wallBounceSpeedMultiplier = 0.8f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Tooltip("Let a wall with a physic material on it set its own bounce from that material's Bounciness, instead of every wall in the world sharing the value above. Note that a material with Bounciness left at 0 then means a dead wall - if your walls already carry materials for friction, they'll stop bouncing until you set a bounciness on them. Turn this off to go back to one value for everything")]
        public bool useSurfaceBounciness = true;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0, 0.5f)]
        [Tooltip("How much of the bounce back off a wall is bled off. 0 = full bounce, 0.5 = half of it lost so the ball runs along the wall more")]
        public float wallBounceDeflection = .1f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("If a wall contact's normal points this far upwards it's the ball landing on top of the wall, not hitting its side, so no bounce is applied. 0.5≈60° from vertical")]
        public float wallBounceHeightIgnoreAmount = 0.5f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 5f), Tooltip("How fast a moving collider has to be driving into the ball before it counts as an obstacle hitting it rather than a surface carrying it (m/s, measured in the mover's own frame). Covers the step where the ball first lands on a moving platform, before the ground probe has recognised it. Too high and slow blades stop bouncing the ball")]
        public float movingObstacleHitSpeed = 0.5f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("How much of the lift a moving obstacle puts into a grounded ball is cancelled, so spinning blades and bumpers shove it along the floor instead of off it. 0 = raw bounce, 1 = the bounce is flattened onto the surface the ball is rolling on. Only applies to obstacles that are actually moving")]
        public float movingObstacleGroundHold = 0.8f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("How steeply a bounce has to climb before ground snapping is suspended to let PhysX arc it. Fraction of the bounce speed that has to point against gravity - 0 suspends on any upward bounce at all, 0.3≈17° above level. Too low and every graze off a moving obstacle drops the ball out of snapping")]
        public float snapSuspendUpwardFraction = 0.3f;

        [Space]
        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 2f), Tooltip("How hard spin grabs the ground when the ball lands from a flight, so backspin checks it up. Scaled by the floor's friction relative to the default drag. 0 = spin does nothing on landing")]
        public float landingSpinGrip = 0.8f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("Share of the spin each landing uses up")]
        public float landingSpinUsed = 0.7f;

        [OpenPuttFoldoutGroup("Ball Physics")]
        [Range(0f, 1f), Tooltip("Seconds in the air before touching down counts as a landing, so small hops off bumps don't use the spin")]
        public float landingSpinMinAirTime = 0.15f;

        [Space]
        [OpenPuttFoldoutGroup("Respawn Settings")]
        [Tooltip("Send the ball to its respawn position if it stops outside a course")]
        public bool respawnAutomatically = true;

        [OpenPuttFoldoutGroup("Respawn Settings")]
        [Tooltip("World-space respawn position if the ball stops off-course")]
        public Vector3 respawnWorldPosition = Vector3.positiveInfinity;

        /// Gravity as it was when the respawn position was recorded, so a respawn restores that spot's gravity.
        private Vector3 respawnGravityDirection = Vector3.down;
        private float respawnGravityMagnitude = 9.81f;

        private bool HasRespawnPosition => !float.IsPositiveInfinity(respawnWorldPosition.x);

        public Vector3 CurrentPosition
        {
            get => Time.inFixedTimeStep && Utilities.IsValid(ballRigidbody) && !ballRigidbody.isKinematic ? ballRigidbody.position : transform.position;
            set => ballRigidbody.position = value;
        }

        public bool BallIsMoving
        {
            set
            {
                var localPlayerIsOwner = this.LocalPlayerOwnsThisObject();
                var ballWasMoving = _ballMoving;

                // Store the new value
                _ballMoving = value;

                // Shot is over - don't let leftover spin carry into whatever happens next (pickup/throw, re-hit, etc)
                if (ballWasMoving && !_ballMoving)
                    _currentSpin = Vector3.zero;

                if (resetBallTimers)
                {
                    timeNotMoving = 0f;
                    timeMoving = 0f;
                }
                else
                {
                    resetBallTimers = true;
                }

                _UpdateBallState(localPlayerIsOwner);

                // Tells the players golf club to update its current state
                if (Utilities.IsValid(club))
                    club._RefreshState();

                // Only the owner of the ball can run physics on it (everyone else should only receive ObjectSync updates)
                if (!localPlayerIsOwner)
                {
                    _ballMoving = false;
                    _SetEnabled(false);
                    return;
                }

                _SetEnabled(_ballMoving);

                if (!ballWasMoving && _ballMoving)
                {
                    var handler = EventHandler;
                    if (Utilities.IsValid(handler))
                        handler.OnPlayerBallStartedMoving(playerManager.Owner);
                }

                if (ballWasMoving && !_ballMoving)
                {
                    _StopRollingSound();

                    var handler = EventHandler;
                    if (Utilities.IsValid(handler))
                        handler.OnPlayerBallStopped(playerManager.Owner);

                    // Finish a max score course before the respawn checks below, same as if it had ended on the hit
                    if (Utilities.IsValid(playerManager))
                        playerManager._OnBallStopped();

                    // Only auto-complete/respawn when the ball came to rest on its own. If it "stopped"
                    // because the player grabbed it (pickedUpByPlayer), skip this or we'd drop the shoulder
                    // pickup and teleport the ball away the instant they grab a moving ball.
                    if (!pickedUpByPlayer && Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.CurrentCourse) && playerManager.CurrentCourse.courseType == CourseType.DrivingRangeDistance)
                    {
                        var course = playerManager.CurrentCourse;

                        playerManager._OnCourseFinished(course, null, CourseState.Completed);

                        // Driving ranges are always replayable - there's no "complete once" state for them,
                        // so always restart the course rather than leaving CurrentCourse as null
                        playerManager._OnCourseStarted(course);
                        _RespawnBall();
                    }
                    else if (!pickedUpByPlayer && Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.CurrentCourse) && playerManager.CurrentCourse.courseType == CourseType.DrivingRangeWithTargets)
                    {
                        _RespawnBall();
                    }
                    else if (respawnAutomatically)
                    {
                        var ballIsInValidPosition = Utilities.IsValid(playerManager) && (!Utilities.IsValid(playerManager.CurrentCourse) || playerManager.IsOnTopOfCurrentCourse(CurrentPosition));
                        if (ballIsInValidPosition)
                        {
                            if (!pickedUpByPlayer)
                            {
                                // Ball stopped on top of a course - save this position so we can respawn here if needed
                                _SetRespawnPosition(CurrentPosition);
                            }
                        }
                        else if (HasRespawnPosition)
                        {
                            // If the ball is already sitting at the respawn position it's stuck off-course - moving it there again is a no-op, so skip the noise
                            var alreadyAtRespawnPosition = Vector3.Distance(ballRigidbody.position, respawnWorldPosition) < 0.01f;

                            // It is not on top of a course floor so move it to the previous position
                            _SetPosition(respawnWorldPosition);
                            _RestoreRespawnGravity();

                            if (!alreadyAtRespawnPosition)
                            {
                                // Play the reset noise
                                var sfx = SfxController;
                                if (Utilities.IsValid(sfx))
                                    sfx.PlayBallResetSoundAtPosition(respawnWorldPosition);

                                // Only show the notification for normal courses - driving ranges reset constantly by design
                                if (!hasShownOffCourseResetNotification && Utilities.IsValid(playerManager.CurrentCourse) && playerManager.CurrentCourse.courseType == CourseType.Standard)
                                {
                                    var notifications = NotificationsController;
                                    if (Utilities.IsValid(notifications))
                                    {
                                        notifications.Callout(Callouts.BallOffCourseReset, Networking.LocalPlayer.playerId);
                                        hasShownOffCourseResetNotification = true;
                                    }
                                }
                            }
                        }
                    }

                    if (!ballRigidbody.isKinematic)
                    {
                        // Stop the ball moving
                        ballRigidbody.velocity = Vector3.zero;
                        ballRigidbody.angularVelocity = Vector3.zero;
                        ballRigidbody.WakeUp();
                    }

                    lastFramePosition = ballRigidbody.position;
                    lastFrameVelocity = Vector3.zero;
                }
            }
            get => _ballMoving;
        }

        private bool _ballMoving = false;

        public bool pickedUpByPlayer { get; private set; }

        /// <summary>
        /// True while tracking a moving ball from the shoulder pickup without grabbing it.
        /// </summary>
        [HideInInspector]
        public bool trackingMovingBall;

        [HideInInspector]
        public int currentOwnerHideOverride;

        public float BallWeight
        {
            get => ballRigidbody.mass;
            set => ballRigidbody.mass = value;
        }

        public float BallFriction
        {
            get => ballCollider.material.dynamicFriction;
            set => ballCollider.material.dynamicFriction = value;
        }

        public float BallDrag
        {
            get => ballDragOverride;
            set => ballDragOverride = value;
        }

        public float BallAngularDrag
        {
            get => _ballAngularDrag;
            set
            {
                _ballAngularDrag = value;
                _ApplyRotationMode();
            }
        }

        [OpenPuttFoldoutGroup("Ball Physics")]
        [SerializeField, Tooltip("0 = rotation is frozen and faked from how far the ball moved. Above 0 hands rotation to PhysX and uses this as the rigidbody's angular drag - needs ball friction above 0 or the ball won't spin up")]
        private float _ballAngularDrag = 0f;

        /// True when PhysX drives the ball's rotation instead of the faked roll
        private bool UseRealRotation => _ballAngularDrag > 0f;

        public float DefaultBallWeight { get; private set; }
        public float DefaultBallFriction { get; private set; }
        public float DefaultBallDragOverride { get; private set; }
        public float DefaultBallAngularDrag { get; private set; }
        public float BallCurrentSpeed => Utilities.IsValid(ballRigidbody) && !ballRigidbody.isKinematic ? ballRigidbody.velocity.magnitude : 0;

        /// Speculative collides early; maybe use it at rest/high speed and dynamic while moving?
        public CollisionDetectionMode collisionType
        {
            get => ballRigidbody.collisionDetectionMode;
            set => ballRigidbody.collisionDetectionMode = value;
        }

        [OpenPuttFoldoutGroup("Debug")]
        public bool ballGroundedDebug = false;

        [OpenPuttFoldoutGroup("Debug")]
        [Tooltip("Colours the ball by whether ground snapping is currently armed - green while it's holding the ball down, red while it isn't - and draws the ground probes in the scene view. Green/red ray = the surface-relative cast hit/missed, yellow = the normal it picked up (points back up the green ray on flat ground), magenta = where the straight-down fallback would go, cyan/grey = that fallback actually cast and hit/missed. Only the green and yellow rays show on a flat course, because that's the only cast that happens there")]
        public bool ballSnapDebug = false;

        [Space]
        [OpenPuttFoldoutGroup("Rolling Sound")]
        [SerializeField, Tooltip("Looping audio source on the ball used for the rolling sound")]
        private AudioSource rollingAudioSource;

        [OpenPuttFoldoutGroup("Rolling Sound")]
        [SerializeField, Range(0.5f, 20f), Tooltip("Ball speed (m/s) at which the rolling sound hits full volume/pitch")]
        private float rollingSoundMaxSpeed = 6f;

        [OpenPuttFoldoutGroup("Rolling Sound")]
        [SerializeField, Range(0f, 1f), Tooltip("Rolling sound volume at max speed")]
        private float rollingSoundMaxVolume = 0.6f;

        [OpenPuttFoldoutGroup("Rolling Sound")]
        [SerializeField, Tooltip("Pitch at min speed (x) and max speed (y)")]
        private Vector2 rollingSoundPitchRange = new Vector2(0.8f, 1.4f);

        [OpenPuttFoldoutGroup("Rolling Sound")]
        [SerializeField, Range(1f, 30f), Tooltip("How fast the rolling volume eases in/out (units/sec)")]
        private float rollingSoundFade = 6f;

        #endregion

        #region Internal Vars

        /// How long the ball has been rolling (to stop it if it rolls too long)
        private float timeMoving;

        /// How long the ball has been rolling slowly (to bring it to a stop)
        private float timeNotMoving;

        /// Last frame's velocity, for reflecting off walls
        private Vector3 lastFrameVelocity;

        /// External force-zone pushes applied next FixedUpdate
        private Vector3 pendingExternalForce;

        private Vector3 lastFramePosition;

        private float lastKnownGroundFriction = 0;

        private int insideGravityZones = 0;

        /// Zone that controls gravity while the ball is inside several, so an overlapping zone can't flip it mid-bend
        [HideInInspector]
        public GolfBallForceZone activeGravityZone;

        /// Club velocity to apply next FixedUpdate
        private Vector3 requestedBallVelocity = Vector3.zero;

        public bool OnGround => stepsOnGround > 1;

        /// The surface the snap probe found last time it ran. Written only by HandleGroundSnapping, so the
        /// crest test compares against the previous snapping step rather than whatever the ball brushed past.
        private Vector3 lastGroundContactNormal = Vector3.up;

        /// Ground normal from the last grounded probe. Kept apart from the snap's crest normal above so the
        /// stuck-on-slope check still reads a live normal when snapping is switched off. Doubles as the
        /// ball's local "up" - see <see cref="SurfaceUp"/>.
        private Vector3 lastProbedGroundNormal = Vector3.up;

        /// Collider the last grounded probe landed on - tells a platform the ball rides from an obstacle hitting it.
        private Collider lastGroundCollider;

        /// Physics steps since a ground probe last hit anything. Times out a stale surface normal so a ball
        /// that left a banked track doesn't keep probing sideways forever.
        private int stepsSinceGroundProbeHit;

        /// False until the snap has two consecutive armed steps to compare the crest test against.
        private bool snapCrestNormalValid;

        /// Gravity as it was last step, for spotting a force zone swapping it out from under the ball.
        private Vector3 lastStepGravityDirection = Vector3.down;

        /// Reused by the force-zone sweep so a fast shot doesn't allocate every physics step
        private RaycastHit[] forceZoneSweepHits;

        /// The ball's local "up": the surface it last touched, or gravity's up once that's gone stale. The
        /// floor-vs-wall checks read this instead of -gravityDirection so they keep working past vertical.
        private Vector3 SurfaceUp => enableSurfaceRelativeGround && !surfaceFrameStale ? lastProbedGroundNormal : -gravityDirection;

#if UNITY_EDITOR
        /// What the last ground probe did, replayed in the scene view by LateUpdate: 0 nothing yet, 1 the
        /// surface cast hit, 2 it missed and the fallback wasn't worth casting, 3 the gravity fallback hit,
        /// 4 the fallback missed too.
        private int debugProbeResult;

        /// Direction and hit distance as they were at cast time, so the replay can't drift from the real cast
        private Vector3 debugProbeDirection;
        private float debugProbeHitDistance;
#endif

        /// World radius and scale ratio, read once per physics step since lossyScale is an extern call
        private float stepBallRadius;
        private float stepBallScaleRatio = 1f;

        /// Set by a teleport so the surface frame falls back to gravity until the ball touches ground again
        private bool surfaceFrameStale;

        private float timeFlying = 0;
        int stepsOnGround;

        /// Counts physics steps off the ground. Forced to -1 after a wall bounce or throw, but a grounded
        /// step resets it to 0 before the snap reads it, so stepsOnGround is what actually holds snapping off.
        int stepsInAir;
        private bool resetBallTimers = true;

        private float defaultGravityMagnitude = 9.81f;

        /// World gravity as it was at Start, restored when the ball leaves the last force zone
        private Vector3 defaultGravityDirection = Vector3.down;

        /// Furthest the ball got from where it was hit
        private float lastHitMaxDistance = 0;

        /// Total distance the ball travelled on its last hit
        private float lastHitTravelDistance = 0;

        public BodyMountedObject shoulderPickup => playerManager.IsInLeftHandedMode ? playerManager.openPutt.rightShoulderPickup : playerManager.openPutt.leftShoulderPickup;

        private VRC_Pickup.PickupHand ballHeldInHand = VRC_Pickup.PickupHand.None;

        private VRC_Pickup.PickupHand shoulderBallHeldInHand = VRC_Pickup.PickupHand.None;

        private Vector3 _currentSpin = Vector3.zero;

        /// Gravity direction the stored spin is aligned to
        private Vector3 _prevGravityDirection = Vector3.down;

        public bool isHeldInTeleporter { get; set; }

        /// Last course this ball was placed on a start pad for - used to put the player back on a driving range
        /// after a respawn, as respawning doesn't go through the start pad drop
        private CourseManager lastStartPadCourse;

        /// Converts ball speed (m/s) to an audio volume scale
        private const float VelocityToAudioScale = 14.285714f;

        /// SFX controller, or null when the playerManager/openPutt/sfxController chain isn't fully wired yet
        private SFXController SfxController =>
            Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt) && Utilities.IsValid(playerManager.openPutt.sfxController)
                ? playerManager.openPutt.sfxController
                : null;

        /// Notifications controller, or null when the playerManager/openPutt/notifications chain isn't fully wired yet
        private OpenPuttNotifications NotificationsController =>
            Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt) && Utilities.IsValid(playerManager.openPutt.notifications)
                ? playerManager.openPutt.notifications
                : null;

        /// Only show the off-course reset notification once per session so it doesn't nag on every stray shot
        private bool hasShownOffCourseResetNotification = false;

        /// True only when the playerManager/openPutt chain is wired up and debug mode is on
        private bool DebugMode => Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt) && playerManager.openPutt.debugMode;

        /// Event handler, or null when the playerManager/openPutt/eventHandler chain isn't fully wired yet
        private OpenPuttEventHandler EventHandler =>
            Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt) && Utilities.IsValid(playerManager.openPutt.eventHandler)
                ? playerManager.openPutt.eventHandler
                : null;

        #endregion

        void Start()
        {
            gravityMagnitude = Physics.gravity.magnitude;
            defaultGravityMagnitude = Physics.gravity.magnitude;

            // Init gravity direction from Physics.gravity (a force zone can override it later)
            gravityDirection = Physics.gravity.sqrMagnitude > 0f ? Physics.gravity.normalized : Vector3.down;
            defaultGravityDirection = gravityDirection;

            // Seed from gravity, not Vector3.up - the slope-stop check reads these before anything writes them
            lastGroundContactNormal = -gravityDirection;
            lastProbedGroundNormal = -gravityDirection;
            lastStepGravityDirection = gravityDirection;

            forceZoneSweepHits = new RaycastHit[8];

            DefaultSnapMinGroundedSteps = snapMinGroundedSteps;

            pickedUpByPlayer = false;
            BallIsMoving = false;

            if (!Utilities.IsValid(wallMaterial))
                OpenPuttUtils.LogError(this, "Cannot detect walls! Please assign a wall PhysicMaterial to this ball!");

            if (!Utilities.IsValid(floorMaterial))
                OpenPuttUtils.LogError(this, "Cannot detect floors! Please assign a floor PhysicMaterial to this ball!");

            if (!Utilities.IsValid(openPuttSync))
                openPuttSync = GetComponent<OpenPuttSync>();

            if (!Utilities.IsValid(ballRigidbody))
                ballRigidbody = GetComponent<Rigidbody>();
            if (!Utilities.IsValid(ballCollider))
                ballCollider = GetComponent<SphereCollider>();
            if (!Utilities.IsValid(pickup))
                pickup = GetComponent<VRCPickup>();
            if (!Utilities.IsValid(trail))
                trail = GetComponent<TrailRenderer>();

            if (Utilities.IsValid(ballRigidbody))
            {
                DefaultBallWeight = BallWeight;
                DefaultBallFriction = BallFriction;
                DefaultBallDragOverride = BallDrag;
                DefaultBallAngularDrag = BallAngularDrag;
                ballRigidbody.maxAngularVelocity = 300f;
                _ApplyRotationMode();
            }

            lastFramePosition = ballRigidbody.position;

            SendCustomEventDelayedSeconds(nameof(_Disable), 1f);
        }

        public void _Disable()
        {
            enabled = false;
        }

        public void _SetEnabled(bool enabled)
        {
            if (enabled)
            {
                if (!this.LocalPlayerOwnsThisObject() || !Utilities.IsValid(ballRigidbody))
                {
                    this.enabled = false;
                    return;
                }
            }

            this.enabled = enabled;
        }

#if UNITY_EDITOR
        /// Replays the last ground probe in the scene view. The whole method sits inside the guard, not just
        /// its body - UdonSharp strips UNITY_EDITOR* defines for a real build, so this stops existing as an
        /// Udon event there rather than shipping as one that dispatches every frame to do nothing.
        private void LateUpdate()
        {
            if (!ballSnapDebug || debugProbeResult == 0) return;

            // Drawn from the rendered transform rather than the physics position the casts actually fired
            // from - interpolation puts those up to a whole fixed step apart, several ball widths at speed
            var origin = transform.position;
            var distance = BallWorldRadius + groundRaycastDistance * BallScaleRatio;
            var surfaceHit = debugProbeResult == 1;

            Debug.DrawRay(origin, debugProbeDirection * distance, surfaceHit ? Color.green : Color.red);

            // The gravity ray only says anything once the ball's frame has tilted off gravity - before that
            // it's the same line as the surface cast. Magenta = never cast, cyan/grey = cast and hit/missed
            if (Vector3.Dot(SurfaceUp, -gravityDirection) <= .999f)
            {
                var fallbackColor = Color.magenta;
                if (debugProbeResult == 3) fallbackColor = Color.cyan;
                else if (debugProbeResult == 4) fallbackColor = Color.grey;

                Debug.DrawRay(origin, gravityDirection * distance, fallbackColor);
            }

            if (surfaceHit || debugProbeResult == 3)
            {
                var hitDirection = surfaceHit ? debugProbeDirection : gravityDirection;
                Debug.DrawRay(origin + hitDirection * debugProbeHitDistance, lastProbedGroundNormal * BallWorldRadius, Color.yellow);
            }
        }
#endif

        private void FixedUpdate()
        {
            stepBallRadius = BallWorldRadius;
            stepBallScaleRatio = ballCollider.radius > 0.0001f ? stepBallRadius / ballCollider.radius : 1f;

            // Re-normalize each step in case a force zone or runtime change set a non-unit vector
            gravityDirection = gravityDirection.sqrMagnitude > 0f ? gravityDirection.normalized : Vector3.down;

            // Before the swap check, so a zone found this step isn't noticed a step late
            if (enableForceZoneSweep && BallIsMoving && !pickedUpByPlayer)
                SweepForMissedForceZones();

            // Surface frame is left alone through a swap - the ball is still on the same ramp, only gravity moved
            if (DebugMode && Vector3.Dot(lastStepGravityDirection, gravityDirection) < .985f)
                OpenPuttUtils.Log(this, $"Gravity swapped to {gravityDirection} mag={gravityMagnitude:F1} zones={insideGravityZones} active={(Utilities.IsValid(activeGravityZone) ? activeGravityZone.name : "none")} at {CurrentPosition} vel={ballRigidbody.velocity} grounded={stepsOnGround} normal={lastProbedGroundNormal}");

            lastStepGravityDirection = gravityDirection;

            if (pickedUpByPlayer)
                return;

            // Freeze the ball position without going kinematic
            if (!BallIsMoving)
                FreezeBall();

            if (!BallIsMoving && requestedBallVelocity != Vector3.zero)
            {
                BallIsMoving = true;
            }

            if (BallIsMoving)
            {
                // If the rigidbody fell asleep, reapply last frame's velocity to wake it
                if (ballRigidbody.IsSleeping() && lastFrameVelocity != Vector3.zero)
                    ballRigidbody.velocity = lastFrameVelocity;

                // If the ball has been hit
                if (requestedBallVelocity.magnitude > .001f)
                {
                    // Reset velocity of ball
                    ballRigidbody.velocity = requestedBallVelocity;

                    // Consume the hit event
                    requestedBallVelocity = Vector3.zero;

                    lastHitMaxDistance = 0;
                    lastHitTravelDistance = 0;

                    // Reset time counters
                    timeNotMoving = 0f;
                    timeMoving = 0f;
                }

                UpdatePhysicsState();

                if (Utilities.IsValid(playerManager.CurrentCourse))
                    timeMoving += Time.deltaTime;

                // If the ball is moving super slowly - count it as "not moving" and increment the timer
                if (ballRigidbody.velocity.magnitude < minBallSpeed)
                    timeNotMoving += Time.deltaTime;
                else
                    timeNotMoving = 0;

                var ballRollingForTooLong = timeMoving > maxBallRollingTime;
                var ballRollingTooSlowForTooLong = timeNotMoving >= minBallSpeedMaxTime;

                if (ballRollingForTooLong || ballRollingTooSlowForTooLong)
                {
                    if (OnGround)
                    {
                        // If the ball is currently rolling down a slope
                        var floorDotRelativeToGravity = Vector3.Dot(lastProbedGroundNormal, -gravityDirection);
                        if (floorDotRelativeToGravity < .99f)
                        {
                            // If we have been stuck on this slope for too long force ball stop so player can hit it
                            if (timeNotMoving > minBallSpeedMaxTime * 2f)
                            {
                                BallIsMoving = false;

                                if (DebugMode)
                                    OpenPuttUtils.Log(this, "Ball is on a slope and appears to be stuck here - allow player to hit it again");
                            }
                            else
                            {
                                // Prevent timers from being reset
                                resetBallTimers = false;
                                // Don't stop the ball from moving (people hate it stopping on slopes)
                                BallIsMoving = true;

                                if (DebugMode)
                                    OpenPuttUtils.Log(this, $"Ball would have stopped but it is on a slope - keep moving until we reach a flat surface. (FloorNormal.Dot={floorDotRelativeToGravity})");
                            }
                        }
                        else
                        {
                            BallIsMoving = false;
                        }
                    }
                    else
                    {
                        BallIsMoving = false;
                    }
                }
                else if (!pickedUpByPlayer && !UseRealRotation && OnGround)
                {
                    // Fake ball roll based on distance travelled. MoveRotation so it keeps the interpolation
                    var directionOfTravel = ballRigidbody.position - lastFramePosition;
                    var rotationAxis = Vector3.Cross(SurfaceUp, directionOfTravel);
                    if (rotationAxis.sqrMagnitude > 1e-12f)
                    {
                        var angle = directionOfTravel.magnitude * Mathf.Rad2Deg / stepBallRadius;
                        ballRigidbody.MoveRotation((Quaternion.AngleAxis(angle, rotationAxis.normalized) * ballRigidbody.rotation).normalized);
                    }
                }
            }
            else
            {
                FreezeBall();
            }

            if (BallIsMoving)
            {
                if (!HasRespawnPosition || openPuttSync.originalPosition == respawnWorldPosition)
                {
                    if (Physics.Raycast(ballRigidbody.position, gravityDirection, out var hit, 10f, groundSnappingProbeMask, QueryTriggerInteraction.Ignore))
                    {
                        _SetRespawnPosition(hit.point);
                    }
                }

                var distanceFromRespawnPos = Vector3.Distance(ballRigidbody.position, respawnWorldPosition);
                lastHitMaxDistance = Mathf.Max(lastHitMaxDistance, distanceFromRespawnPos);

                var distanceTravelledThisFrame = Vector3.Distance(ballRigidbody.position, lastFramePosition);
                lastHitTravelDistance += distanceTravelledThisFrame;
            }

            if (ballRigidbody.isKinematic)
                lastFrameVelocity = (ballRigidbody.position - lastFramePosition) / Time.deltaTime;
            else
                lastFrameVelocity = ballRigidbody.velocity;

            lastFramePosition = ballRigidbody.position;

            _UpdateRollingSound();
            _UpdateTrailRendererWidth();

            // Keep PuttSync watching while the ball is live - it only sends when remotes would drift
            var sendFastPositionSync = currentOwnerHideOverride > 0 || BallIsMoving || (Utilities.IsValid(startLine) && startLine.gameObject.activeSelf);
            if (Utilities.IsValid(openPuttSync) && sendFastPositionSync)
                openPuttSync._RequestFastSync();
        }

        public void _OnBallDroppedOnPad(CourseManager courseThatIsBeingStarted, CourseStartPosition position)
        {
            if (!Utilities.IsValid(courseThatIsBeingStarted))
            {
                OpenPuttUtils.LogError(position, $"Player tried to start a course but a CourseStartPosition({(Utilities.IsValid(position) && Utilities.IsValid(position.name) ? position.name : "null")}) is missing a reference to its CourseManager!");
                return;
            }

            startLine.SetEnabled(false);

            _SetPosition(position.transform.position);

            StopBallVelocity();

            // New course starts the ball on world gravity, whatever the last hole left it on
            _ResetGravity();

            _SetRespawnPosition(position.transform.position);

            lastStartPadCourse = courseThatIsBeingStarted;

            if (Utilities.IsValid(playerManager))
                playerManager._OnCourseStarted(courseThatIsBeingStarted);

            _UpdateBallState(this.LocalPlayerOwnsThisObject());

            // Force a sync to make sure ball syncs to the pad fully
            openPuttSync._RequestFastSync(forceSync: true);
        }

        public override void OnPickup()
        {
            if (Utilities.IsValid(playerManager) && !playerManager.BallVisible)
                playerManager.BallVisible = true;

            playerManager._RequestSync(syncNow: true);

            var ballShoulderPickup = shoulderPickup;
            ballHeldInHand = Utilities.IsValid(pickup) ? pickup.currentHand : VRC_Pickup.PickupHand.None;
            shoulderBallHeldInHand = Utilities.IsValid(ballShoulderPickup) ? ballShoulderPickup.heldInHand : VRC_Pickup.PickupHand.None;

            StopBallVelocity();

            lastFramePosition = CurrentPosition;
            lastFrameVelocity = Vector3.zero;

            // In hand the ball can be carried anywhere, so nothing a zone set still applies
            _ResetGravity();
            ForgetSurfaceFrame();

            pickedUpByPlayer = true;

            // Picking the ball up usually means the player is done with this shot/course - if clubs other than
            // the putter aren't allowed off course, swap them back to it now rather than waiting for their next swing
            if (Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.golfClub))
                playerManager.golfClub._ResetToPutterIfNotAllowedOffCourse();

            if (ballHeldInHand != VRC_Pickup.PickupHand.None && ballHeldInHand != shoulderBallHeldInHand)
            {
                if (Utilities.IsValid(ballShoulderPickup) && Utilities.IsValid(ballShoulderPickup.pickup))
                    ballShoulderPickup.tempDisableAttachment = true;
            }

            if (Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt))
            {
                if (!playerManager.openPutt.hasUsedGolfBall)
                {
                    playerManager.openPutt.hasUsedGolfBall = true;
                    if (Utilities.IsValid(playerManager.openPutt.uiController))
                        playerManager.openPutt.uiController.UpdateButtonStates();
                }

                if (Utilities.IsValid(playerManager.openPutt.openPuttPortableScoreboard))
                    playerManager.openPutt.openPuttPortableScoreboard.golfBallHeldByPlayer = true;
            }

            BallIsMoving = false;

            startLine.SetEnabled(true);

            _SetEnabled(true);

            _UpdateBallState(this.LocalPlayerOwnsThisObject());

#if !OPENPUTT_DEMO_MODE
            RequestSerialization();
#endif
        }

        public override void OnDrop()
        {
            if (Utilities.IsValid(playerManager) && !playerManager.BallVisible)
                playerManager.BallVisible = true;

            playerManager._RequestSync();

            var ballShoulderPickup = shoulderPickup;
            var currentBallHeldInHand = Utilities.IsValid(pickup) ? pickup.currentHand : VRC_Pickup.PickupHand.None;
            var currentShoulderBallHeldInHand = Utilities.IsValid(ballShoulderPickup) ? ballShoulderPickup.heldInHand : VRC_Pickup.PickupHand.None;

            pickedUpByPlayer = false;
            if (Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt) && Utilities.IsValid(playerManager.openPutt.openPuttPortableScoreboard))
                playerManager.openPutt.openPuttPortableScoreboard.golfBallHeldByPlayer = false;

            // Guard against re-entrant OnDrop() calls after a slingshot throw drops the remaining pickup
            if (ballHeldInHand == VRC_Pickup.PickupHand.None && shoulderBallHeldInHand == VRC_Pickup.PickupHand.None)
                return;

            // Slingshot throw: both ball and shoulder were held and one was just released
            var slingshotActive = Networking.LocalPlayer.IsUserInVR() &&
                                  ballHeldInHand != VRC_Pickup.PickupHand.None &&
                                  shoulderBallHeldInHand != VRC_Pickup.PickupHand.None &&
                                  ((currentBallHeldInHand != VRC_Pickup.PickupHand.None) != (currentShoulderBallHeldInHand != VRC_Pickup.PickupHand.None));

            if (!slingshotActive && startLine.StartDropAnimation(CurrentPosition))
            {
                if (DebugMode)
                    OpenPuttUtils.Log(this, "Player dropped ball near a start pad.. moving to the start of a course");
                ballHeldInHand = Utilities.IsValid(pickup) ? pickup.currentHand : VRC_Pickup.PickupHand.None;
                shoulderBallHeldInHand = Utilities.IsValid(ballShoulderPickup) ? ballShoulderPickup.heldInHand : VRC_Pickup.PickupHand.None;
                return;
            }

            // Player did not drop ball on a start pad and are currently playing a course
            if (Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt) && Utilities.IsValid(playerManager.CurrentCourse))
            {
                if (playerManager.CurrentCourse.courseType != CourseType.Standard && !slingshotActive)
                {
                    if (DebugMode)
                        OpenPuttUtils.Log(this, "Player dropped ball away from driving range start pad - marking driving range as completed");
                    playerManager._OnCourseFinished(playerManager.CurrentCourse, null, CourseState.Completed);
                }
                else if (!slingshotActive && HasRespawnPosition)
                {
                    if (DebugMode)
                        OpenPuttUtils.Log(this, "Player dropped ball away from a start pad.. moving ball back to last valid position.");

                    BallIsMoving = false;

                    // Put the ball back where it last stopped on the course so the player can continue
                    _SetPosition(respawnWorldPosition);
                    _RestoreRespawnGravity();

                    // Play the reset noise
                    var sfx = SfxController;
                    if (Utilities.IsValid(sfx))
                        sfx.PlayBallResetSoundAtPosition(respawnWorldPosition);

                    pickedUpByPlayer = false;

                    ballHeldInHand = Utilities.IsValid(pickup) ? pickup.currentHand : VRC_Pickup.PickupHand.None;
                    shoulderBallHeldInHand = Utilities.IsValid(ballShoulderPickup) ? ballShoulderPickup.heldInHand : VRC_Pickup.PickupHand.None;
                    return;
                }
                else
                {
                    // We don't know where to put the ball - skip the current course
                    playerManager._OnCourseFinished(playerManager.CurrentCourse, null, CourseState.Skipped);
                }
            }

            var pickupHand = currentShoulderBallHeldInHand != VRC_Pickup.PickupHand.None ? currentShoulderBallHeldInHand : currentBallHeldInHand;
            if (pickupHand == VRC_Pickup.PickupHand.None)
                pickupHand = shoulderBallHeldInHand != VRC_Pickup.PickupHand.None ? shoulderBallHeldInHand : ballHeldInHand;

            var hand = pickupHand == VRC_Pickup.PickupHand.Left ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand;

            var offset = playerManager.openPutt.controllerTracker.CalculateLocalOffsetFromWorldPosition(hand, ballRigidbody.worldCenterOfMass);
            var lastHeldFrameVelocity = playerManager.openPutt.controllerTracker.GetVelocityAtOffset(hand, offset);

            if (Networking.LocalPlayer.IsUserInVR() && ballHeldInHand != VRC_Pickup.PickupHand.None)
            {
                if (slingshotActive)
                {
                    ballShoulderPickup.tempDisableAttachment = false;

                    if (Utilities.IsValid(ballShoulderPickup.pickup) && currentShoulderBallHeldInHand != VRC_Pickup.PickupHand.None)
                        ballShoulderPickup.pickup.Drop();

                    if (Utilities.IsValid(pickup) && currentBallHeldInHand != VRC_Pickup.PickupHand.None)
                        pickup.Drop();

                    var flingDir = ballShoulderPickup.transform.position - transform.position;
                    var playerHeight = Networking.LocalPlayer.GetAvatarEyeHeightAsMeters();

                    var velocityScale = Mathf.Clamp01(flingDir.magnitude / playerHeight) * 50f;
                    lastHeldFrameVelocity = flingDir.normalized * velocityScale;

                    var sfx = SfxController;
                    if (Utilities.IsValid(sfx))
                        sfx.PlayBallHitSoundAtPosition(CurrentPosition, lastHeldFrameVelocity.magnitude * VelocityToAudioScale / 4f);
                }
            }
            else
            {
                if (Networking.LocalPlayer.IsUserInVR())
                    lastHeldFrameVelocity *= pickup.ThrowVelocityBoostScale;
            }

            // Switch ball physics on
            BallIsMoving = true;

            // Hold snapping off for a step so a thrown ball can bounce instead of being stuck to the floor
            stepsInAir = -1;

            // Apply velocity of the ball that we saw last frame so players can throw the ball
            if (lastHeldFrameVelocity.magnitude > .001f || ballHeldInHand != VRC_Pickup.PickupHand.None)
            {
                requestedBallVelocity = lastHeldFrameVelocity.Sanitized();
                ballHeldInHand = VRC_Pickup.PickupHand.None;
                shoulderBallHeldInHand = VRC_Pickup.PickupHand.None;
            }
        }

        /// <summary>
        /// Called by external scripts when the ball has been picked up
        /// </summary>
        public void _OnScriptPickup()
        {
            // Picking the ball up usually means the player is done with this shot/course - if clubs other than
            // the putter aren't allowed off course, swap them back to it now rather than waiting for their next swing
            if (Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.golfClub))
                playerManager.golfClub._ResetToPutterIfNotAllowedOffCourse();

            var onCourse = Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.CurrentCourse);
            var onStandardCourse = onCourse && playerManager.CurrentCourse.courseType == CourseType.Standard;

            var courseIsActivelyPlaying = onStandardCourse &&
                                          playerManager.courseStates[playerManager.CurrentCourse.holeNumber] == CourseState.Playing &&
                                          playerManager.courseScores[playerManager.CurrentCourse.holeNumber] > 0;

            if (courseIsActivelyPlaying)
            {
                var ballShoulderPickup = shoulderPickup;
                if (Utilities.IsValid(ballShoulderPickup))
                    ballShoulderPickup.tempDisableAttachment = true;

                trackingMovingBall = true;

                if (Utilities.IsValid(startLine))
                    startLine.SetEnabled(true);

                // Undo openPuttSync's hand-sync mode from the same broadcast - ball isn't really held
                if (Utilities.IsValid(openPuttSync))
                    openPuttSync.SendCustomEventDelayedFrames(nameof(OpenPuttSync._OnScriptDrop), 1);

                return;
            }

            OnPickup();
        }

        /// <summary>
        /// Called by the shoulder mount when the player presses Use while holding/tracking the ball on their shoulder.
        /// Skips the course currently being played and brings the ball back to the shoulder mount.
        /// </summary>
        public void _OnScriptUse()
        {
            if (!Utilities.IsValid(playerManager) || !Utilities.IsValid(playerManager.CurrentCourse))
                return;

            playerManager._SkipCurrentCourse();

            trackingMovingBall = false;

            var ballShoulderPickup = shoulderPickup;
            if (Utilities.IsValid(ballShoulderPickup))
                ballShoulderPickup.tempDisableAttachment = false;

            OnPickup();
        }

        /// <summary>
        /// Called by external scripts when the ball has been dropped
        /// </summary>
        public void _OnScriptDrop()
        {
            // Only tracking a moving ball - just clean that up, nothing was actually held
            if (trackingMovingBall)
            {
                trackingMovingBall = false;

                var ballShoulderPickup = shoulderPickup;
                if (Utilities.IsValid(ballShoulderPickup))
                    ballShoulderPickup.tempDisableAttachment = false;

                // Start line hides itself once the ball is no longer held/tracked
                return;
            }

            OnDrop();
        }

        public void _RespawnBall()
        {
            // Force the ball out of the player's hand/shoulder mount so it doesn't just get dragged back out of position
            if (Utilities.IsValid(pickup) && pickup.IsHeld)
                pickup.Drop();

            var ballShoulderPickup = shoulderPickup;
            if (Utilities.IsValid(ballShoulderPickup) && Utilities.IsValid(ballShoulderPickup.pickup) && ballShoulderPickup.pickup.IsHeld)
                ballShoulderPickup.pickup.Drop();

            var respawnPos = respawnWorldPosition;

            BallIsMoving = false;

            _RestoreRespawnGravity();

            _SetPosition(respawnPos);

            _SetRespawnPosition(respawnPos);

            // Throwing/dropping the ball off a driving range ends that course (OnDrop), but respawning doesn't go
            // through a start pad so nothing puts them back on it - restore it here or they're stuck off-course
            // with no club choice. Only driving ranges - a finished hole shouldn't restart itself.
            if (Utilities.IsValid(playerManager) && !Utilities.IsValid(playerManager.CurrentCourse) &&
                Utilities.IsValid(lastStartPadCourse) && lastStartPadCourse.IsDrivingRange)
            {
                // The respawn position can drift away from this course's floor for unrelated reasons (e.g. ground
                // snapping while the ball was in flight elsewhere) - only restart the course if we're still on it,
                // otherwise we'd flag the ball as playing a course it isn't physically on and get stuck resetting forever
                if (playerManager.IsOnTopOfCourse(lastStartPadCourse, respawnPos))
                {
                    if (DebugMode)
                        OpenPuttUtils.Log(this, $"Ball respawned with no current course - restarting course {lastStartPadCourse.holeNumber}");

                    playerManager._OnCourseStarted(lastStartPadCourse);
                }
                else
                {
                    lastStartPadCourse = null;
                }
            }
        }

        /// <param name="teleport">Tells remotes to snap instead of smoothing across the jump - pass false for per-frame animated moves</param>
        public void _SetPosition(Vector3 worldPos, bool teleport = true)
        {
            ballRigidbody.position = worldPos;
            lastFramePosition = worldPos;

            if (!teleport) return;

            ForgetSurfaceFrame();

            // A teleport out of a zone may never fire its exit, which would leave it holding gravity
            activeGravityZone = null;

            if (!Utilities.IsValid(openPuttSync)) return;

            // Transform too, so the flagged packet can't go out before physics has moved it
            transform.position = worldPos;
            openPuttSync._FlagDiscontinuity();
        }

        public void _SetRespawnPosition(Vector3 pos)
        {
            respawnWorldPosition = pos;

            // Recorded with the position - a respawn point on a ceiling has to come back upside-down
            respawnGravityDirection = gravityDirection;
            respawnGravityMagnitude = gravityMagnitude;

            if (DebugMode)
                OpenPuttUtils.Log(this, $"Ball respawn position is now {respawnWorldPosition} gravity={respawnGravityDirection} mag={respawnGravityMagnitude:F1}");
        }

        public void _RespawnBallWithErrorNoise()
        {
            // If the ball is already sitting at the respawn position, it's stuck off-course - respawning is a no-op, so skip the noise or it'll spam on every retrigger
            var wasAlreadyAtRespawnPosition = HasRespawnPosition && Vector3.Distance(ballRigidbody.position, respawnWorldPosition) < 0.01f;

            _RespawnBall();

            if (wasAlreadyAtRespawnPosition)
                return;

            // Only play the reset noise if the player is actually partway through a course
            if (!Utilities.IsValid(playerManager) || !Utilities.IsValid(playerManager.CurrentCourse))
                return;

            var sfx = SfxController;
            if (Utilities.IsValid(sfx))
                sfx.PlayBallResetSoundAtPosition(respawnWorldPosition);

            // Only show the notification for normal courses - driving ranges reset constantly by design
            if (!hasShownOffCourseResetNotification && playerManager.CurrentCourse.courseType == CourseType.Standard)
            {
                var notifications = NotificationsController;
                if (Utilities.IsValid(notifications))
                {
                    notifications.Callout(Callouts.BallOffCourseReset, Networking.LocalPlayer.playerId);
                    hasShownOffCourseResetNotification = true;
                }
            }
        }

        public void _OnBallHit(Vector3 withVelocity, Vector3 sideSpin)
        {
            _SetEnabled(true);

            // Tell the club to disarm for a second
            if (Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.golfClub))
                playerManager.golfClub._DisableClubColliderFor();

            var playerIsPlayingACourse = Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.CurrentCourse);

            // Discard hits while the ball is moving and playing a course (free hits otherwise)
            if (playerIsPlayingACourse && !allowBallHitWhileMoving && BallIsMoving)
                return;

            if (withVelocity.magnitude == 0)
                return;

            // Set the lastFrameVelocity to this, so if we collide with a wall straight away we bounce off it properly
            lastFrameVelocity = withVelocity;

            // Tell the ball to apply the velocity in the next FixedUpdate() frame
            requestedBallVelocity = withVelocity;
            _currentSpin = sideSpin;
            _prevGravityDirection = gravityDirection;

            if (Utilities.IsValid(playerManager))
                playerManager._OnBallHit(withVelocity.magnitude);

            // Vibrate the controller to give feedback to the player
            var currentHand = club.CurrentHand;
            if (currentHand != VRC_Pickup.PickupHand.None)
            {
                var velocity = withVelocity.magnitude;

                // Half the amplitude for native quest (quest vibration is stronger)
#if UNITY_ANDROID
                velocity *= 0.5f;
#endif

                var hapticAmplitude = 1f * Mathf.Clamp(velocity / club.ClubType.GetTypicalMaxSpeed(), .5f, 1f);
                Networking.LocalPlayer.PlayHapticEventInHand(currentHand, 0.25f, hapticAmplitude, 230f);
            }

            var sfx = SfxController;
            if (Utilities.IsValid(sfx))
                sfx.PlayBallHitSoundAtPosition(CurrentPosition, requestedBallVelocity.magnitude * VelocityToAudioScale / 4f);
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            _UpdateBallState(this.LocalPlayerOwnsThisObject());
        }

        private void OnCollisionEnter(Collision collision)
        {
            // If we hit something with a dynamic rigidbody that is moving, make sure ball can move
            if (!pickedUpByPlayer && Utilities.IsValid(collision) && Utilities.IsValid(collision.rigidbody) && Utilities.IsValid(collision.collider))
            {
                // If the golf club hit the ball... let the golf club handle that hit properly
                if (collision.rigidbody.gameObject == playerManager.golfClubHead.gameObject) return;

                _SetEnabled(true);
                ResetBallCollisionTimers();
            }

            if (!BallIsMoving)
            {
                ballRigidbody.position = lastFramePosition;
                return;
            }

            // Shave off a chunk of spin when we hit something
            if (_currentSpin.sqrMagnitude > 0.001f)
                _currentSpin *= 0.5f;

            // Hit something from the side or above the ball
            if (Utilities.IsValid(collision) && IsWallCollider(collision.collider))
                ReflectCollision(collision);
        }

        void OnCollisionStay(Collision collision)
        {
            // If we hit something with a dynamic rigidbody that is moving, make sure ball can move
            if (!pickedUpByPlayer && Utilities.IsValid(collision) && Utilities.IsValid(collision.rigidbody) && Utilities.IsValid(collision.collider))
            {
                // If the golf club hit the ball... let the golf club handle that hit properly
                if (collision.rigidbody.gameObject == playerManager.golfClubHead.gameObject) return;

                ResetBallCollisionTimers();
            }
        }

        /// <summary>
        /// True if this collider is tagged as a wall. Reference equality first, then a name prefix - courses
        /// routinely ship their own duplicate of the wall PhysicMaterial, and those are still walls even
        /// though they aren't the same asset. sharedMaterial throughout: reading .material would instance a
        /// per-collider copy and break the reference check for everything after it.
        /// </summary>
        private bool IsWallCollider(Collider collider)
        {
            if (!Utilities.IsValid(collider) || !Utilities.IsValid(wallMaterial)) return false;

            var material = collider.sharedMaterial;
            if (!Utilities.IsValid(material)) return false;

            return material == wallMaterial || material.name.StartsWith(wallMaterial.name);
        }

        private void ResetBallCollisionTimers()
        {
            if (BallIsMoving)
            {
                timeNotMoving = 0f;
                timeMoving = 0f;
            }
            else
            {
                BallIsMoving = true;
            }
        }

        public override void OnContactEnter(ContactEnterInfo contactInfo)
        {
            ContactSenderProxy sender = contactInfo.contactSender;

            if (!Utilities.IsValid(sender) || !sender.isValid)
                return;

            if (sender.player != Networking.GetOwner(gameObject))
                return;

            if (!allowBallHitWhileMoving && BallIsMoving)
                return;

            Vector3 swingVelocity = contactInfo.enterVelocity;
            Quaternion clubRotation = sender.rotation;
            Vector3 clubFaceDirection = clubRotation * Vector3.forward;

            club.putter.HandleBallHit(swingVelocity, clubFaceDirection);

            if (Utilities.IsValid(playerManager))
                playerManager._OnWeirdThingHappened();
        }

        /// <summary>
        /// Calculates the wall bounce. Unity won't bounce slow balls (it just rolls them along), so we do it ourselves.
        /// </summary>
        private void ReflectCollision(Collision collision)
        {
            if (!Utilities.IsValid(ballRigidbody) || !Utilities.IsValid(collision) || !Utilities.IsValid(collision.collider))
                return;

            if (collision.contactCount == 0)
                return;

            // First contact wins
            var contact = collision.GetContact(0);
            var collisionNormal = contact.normal.Sanitized();
            var contactPoint = contact.point;
            if (collisionNormal == Vector3.zero)
                return;

            collisionNormal = GetWallFaceNormal(contactPoint, collisionNormal);

            // Obstacle surface velocity at the contact; zero for static walls, so this only shows up on
            // moving obstacles
            var surfaceVelocity = Vector3.zero;
            if (Utilities.IsValid(collision.rigidbody))
                surfaceVelocity = collision.rigidbody.GetPointVelocity(contactPoint).Sanitized();

            var obstacleIsMoving = surfaceVelocity.sqrMagnitude > .0001f;

            // Maybe fix the ball getting stuck on walls
            if (lastFrameVelocity.sqrMagnitude < 1e-8f)
                lastFrameVelocity = ballRigidbody.velocity;
            if (lastFrameVelocity.sqrMagnitude < 1e-8f)
                return;

            // Work in the surface's frame of reference, then convert back at the end
            var relativeVelocity = lastFrameVelocity - surfaceVelocity;

            // How hard the ball is driving into the wall. Negative means it's already heading away
            var intoWallSpeed = -Vector3.Dot(relativeVelocity, collisionNormal);
            if (intoWallSpeed <= 0f)
                return;

            // On banked geometry a blade's face points much the same way as the floor, so direction alone can't
            // tell them apart for anything moving - the probe knows what's under the ball, and being carried by
            // something isn't the same as being struck by it
            var ridingThisSurface = !obstacleIsMoving ||
                                    (Utilities.IsValid(lastGroundCollider) && collision.collider == lastGroundCollider) ||
                                    intoWallSpeed < movingObstacleHitSpeed;

            // Collision from "below" the surface the ball is rolling on, so a banked track doesn't classify
            // itself as a wall and charge the ball a bounce for every contact on the way round
            if (ridingThisSurface && Vector3.Dot(collisionNormal, SurfaceUp) > wallBounceHeightIgnoreAmount)
                return;

            // The part sliding along the wall passes through untouched
            var alongWall = relativeVelocity + collisionNormal * intoWallSpeed;

            // This reflection overwrites whatever the solver produced, so bounciness has to be applied by hand
            // or it does nothing. sharedMaterial to avoid instancing a copy per wall
            var surfaceBounce = wallBounceSpeedMultiplier;
            if (useSurfaceBounciness && Utilities.IsValid(collision.collider.sharedMaterial))
                surfaceBounce = collision.collider.sharedMaterial.bounciness;

            // Only the part that drove into the wall is damped, so a graze barely loses anything while a
            // head-on hit loses the full amount
            // Clamped so the bounce can only ever return less than the ball brought in, never more
            var restitution = Mathf.Clamp01(surfaceBounce * (1f - wallBounceDeflection));
            var newVelocity = (alongWall + collisionNormal * (intoWallSpeed * restitution) + surfaceVelocity).Sanitized();

            if (newVelocity == Vector3.zero)
                return;

            // A moving obstacle should shove a grounded ball along the floor, not off it. Only lift is taken, so
            // a hit driving the ball down is left alone.
            // The lift is dropped, not redirected - steep hits come out slower. To keep the punch instead,
            // renormalise newVelocity to its old magnitude after this
            if (movingObstacleGroundHold > 0f && OnGround && obstacleIsMoving)
            {
                var groundNormal = SurfaceUp;
                var liftSpeed = Vector3.Dot(newVelocity, groundNormal);
                if (liftSpeed > 0f)
                    newVelocity = (newVelocity - groundNormal * (liftSpeed * movingObstacleGroundHold)).Sanitized();
            }

            if (enableWallReflections)
            {
                // Steep enough climb suspends ground snapping so PhysX can arc it. A share of the bounce speed,
                // so a fast graze off a blade reads as the sideways knock it is instead of a launch
                var bounceSpeed = newVelocity.magnitude;
                if (bounceSpeed > .0001f && Vector3.Dot(newVelocity, -gravityDirection) > bounceSpeed * snapSuspendUpwardFraction)
                {
                    stepsOnGround = 0;
                    stepsInAir = -1;
                }

                lastFrameVelocity = ballRigidbody.velocity = newVelocity;

                if (DebugMode)
                    OpenPuttUtils.Log(this, $"Bounced off '{collision.collider.name}' - normal={collisionNormal} in={relativeVelocity.magnitude:F2} out={newVelocity.magnitude:F2} surfaceVel={surfaceVelocity.magnitude:F2} bounce={surfaceBounce:F2} riding={ridingThisSurface}");
            }

            // Play a hit sound because we bounced off something
            var sfx = SfxController;
            if (Utilities.IsValid(sfx))
                sfx.PlayBallHitSoundAtPosition(CurrentPosition, ballRigidbody.velocity.magnitude / 10f);
        }

        private bool lastGrounded = false;
        private bool lastSnapArmed = false;

        void UpdatePhysicsState()
        {
            var ballVelocity = ballRigidbody.velocity;
            var velMagnitude = ballVelocity.magnitude;

            var isGrounded = ProbeGround(CurrentPosition, out var groundingHit);

            // External force-zone pushes handed straight to PhysX
            if (pendingExternalForce != Vector3.zero)
            {
                ballRigidbody.AddForce(pendingExternalForce, ForceMode.Force);
                pendingExternalForce = Vector3.zero;
            }

            // Gravity scales with the ball size so a shrunk ball doesn't fall too fast
            var scaledGravity = gravityMagnitude * stepBallScaleRatio;

            if (gravityMagnitude > 0f)
                ballRigidbody.AddForce(gravityDirection.normalized * scaledGravity, ForceMode.Acceleration);

            // Lets remotes arc the ball between packets
            if (Utilities.IsValid(openPuttSync))
            {
                openPuttSync._SetGravity(gravityMagnitude > 0f ? gravityDirection.normalized * scaledGravity : Vector3.zero);
                openPuttSync._SetGrounded(isGrounded);
            }

            // Read before the grounded branch below resets timeFlying
            var canPlayHitGroundSound = timeFlying > .5f && isGrounded;

            if (isGrounded)
            {
                // sharedMaterial so we don't instantiate a PhysicMaterial copy on every ground collider we touch
                lastKnownGroundFriction = Utilities.IsValid(groundingHit) && Utilities.IsValid(groundingHit.collider) && Utilities.IsValid(groundingHit.collider.sharedMaterial)
                    ? Mathf.Clamp01(groundingHit.collider.sharedMaterial.dynamicFriction)
                    : 0;

                lastProbedGroundNormal = groundingHit.normal.Sanitized();
                lastGroundCollider = groundingHit.collider;
                surfaceFrameStale = false;

                stepsOnGround += 1;
                stepsInAir = 0;
                stepsSinceGroundProbeHit = 0;

                if (timeFlying >= landingSpinMinAirTime && landingSpinGrip > 0f && _currentSpin.sqrMagnitude > .0001f)
                    ApplyLandingSpin(groundingHit);

                timeFlying = 0;

                if (velMagnitude > .01f)
                    ballRigidbody.AddForce(-ballVelocity.normalized * GetSurfaceDrag(velMagnitude));
            }
            else
            {
                lastKnownGroundFriction = 0;
                stepsOnGround = 0;
                stepsInAir += 1;
                stepsSinceGroundProbeHit += 1;
                timeFlying += Time.deltaTime;

                // Genuinely in the air rather than a probe blinking out mid-roll, so drop back to gravity.
                // Without this a ball that leaves a banked track keeps probing along the bank it left
                if (stepsSinceGroundProbeHit > surfaceNormalResetSteps)
                {
                    lastProbedGroundNormal = -gravityDirection;
                    lastGroundContactNormal = -gravityDirection;
                    lastGroundCollider = null;
                }

                if (velMagnitude > 0.01f)
                {
                    // No-gravity zone: still bleed speed with the surface drag curve
                    if (gravityMagnitude < .01f)
                        ballRigidbody.AddForce(-ballVelocity.normalized * GetSurfaceDrag(velMagnitude));

                    // Magnus lift/curve from spin, capped to a fraction of ball weight
                    if (_currentSpin.sqrMagnitude > .0001f)
                    {
                        // Keep spin aligned to current gravity if it rotated mid-flight (no-op for constant gravity)
                        if (_prevGravityDirection != gravityDirection)
                            _currentSpin = Quaternion.FromToRotation(_prevGravityDirection, gravityDirection) * _currentSpin;
                        _prevGravityDirection = gravityDirection;

                        const float magnusCoefficient = 0.001f;
                        var spinAxis = _currentSpin.normalized;
                        var magnusForce = Vector3.Cross(ballVelocity, spinAxis).normalized * (_currentSpin.magnitude * velMagnitude * magnusCoefficient);

                        if (gravityMagnitude > .01f)
                        {
                            var maxMagnus = ballRigidbody.mass * scaledGravity * maxLiftGravityFraction;
                            if (magnusForce.sqrMagnitude > maxMagnus * maxMagnus)
                                magnusForce = magnusForce.normalized * maxMagnus;
                        }
                        ballRigidbody.AddForce(magnusForce, ForceMode.Force);

                        // Decay spin, faster at speed to avoid sustained high spin
                        var spinDecayRate = 0.4f + Mathf.Clamp(velMagnitude * 0.05f, 0f, 2f);
                        var spinReduction = spinDecayRate * Time.fixedDeltaTime;
                        var spinMagnitude = _currentSpin.magnitude;
                        if (spinMagnitude > 0)
                            _currentSpin *= Mathf.Max(0f, 1f - spinReduction / spinMagnitude);
                    }
                    else
                    {
                        _currentSpin = Vector3.zero;
                    }
                }
            }

            if (isGrounded != lastGrounded)
            {
                // Debug thing - Green Ball = Grounded / Red Ball = Not grounded
                if (ballGroundedDebug)
                    playerManager.BallColor = isGrounded ? Color.green : Color.red;

                // Catches the launch itself - whatever put upward speed on the ball did it just before this
                if (!isGrounded && DebugMode)
                    OpenPuttUtils.Log(this, $"Left the ground at {CurrentPosition} vel={ballVelocity} up={Vector3.Dot(ballVelocity, -gravityDirection):F2}");
            }

            lastGrounded = isGrounded;

            if (enableAirResistance)
            {
                var vel = ballRigidbody.velocity.Sanitized();
                ballRigidbody.AddForce((-vel.normalized * GetAirResistance(vel.magnitude)).Sanitized());
            }

            HandleGroundSnapping(isGrounded);

            if (canPlayHitGroundSound)
            {
                var sfx = SfxController;
                if (Utilities.IsValid(sfx))
                    sfx.PlayBallLandSoundAtPosition(CurrentPosition, lastFrameVelocity.magnitude * VelocityToAudioScale * 0.6f); // Play a bounce sound but a bit quieter
            }
        }

        /// <summary>
        /// Holds the ball to ground that is curving up into it, keeping the momentum a climb would otherwise
        /// lose to the corner, and letting go the moment the ground starts falling away instead.
        /// </summary>
        private void HandleGroundSnapping(bool isGrounded)
        {
            // Snapping is off, or the ball hasn't been grounded long enough for it to re-arm after a landing
            var snapArmed = snapMinGroundedSteps >= 0 && !pickedUpByPlayer && isGrounded &&
                            stepsOnGround >= snapMinGroundedSteps && stepsInAir == 0;

            if (snapArmed != lastSnapArmed)
            {
                // Debug thing - Green Ball = snapping is holding the ball down / Red Ball = it isn't
                if (ballSnapDebug)
                    playerManager.BallColor = snapArmed ? Color.green : Color.red;

                lastSnapArmed = snapArmed;
            }

            if (!snapArmed)
            {
                snapCrestNormalValid = false;
                return;
            }

            // The snap gets its own probe, cast the same way and ignoring triggers just like the grounded
            // check, so the two can never disagree about what the floor under the ball is
            var snapDistance = stepBallRadius + groundSnappingProbeDistance * stepBallScaleRatio;
            if (!ProbeSurface(CurrentPosition, snapDistance, out var snapHit))
            {
                snapCrestNormalValid = false;
                return;
            }

            var normal = snapHit.normal;

            // Crest test is against the previous snapping step, so this is the only place it's written
            var normalChange = normal - lastGroundContactNormal;
            var hadPreviousStep = snapCrestNormalValid;
            lastGroundContactNormal = normal;
            snapCrestNormalValid = true;

            // Nothing to measure a bend against yet - comparing to a normal from elsewhere reads as a bend
            if (!hadPreviousStep) return;

            // Redirect last frame's velocity along the slope
            var alongSlope = Vector3.ProjectOnPlane(lastFrameVelocity, normal);
            if (alongSlope.sqrMagnitude < 1e-8f) return;

            var travelDirection = alongSlope.normalized;

            // Which way the surface is bending, measured against the direction of travel rather than against
            // gravity - the normal sweeps a full circle round a loop, so a fixed up vector can't read it.
            // Tilting forwards means the ground is falling away under the ball, so let it leave; tilting back
            // means it's curving up into the ball, which is the case worth holding
            if (Vector3.Dot(normalChange, travelDirection) >= 0f) return;

            // Full speed, not the speed along the slope - a ball rolling onto a ramp keeps its momentum, and
            // projecting first would scale it by cos(ramp angle) and bleed speed off every climb
            var speed = ballRigidbody.velocity.magnitude;
            if (speed < 0.0001f) return;

            // Direction only - gravity is applied as a real force every step, so a slope pull here doubles it
            var newVelocity = travelDirection * speed;

            // Only correct when the ball would otherwise lift off; never push up. Deliberately still measured
            // against gravity: this compensates the momentum a climb loses to the corner, and "climb" only
            // means anything relative to gravity, loop or not
            if (Vector3.Dot(newVelocity, -gravityDirection) <= .001f) return;

            ballRigidbody.velocity = lastFrameVelocity = newVelocity;
        }

        #region Physics Helpers

        /// <summary>
        /// World-space radius (local radius x largest lossyScale axis).
        /// </summary>
        public float BallWorldRadius
        {
            get
            {
                var s = transform.lossyScale;
                return ballCollider.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
        }

        /// <summary>World-space diameter of the ball, accounting for its current scale.</summary>
        public float BallWorldDiameter => BallWorldRadius * 2f;

        /// <summary>World-space centre of the ball's collider.</summary>
        public Vector3 BallCentre => CurrentPosition + ballRigidbody.rotation * Vector3.Scale(ballCollider.center, transform.lossyScale);

        /// <summary>
        /// Ball size relative to full scale (1 = design size, &lt;1 shrunk, &gt;1 grown).
        /// </summary>
        private float BallScaleRatio => ballCollider.radius > 0.0001f ? BallWorldRadius / ballCollider.radius : 1f;

        /// <summary>
        /// Catches force zones the ball crossed within one physics step. Unity samples trigger overlap once per
        /// step, so a ball moving further than a zone is thick never registers inside it and no trigger fires.
        /// </summary>
        private void SweepForMissedForceZones()
        {
            var travel = ballRigidbody.position - lastFramePosition;
            var distance = travel.magnitude;

            // Shorter than the ball's own width was sampled properly by PhysX already
            if (distance < stepBallRadius * 2f) return;

            // A teleport isn't travel - don't collect zones off a line the ball never rolled along
            if (distance > ballRigidbody.velocity.magnitude * Time.deltaTime * 2f + stepBallRadius * 2f) return;

            var hitCount = Physics.SphereCastNonAlloc(lastFramePosition, stepBallRadius, travel / distance, forceZoneSweepHits, distance, forceZoneSweepMask, QueryTriggerInteraction.Collide);

            for (var i = 0; i < hitCount; i++)
            {
                var sweptCollider = forceZoneSweepHits[i].collider;
                if (!Utilities.IsValid(sweptCollider)) continue;

                var zone = sweptCollider.GetComponent<GolfBallForceZone>();
                if (!Utilities.IsValid(zone)) continue;

                zone._OnBallSweptThrough(this);
            }
        }

        /// Ray from the ball's position into the surface it last touched. Buffer scales with the ball. Triggers
        /// are ignored so force zones, teleporters and hole triggers can't read as ground.
        private bool ProbeGround(Vector3 position, out RaycastHit hit)
        {
            return ProbeSurface(position, stepBallRadius + groundRaycastDistance * stepBallScaleRatio, out hit);
        }

        /// Casts along <see cref="SurfaceUp"/>, then straight down as a fallback so a ball that lost its
        /// surface can find a new frame of reference. The fallback is only as long as the primary cast, so it
        /// can never reach anything but a surface the ball is genuinely resting on - which is why it stays
        /// quiet on a loop wall, where straight down is nothing but empty air.
        private bool ProbeSurface(Vector3 position, float distance, out RaycastHit hit)
        {
            var surfaceDirection = -SurfaceUp;

#if UNITY_EDITOR
            debugProbeDirection = surfaceDirection;
            debugProbeResult = 2;
#endif

            if (Physics.Raycast(position, surfaceDirection, out hit, distance, groundSnappingProbeMask, QueryTriggerInteraction.Ignore))
            {
#if UNITY_EDITOR
                debugProbeResult = 1;
                debugProbeHitDistance = hit.distance;
#endif
                return true;
            }

            // Already pointing down, so the fallback would be the same cast twice
            if (Vector3.Dot(SurfaceUp, -gravityDirection) > .999f)
                return false;

            if (Physics.Raycast(position, gravityDirection, out hit, distance, groundSnappingProbeMask, QueryTriggerInteraction.Ignore))
            {
#if UNITY_EDITOR
                debugProbeResult = 3;
                debugProbeHitDistance = hit.distance;
#endif
                return true;
            }

#if UNITY_EDITOR
            debugProbeResult = 4;
#endif
            return false;
        }

        /// <summary>
        /// Contacts on a seam between wall pieces or a mesh edge can report a normal pointing along the wall.
        /// Swaps it for the face normal, but only if the ball is squarely in front of that face, so real corner hits keep theirs.
        /// </summary>
        private Vector3 GetWallFaceNormal(Vector3 contactPoint, Vector3 contactNormal)
        {
            var origin = ballRigidbody.position;
            var toContact = contactPoint - origin;
            var distance = toContact.magnitude;
            if (distance < 1e-5f) return contactNormal;

            if (!Physics.Raycast(origin, toContact / distance, out var faceHit, distance + stepBallRadius, groundSnappingProbeMask, QueryTriggerInteraction.Ignore))
                return contactNormal;

            var faceNormal = faceHit.normal.Sanitized();
            if (faceNormal == Vector3.zero || Vector3.Dot(faceNormal, contactNormal) > .999f)
                return contactNormal;

            // A real corner has no face directly behind the ball, so this misses and the contact normal stands
            if (!Physics.Raycast(origin, -faceNormal, out var squareHit, stepBallRadius * 1.5f, groundSnappingProbeMask, QueryTriggerInteraction.Ignore))
                return contactNormal;

            if (Vector3.Dot(squareHit.normal, faceNormal) < .999f)
                return contactNormal;

            if (DebugMode)
                OpenPuttUtils.Log(this, $"Wall contact normal {contactNormal} replaced with face normal {faceNormal}");

            return faceNormal;
        }

        /// <summary>
        /// Live ground normal for aiming a hit. Gravity's up if the ball isn't resting on anything.
        /// </summary>
        public Vector3 _GetGroundNormalForHit()
        {
            if (!ProbeSurface(CurrentPosition, BallWorldRadius + groundRaycastDistance * BallScaleRatio, out var hit))
                return -gravityDirection;

            var normal = hit.normal.Sanitized();
            return normal == Vector3.zero ? -gravityDirection : normal;
        }

        /// <summary>
        /// Spin meeting the ground on landing. Only the part of the spin turning across the surface pushes,
        /// so backspin checks the ball up while sidespin about a vertical axis does nothing on flat ground.
        /// </summary>
        private void ApplyLandingSpin(RaycastHit groundHit)
        {
            var normal = groundHit.normal.Sanitized();
            if (normal == Vector3.zero) return;

            // Floor friction is tuned as rolling drag, so it's read relative to the default; no material counts as default
            var friction = lastKnownGroundFriction > 0f ? lastKnownGroundFriction : defaultBallDrag;
            var gripScale = defaultBallDrag > 0f ? Mathf.Clamp(friction / defaultBallDrag, 0f, 4f) : 1f;

            // Stored spin points opposite the physical spin axis, so normal x spin is the way contact friction pushes
            var push = Vector3.Cross(normal, _currentSpin) * (landingSpinGrip * gripScale);

            // Measured against the surface so a moving platform isn't treated as ground the ball slides across
            var surfaceVelocity = Utilities.IsValid(groundHit.rigidbody) ? groundHit.rigidbody.GetPointVelocity(groundHit.point).Sanitized() : Vector3.zero;
            var velocity = ballRigidbody.velocity;
            var slideSpeed = Vector3.ProjectOnPlane(velocity - surfaceVelocity, normal).magnitude;

            // Grip can stop the ball sliding but never fire it back the other way
            if (push.sqrMagnitude > slideSpeed * slideSpeed)
                push = push.normalized * slideSpeed;

            ballRigidbody.velocity = (velocity + push).Sanitized();
            _currentSpin *= 1f - landingSpinUsed;

            if (DebugMode)
                OpenPuttUtils.Log(this, $"Landing spin on '{(Utilities.IsValid(groundHit.collider) ? groundHit.collider.name : "?")}' push={push.magnitude:F2} slide={slideSpeed:F2} grip={gripScale:F2}");
        }

        /// Teleports leave the old surface frame behind, so probe along gravity until the ball touches ground again
        private void ForgetSurfaceFrame()
        {
            surfaceFrameStale = true;
            lastGroundCollider = null;
            snapCrestNormalValid = false;
        }

        /// Rolling drag force magnitude. Ground friction or a script override beats the default; eases off near a stop so the ball settles nicely
        private float GetSurfaceDrag(float speed)
        {
            var drag = defaultBallDrag;
            if (lastKnownGroundFriction > 0f) drag = lastKnownGroundFriction;
            if (ballDragOverride > 0f) drag = ballDragOverride;
            if (speed < 1f) drag *= Mathf.SmoothStep(0.1f, 1f, speed);
            return drag;
        }

        /// Air resistance force magnitude (drag equation, scales with speed squared)
        private float GetAirResistance(float speed)
        {
            const float airDensity = 1.225f;
            const float dragCoeff = .35f;
            var radius = stepBallRadius;
            var crossSection = Mathf.PI * radius * radius;
            return 0.5f * airDensity * crossSection * dragCoeff * speed * speed;
        }

        /// Zero the ball's velocity but keep it awake, so it holds position without going kinematic
        private void FreezeBall()
        {
            StopBallVelocity();
            ballRigidbody.WakeUp();
        }

        /// Frozen rotation + faked roll while angular drag is 0, real PhysX rotation above that
        private void _ApplyRotationMode()
        {
            if (!Utilities.IsValid(ballRigidbody)) return;

            if (UseRealRotation)
            {
                ballRigidbody.freezeRotation = false;
                ballRigidbody.angularDrag = _ballAngularDrag;
                return;
            }

            ballRigidbody.angularDrag = 0f;
            ballRigidbody.freezeRotation = true;

            // Drop any spin PhysX built up so the faked roll starts clean
            if (!ballRigidbody.isKinematic)
                ballRigidbody.angularVelocity = Vector3.zero;
        }

        /// Zero the ball's linear/angular velocity if it's currently dynamic (no-op while kinematic)
        private void StopBallVelocity()
        {
            if (ballRigidbody.isKinematic) return;
            ballRigidbody.velocity = Vector3.zero;
            ballRigidbody.angularVelocity = Vector3.zero;
        }

        private void _UpdateTrailRendererWidth()
        {
            if (Utilities.IsValid(trail) && Utilities.IsValid(ballCollider))
            {
                trail.startWidth = stepBallRadius * 1.6f;
                trail.endWidth = 0f;
            }
        }

        /// Drives the looping rolling sound from ball speed; only audible while grounded and moving
        private void _UpdateRollingSound()
        {
            if (!Utilities.IsValid(rollingAudioSource) || !Utilities.IsValid(rollingAudioSource.clip)) return;

            var rolling = BallIsMoving && OnGround && !pickedUpByPlayer && BallCurrentSpeed > minBallSpeed;
            var targetVolume = 0f;

            if (rolling)
            {
                var t = Mathf.Clamp01(BallCurrentSpeed / rollingSoundMaxSpeed);
                targetVolume = t * rollingSoundMaxVolume;
                rollingAudioSource.pitch = Mathf.Lerp(rollingSoundPitchRange.x, rollingSoundPitchRange.y, t);
            }

            var sfx = SfxController;
            if (Utilities.IsValid(sfx))
                targetVolume *= sfx.Volume;

            // Enable the source so it can fade/play; disable it again only once fully silent
            if (targetVolume > 0.001f && !rollingAudioSource.enabled)
                rollingAudioSource.enabled = true;

            rollingAudioSource.volume = Mathf.MoveTowards(rollingAudioSource.volume, targetVolume, rollingSoundFade * Time.deltaTime);

            if (rollingAudioSource.volume > 0.001f)
            {
                if (!rollingAudioSource.isPlaying)
                    rollingAudioSource.Play();
            }
            else
            {
                if (rollingAudioSource.isPlaying)
                    rollingAudioSource.Stop();
                rollingAudioSource.enabled = false;
            }
        }

        /// Immediately silences the rolling sound (the script disables itself when the ball stops so it can't fade out)
        private void _StopRollingSound()
        {
            if (!Utilities.IsValid(rollingAudioSource)) return;

            rollingAudioSource.volume = 0f;
            if (rollingAudioSource.isPlaying)
                rollingAudioSource.Stop();
            rollingAudioSource.enabled = false;
        }

        #endregion

        public void _OnRespawn()
        {
            SendCustomEventDelayedFrames(nameof(_RespawnBall), 2);
        }

        public void _Wakeup()
        {
            ballRigidbody.WakeUp();
        }

        /// <summary>
        /// Returns the last hit's furthest distance and total distance travelled
        /// </summary>
        public void _GetLastHitData(out float maxStraightLineDistance, out float totalDistanceTravelled)
        {
            maxStraightLineDistance = lastHitMaxDistance;
            totalDistanceTravelled = lastHitTravelDistance;
        }

        /// <summary>
        /// Counts the force zones the ball is inside
        /// </summary>
        public void _OnBallEnterGravityZone() => insideGravityZones += 1;

        /// <summary>
        /// Leaving a force zone - if the ball is in 0 zones, gravity resets to the default (down)
        /// </summary>
        public void _OnBallExitGravityZone()
        {
            insideGravityZones -= 1;
            if (insideGravityZones > 0) return;

            _ResetGravity();
        }

        /// <summary>
        /// Back to world gravity, forgetting any zones the ball was inside. Teleporting out of a trigger doesn't
        /// reliably fire OnTriggerExit, so the count has to be cleared rather than decremented.
        /// </summary>
        public void _ResetGravity()
        {
            insideGravityZones = 0;
            activeGravityZone = null;
            gravityDirection = defaultGravityDirection;
            gravityMagnitude = defaultGravityMagnitude;
        }

        /// <summary>
        /// Back to the gravity recorded with the respawn position, for every path that puts the ball back there.
        /// Zone count clears for the same reason as <see cref="_ResetGravity"/>.
        /// </summary>
        public void _RestoreRespawnGravity()
        {
            insideGravityZones = 0;
            activeGravityZone = null;
            gravityDirection = respawnGravityDirection;
            gravityMagnitude = respawnGravityMagnitude;
        }

        /// <summary>
        /// Applies an external push (force-zone fan/conveyor), accumulated and applied once per FixedUpdate.
        /// </summary>
        public void _AddExternalForce(Vector3 force, ForceMode mode)
        {
            pendingExternalForce += mode == ForceMode.Acceleration ? force * ballRigidbody.mass : force;
        }

        public SphereCollider GetBallCollider() => ballCollider;

        /// <summary>
        /// Updates ball toggles depending on whether the local player owns this ball
        /// </summary>
        public void _UpdateBallState(bool localPlayerIsOwner)
        {
            if (localPlayerIsOwner)
            {
                var ballShoulderPickup = shoulderPickup;

                // Enable the collider and make sure it can hit surfaces
                if (Utilities.IsValid(ballCollider))
                {
                    ballCollider.enabled = true;
                    ballCollider.isTrigger = false;

                    // Grow the collision skin as the ball shrinks so it registers wall contact before penetrating
                    ballCollider.contactOffset = 0.0005f / Mathf.Clamp(BallScaleRatio, 0.05f, 1f);
                }

                if (Utilities.IsValid(ballRigidbody))
                {
                    // This avoids a warning when setting the collision mode below
                    ballRigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;

                    // Toggle gravity/kinematic on/off depending on whether the ball is moving
                    ballRigidbody.useGravity = false;
                    ballRigidbody.isKinematic = !BallIsMoving;
                    ballRigidbody.detectCollisions = true;
                    ballRigidbody.drag = 0.05f;
                    ballRigidbody.interpolation = RigidbodyInterpolation.Interpolate;

                    _ApplyRotationMode();

                    // Speculative detects club hits better at rest; dynamic works better while moving
                    ballRigidbody.collisionDetectionMode = ballRigidbody.isKinematic ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.ContinuousDynamic;
                }

                // Only allow the local player to pick up their ball when it has stopped
                var newPickupState = false;

                if (!BallIsMoving)
                {
                    newPickupState = allowBallPickup;

                    if (Utilities.IsValid(playerManager) && allowBallPickupWhenNotPlaying)
                        newPickupState = true;

                    // If held on the shoulder mount, keep it grabbable so the other hand can arm a slingshot throw
                    // (not on standard courses, where the shoulder only points to the ball)
                    if (!newPickupState && Utilities.IsValid(playerManager) && Utilities.IsValid(playerManager.openPutt))
                    {
                        var onStandardCourse = Utilities.IsValid(playerManager.CurrentCourse) && playerManager.CurrentCourse.courseType == CourseType.Standard;

                        if (!onStandardCourse && Utilities.IsValid(ballShoulderPickup) && ballShoulderPickup.heldInHand != VRC_Pickup.PickupHand.None)
                            newPickupState = true;
                    }
                }

                if (Utilities.IsValid(pickup))
                    pickup.pickupable = newPickupState;
            }
            else
            {
                // Disable collider so other players can't collide
                if (Utilities.IsValid(ballCollider))
                {
                    ballCollider.enabled = false;
                    ballCollider.isTrigger = true;

                    ballCollider.contactOffset = 0.01f;
                }

                // Disable rigidbody movement because it's not needed for non-local players
                if (Utilities.IsValid(ballRigidbody))
                {
                    ballRigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    ballRigidbody.useGravity = false;
                    ballRigidbody.isKinematic = true;
                    ballRigidbody.detectCollisions = false;
                    // OpenPuttSync moves remote copies directly, so interpolation would only lag reads of the transform
                    ballRigidbody.interpolation = RigidbodyInterpolation.None;
                    ballRigidbody.Sleep();
                }

                // Stop other players from picking this ball up
                if (Utilities.IsValid(pickup))
                    pickup.pickupable = false;

                startLine.SetEnabled(false);
            }
        }
    }
}