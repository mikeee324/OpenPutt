using System;
using com.dev.mikeee324.OpenPutt;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt
{
    /// <summary>
    /// This is a rigidbody that follows the club head around and actually triggers the ball to move on collision<br/>
    /// This script must run after the main GolfClub script in order to function correctly. (Hence the DefaultExecutionOrder)
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None), DefaultExecutionOrder(55)]
    public class GolfClubCollider : UdonSharpBehaviour
    {
        [OpenPuttDescription("Tracks the golf club head as it moves and detects when it hits the ball, working out the resulting speed, direction, loft and spin that get applied to the ball's shot.")]
        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Reference to OpenPutt to skip a few steps")]
        public OpenPutt openPutt;

        [OpenPuttFoldoutGroup("References")]
        public PlayerManager playerManager;

        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Which golf club is this collider attached to?")]
        public GolfClub golfClub;

        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Which golf ball can this collider interact with?")]
        public GolfBallController golfBall;

        [OpenPuttFoldoutGroup("References")]
        [Tooltip("A reference point on the club that this collider should try to stay attached to")]
        public BoxCollider putterTarget;

        [OpenPuttFoldoutGroup("References")]
        [Tooltip("Can be used for funny things like attaching the collider to a separate object (The size of the collider will stay the same as the club head though)")]
        public Transform targetOverride;

        [OpenPuttFoldoutGroup("References")]
        [SerializeField]
        private SphereCollider ballCollider;

        [OpenPuttFoldoutGroup("References")]
        [SerializeField]
        private Rigidbody myRigidbody;

        [OpenPuttFoldoutGroup("References")]
        public BoxCollider golfClubHeadCollider;

        [OpenPuttFoldoutGroup("References")]
        public GolfClubColliderVisualiser visual;

        [OpenPuttFoldoutGroup("Club Head References / Settings")]
        [Tooltip("Use this to rotate this collider to the match the club head collider (if it's the same already leave as 0,0,0")]
        public Vector3 referenceClubHeadColliderRotationOffset = new Vector3(0, -90, 0);

        [OpenPuttFoldoutGroup("Club Head References / Settings")]
        [Range(5f, 20f), Tooltip("How fast the club head needs to be travelling to reach the MaxSpeedScale below")]
        public float maxSpeedForScaling = 10f;

        /// <summary>
        /// Scales the club collider based on its speed, x=height,y=width,z=thickness<br/>
        /// Currently just scaling height so people don't have to aim right at the floor
        /// </summary>
        [OpenPuttFoldoutGroup("Club Head References / Settings")]
        [Tooltip("How much the collider can be scaled up depending on its current velocity")]
        public Vector3 maxSpeedScale = new Vector3(3, 1, 1);

        // Width of the slice of swing measured around the moment of contact.
        //
        // TUNING: wider = more repeatable speed, but flattens fast swings and bends the aim towards
        // the swing arc. Narrower = sharper read but frame jitter leaks through. The window always
        // widens to contactFitMinSamples, so at low framerates it's set by the frame count instead.
        [OpenPuttFoldoutGroup("Settings")]
        [Range(0.02f, 0.15f), Tooltip("Width of the swing slice measured around the moment of contact. Wider = more consistent speed, narrower = sharper but noisier. Widens automatically at low framerates to fit Min Samples.")]
        public float contactFitWindowSeconds = 0.1f;

        [OpenPuttFoldoutGroup("Settings")]
        [Range(2, 6), Tooltip("Fewest tracking frames fitted for a hit. 4 keeps low-framerate hits from coming down to one or two noisy frames.")]
        public int contactFitMinSamples = 4;

        // How far past contact the swing is still measured. The first frame after contact is always used.
        //
        // TUNING: longer = steadier aim at high framerates, but a club stopped or pulled back right after
        // the hit starts to bend speed and aim.
        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 0.05f), Tooltip("How long after contact the swing still counts towards the hit. The first frame after contact always counts. Longer = steadier, but pulling the club back straight after a hit can leak in.")]
        public float contactFitMaxSecondsAfter = 0.025f;

        // Ignores the ball for a moment after the club is armed close to it.
        //
        // TUNING: stops arming the club next to the ball from nudging it. Too long and a quick
        // arm-and-swing from right beside the ball gets swallowed.
        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 0.5f), Tooltip("After arming the club within Arm Guard Distance of the ball, contact is ignored for this long so arming next to the ball can't nudge it.")]
        public float armGuardSeconds = 0.15f;

        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 1f), Tooltip("How close (metres, club head centre to ball) arming has to be for Arm Guard Seconds to apply.")]
        public float armGuardDistance = 0.3f;

        // Lockout after a hit lands, so one swing can't register twice.
        //
        // TUNING: rarely needs changing. Too low and a single swing can hit twice while the club is
        // still overlapping the ball; too high and a genuine fast second tap gets swallowed.
        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 0.5f), Tooltip("Lockout after a hit before another can register. Stops one swing double-hitting while the club is still overlapping the ball. Too high will swallow genuine quick second taps.")]
        public float minSecondsBetweenHits = 0.1f;

        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 20f), Tooltip("Face-to-path angle (degrees) that still flies straight, so players get some leeway before a hook or slice kicks in")]
        public float sideSpinDeadZone = 4f;

        [OpenPuttFoldoutGroup("Settings")]
        [Range(5f, 90f), Tooltip("Face-to-path angle (degrees) that gives full side spin. Spin ramps up evenly from the dead zone to here")]
        public float sideSpinFullAngle = 30f;

        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 5f), Tooltip("Overall multiplier for how much side spin (hook/slice) is generated")]
        public float sideSpinMultiplier = 1.0f;

        [OpenPuttFoldoutGroup("Settings")]
        [Range(0f, 5f), Tooltip("Multiplier for backspin generated by loft, which becomes lift on the ball")]
        public float backspinMultiplier = 1.0f;

        [OpenPuttFoldoutGroup("Settings")]
        [Tooltip("Scales the effective launch loft (and backspin) down as clubhead speed rises. Leave empty to use the built-in default curve.")]
        public AnimationCurve loftSpeedFalloff;

        [OpenPuttFoldoutGroup("Settings")]
        public AnimationCurve hitForceMultiplier;

        [NonSerialized]
        private AnimationCurve clubHeadDirectionInfluence;

        [NonSerialized]
        private AnimationCurve momentumLossByAngle;

        private int bufferIndex = 0;

        /// <summary>
        /// Tracks the path of the club head so we can work out an average velocity over several frames.<br/>
        /// MUST be the same length as lastPositionRotations
        /// </summary>
        private Vector3[] lastPositions = new Vector3[16];

        /// <summary>
        /// Tracks the rotation of the club head alongside lastPositions (with referenceClubHeadColliderRotationOffset applied).<br/>
        /// MUST be the same length as lastPositions
        /// </summary>
        private Quaternion[] lastPositionRotations = new Quaternion[16];

        /// <summary>
        /// Time.timeAsDouble of each lastPositions entry. MUST be the same length as lastPositions
        /// </summary>
        private double[] lastPositionTimes = new double[16];

        /// <summary>
        /// Where the ball was when the hit was detected, for working out the contact time once the next frame is known.
        /// </summary>
        private Vector3 hitBallPosition;

        /// <summary>
        /// Ball position before this physics step. Collisions are reported after the step, when the club has already pushed the ball.
        /// </summary>
        private Vector3 ballPositionBeforeStep;

        /// <summary>
        /// Club head centre at the start of the frame segment the contact was found in - tells which side of the head the ball was on.
        /// </summary>
        private Vector3 hitClubCentreBeforeContact;

        /// <summary>
        /// Which side of the head has been facing the ball while the club sits near it: +1 = the face side, -1 = the other side.
        /// Averaged over LINE_UP_MEMORY_SECONDS, so it says which way the player is lining up to hit.
        /// </summary>
        private float lineUpSide;

        private const float LINE_UP_RANGE = 0.3f;
        private const float LINE_UP_MEMORY_SECONDS = 0.5f;

        /// <summary>
        /// True while a detected hit is waiting for the next PostLateUpdate to be passed to the ball.
        /// </summary>
        private bool hitPending;

        /// <summary>
        /// Club head position in the tracked hand's local space, worked out when the hit is applied
        /// (in PostLateUpdate, where the hand sample and the club pose are from the same frame).
        /// </summary>
        private Vector3 hitClubHeadOffset;

        /// <summary>
        /// Club head rotation in the tracked hand's local space, latched alongside hitClubHeadOffset so the
        /// face can be rebuilt from the hand's rotation at the moment of contact.
        /// </summary>
        private Quaternion hitClubLocalRotation = Quaternion.identity;

        /// <summary>
        /// Which hand the pending hit was swung with, latched at detection.
        /// </summary>
        private VRCPlayerApi.TrackingDataType hitHand;

        /// <summary>
        /// Estimated Time.timeAsDouble the club actually met the ball, interpolated along the frame's club movement.
        /// </summary>
        private double hitContactTime;

        /// <summary>
        /// Last frame's length and how much physics time has run since, used to spread the club's
        /// movement over every physics step in a frame instead of covering it all in the first one.
        /// </summary>
        private float lastFrameDeltaTime;
        private float physicsTimeThisFrame;

        /// <summary>
        /// Time.time after which the club is allowed to register another hit.
        /// </summary>
        private float nextHitAllowedTime = -1f;

        private Vector3 lastHitWorldPos = Vector3.zero;

        [NonSerialized]
        private AnimationCurve easeInOut = AnimationCurve.EaseInOut(0, 0, 1, 1);

        /// <summary>
        /// Tracks the last frames velocity with some smoothing (filtering out Vector3.zero and small moves)
        /// </summary>
        public Vector3 FrameVelocitySmoothed { get; private set; }

        /// <summary>
        /// Tracks the velocity with extra smoothing and is used for scaling this collider up and down (filtering out Vector3.zero and small moves)
        /// </summary>
        private Vector3 FrameVelocitySmoothedForScaling { get; set; }

        /// <summary>
        /// Logs the velocity magnitude of the last ball hit
        /// </summary>
        public float LastKnownHitVelocity { get; private set; }

        /// <summary>
        /// Logs the how much of the balls direction was biased towards the angle of the club head instead of velocity direction
        /// </summary>
        public float LastKnownHitDirBias { get; private set; }

        /// <summary>
        /// Logs kind of collision occured that trigger a ball hit (trigger,sweep,collision)
        /// </summary>
        public string LastKnownHitType { get; private set; }

        /// <summary>
        /// Minimum smoothed club head speed (m/s) before the anti-tunneling sweep test is worth running
        /// </summary>
        private const float MIN_SWEEP_SPEED = 0.005f;

        private bool clubIsTouchingBall;

        private bool CanTrackVelocity => framesSinceClubArmed > 3 && !hitPending;

        /// <summary>
        /// Whether a new hit may be registered right now. Separate from CanTrackVelocity so the
        /// post-hit cooldown blocks double-hits without also freezing velocity tracking and collider scaling.
        /// </summary>
        private bool CanRegisterHit => CanTrackVelocity && Time.time >= nextHitAllowedTime && !IsArmGuarded;

        /// <summary>
        /// True just after the club was armed close to the ball - the ball is ignored until it passes.
        /// </summary>
        private bool IsArmGuarded => armedNearBall && Time.time - armedTime < armGuardSeconds;

        private float armedTime;
        private bool armedNearBall;
        private int framesSinceClubArmed = -1;
        private bool _initialized = false;

        /// <summary>
        /// Cached GetComponent lookup for the current target's Rigidbody, refreshed only when the target changes.
        /// </summary>
        private Transform cachedTargetTransform;
        private Rigidbody cachedTargetRigidbody;

        private Transform CurrentTarget
        {
            get
            {
                if (Utilities.IsValid(targetOverride) && targetOverride.gameObject.activeSelf)
                    return targetOverride;
                return putterTarget.transform;
            }
        }

        void Start()
        {
            Initialize();

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Fills in missing references and default curves. Safe to call before Start has run.
        /// </summary>
        private void Initialize()
        {
            LastKnownHitType = string.Empty;

            if (!Utilities.IsValid(golfClubHeadCollider))
                golfClubHeadCollider = GetComponent<BoxCollider>();

            if (!Utilities.IsValid(myRigidbody))
                myRigidbody = GetComponent<Rigidbody>();

            if (Utilities.IsValid(golfBall) && !Utilities.IsValid(ballCollider))
                ballCollider = golfBall.GetComponent<SphereCollider>();

            InitCurves();

            _initialized = true;
        }

        /// <summary>
        /// Builds default tuning curves used by HandleBallHit for any curves not already set in the inspector.
        /// </summary>
        private void InitCurves()
        {
            if (!Utilities.IsValid(clubHeadDirectionInfluence) || clubHeadDirectionInfluence.length == 0)
            {
                clubHeadDirectionInfluence = new AnimationCurve();
                clubHeadDirectionInfluence.AddKey(0f, 0.95f);       // High influence for very slow speeds (near perfect putts)
                clubHeadDirectionInfluence.AddKey(3f, 0.75f);       // Influence drops slightly by faster putting/slow chipping speeds
                clubHeadDirectionInfluence.AddKey(10f, 0.6f);       // Face angle still dominant for chipping/pitching speeds
                clubHeadDirectionInfluence.AddKey(30f, 0.45f);      // Face angle remains the main driver of direction for iron/drive speeds
                clubHeadDirectionInfluence.AddKey(40f, 0.4f);       // Swing path gets a bit more say at very fast speeds, but face angle still leads
                clubHeadDirectionInfluence.SmoothTangents(0, 0.5f); // Smooth the transition
                clubHeadDirectionInfluence.SmoothTangents(1, 0.5f);
                clubHeadDirectionInfluence.SmoothTangents(2, 0.5f);
                clubHeadDirectionInfluence.SmoothTangents(3, 0.5f);
                clubHeadDirectionInfluence.preWrapMode = WrapMode.Clamp;
                clubHeadDirectionInfluence.postWrapMode = WrapMode.Clamp;
            }

            if (!Utilities.IsValid(momentumLossByAngle) || momentumLossByAngle.length == 0)
            {
                momentumLossByAngle = new AnimationCurve();
                momentumLossByAngle.AddKey(-1f, 0.0f);
                momentumLossByAngle.AddKey(0f, 0.5f);
                momentumLossByAngle.AddKey(.5f, 0.9f);
                momentumLossByAngle.AddKey(1f, 1.0f);
                momentumLossByAngle.preWrapMode = WrapMode.Clamp;
                momentumLossByAngle.postWrapMode = WrapMode.Clamp;
            }

            if (!Utilities.IsValid(hitForceMultiplier) || hitForceMultiplier.length == 0)
            {
                hitForceMultiplier = new AnimationCurve();
                hitForceMultiplier.AddKey(0, 1);
                hitForceMultiplier.AddKey(10, 2);
            }

            if (!Utilities.IsValid(loftSpeedFalloff) || loftSpeedFalloff.length == 0)
            {
                loftSpeedFalloff = new AnimationCurve();
                loftSpeedFalloff.AddKey(0f, 1.0f);   // Full loft at normal/course speeds
                loftSpeedFalloff.AddKey(30f, 0.7f);  // Flattening out as the swing gets fast
                loftSpeedFalloff.AddKey(60f, 0.45f); // Hard range bombs launch much flatter
                loftSpeedFalloff.SmoothTangents(0, 0.5f);
                loftSpeedFalloff.SmoothTangents(1, 0.5f);
                loftSpeedFalloff.SmoothTangents(2, 0.5f);
                loftSpeedFalloff.preWrapMode = WrapMode.Clamp;
                loftSpeedFalloff.postWrapMode = WrapMode.Clamp;
            }
        }

        /// <summary>
        /// Called when the collider is switched on - Moves the collider to the club head without any velocity
        /// </summary>
        private void OnEnable()
        {
            framesSinceClubArmed = 0;
            golfClubHeadCollider.isTrigger = true;
            clubIsTouchingBall = false;
            hitPending = false;
            nextHitAllowedTime = -1f;
            armedTime = Time.time;
            lineUpSide = 0f;
            armedNearBall = Utilities.IsValid(golfBall) && Utilities.IsValid(putterTarget)
                            && Vector3.Distance(putterTarget.transform.TransformPoint(putterTarget.center), golfBall.transform.position) < armGuardDistance;

            if (armedNearBall && Utilities.IsValid(openPutt) && openPutt.debugMode)
                OpenPuttUtils.Log(this, $"Club armed {armGuardDistance}m or less from the ball - ignoring it for {armGuardSeconds * 1000f:F0}ms");

            // Start each swing with clean debug lines - leftovers from the last hit read as current tracking
            if (Utilities.IsValid(visual))
                visual.ClearLines();

            MoveToClubWithoutVelocity();
        }

        /// <summary>
        /// Resizes collider to match the club head size. Also scales the collider based on the speed of the club head. Faster speeds will make the collider larger.
        /// </summary>
        private void ResizeClubCollider()
        {
            if (!Utilities.IsValid(golfClubHeadCollider))
                return;

            if (maxSpeedForScaling <= 0f)
                maxSpeedForScaling = 10f;

            var speed = easeInOut.Evaluate(FrameVelocitySmoothedForScaling.magnitude / maxSpeedForScaling);

            var colliderSize = !Utilities.IsValid(targetOverride) ? putterTarget.size : new Vector3(.05f, .3f, .1f);
            var colliderCenter = !Utilities.IsValid(targetOverride) ? putterTarget.center : Vector3.zero;

            var minSize = Vector3.Scale(colliderSize, putterTarget.transform.lossyScale);
            var maxSize = Vector3.Scale(minSize, maxSpeedScale);

            golfClubHeadCollider.center = colliderCenter;
            golfClubHeadCollider.size = Vector3.Lerp(minSize, maxSize, speed);
        }


        private void FixedUpdate()
        {
            if (!Utilities.IsValid(myRigidbody) || !Utilities.IsValid(putterTarget))
            {
                enabled = false;
                return;
            }

            // Make sure rigidbodies are awake
            myRigidbody.WakeUp();
            golfBall._Wakeup();

            ballPositionBeforeStep = golfBall.transform.position;

            // We can assume if FixedUpdate is running, the club is armed
            if (clubIsTouchingBall)
                framesSinceClubArmed = 0;
            else
                framesSinceClubArmed += 1;

            // Non-trigger colliders can actually track fast hits
            golfClubHeadCollider.isTrigger = !CanTrackVelocity || clubIsTouchingBall || IsArmGuarded;

            // Most recent position is at the previous index
            var previousIndex = (bufferIndex == 0) ? lastPositions.Length - 1 : bufferIndex - 1;
            var targetPos = lastPositions[previousIndex];
            var targetRot = lastPositionRotations[previousIndex];

            // Work out velocity needed to reach the target position
            var deltaPos = targetPos - myRigidbody.position;

            // Spread the frame's movement over its physics steps so the club moves at hand speed.
            // Aims to arrive a little early (0.9) so a shorter frame doesn't leave it short of the target.
            var timeToTarget = Mathf.Max(lastFrameDeltaTime * 0.9f - physicsTimeThisFrame, Time.fixedDeltaTime);
            physicsTimeThisFrame += Time.fixedDeltaTime;

            var newVel = deltaPos / timeToTarget;

            if (newVel.magnitude > 0f)
                myRigidbody.velocity = newVel;

            // Rotation following
            var deltaRot = targetRot * Quaternion.Inverse(transform.rotation);
            deltaRot.ToAngleAxis(out var angle, out var axis);
            if (angle > 180.0f)
                angle -= 360.0f;

            if (angle != 0 && !myRigidbody.isKinematic)
                myRigidbody.angularVelocity = axis * (angle * Mathf.Deg2Rad / timeToTarget);

            if (CanRegisterHit && !clubIsTouchingBall)
            {
                // Sweep this step's movement to catch the ball before the club can pass through it.
                // Gated on the smoothed velocity so a single noisy tracking frame during a slow putt
                // can't drop us under the threshold and skip the tunneling check.
                var stepDistance = newVel.magnitude * Time.fixedDeltaTime;
                if (FrameVelocitySmoothed.sqrMagnitude > MIN_SWEEP_SPEED * MIN_SWEEP_SPEED && stepDistance > 0f && myRigidbody.SweepTest(newVel.normalized, out var hit, stepDistance))
                {
                    // We only care if this collided with the local players ball, and only if it's ahead of the swing (stops backswings hitting it)
                    if (Utilities.IsValid(hit.collider) && hit.collider.gameObject == golfBall.gameObject && Vector3.Dot(golfBall.transform.position - myRigidbody.position, newVel) > 0f)
                    {
                        LastKnownHitType = "(B-Sweep)";
                        lastHitWorldPos = hit.point;
                        BeginHit();
                    }
                }
            }
        }

        private void UpdateVelocity()
        {
            var target = CurrentTarget;
            var currentPos = target.position;
            var currentRot = target.rotation;

            // Only re-run GetComponent when the target actually changes (e.g. targetOverride toggling)
            if (target != cachedTargetTransform)
            {
                cachedTargetTransform = target;
                cachedTargetRigidbody = target.GetComponent<Rigidbody>();
            }

            if (Utilities.IsValid(cachedTargetRigidbody))
            {
                currentPos = cachedTargetRigidbody.position;
                currentRot = cachedTargetRigidbody.rotation;
            }

            // Calculate velocity from the most recent position (which is at the previous index)
            var previousIndex = (bufferIndex == 0) ? lastPositions.Length - 1 : bufferIndex - 1;
            var prevPos = lastPositions[previousIndex];

            var currFrameVelocity = Vector3.zero;
            if (prevPos != Vector3.zero)
                currFrameVelocity = ((currentPos - prevPos) / Time.deltaTime).Sanitized();

            // Store current position in the buffer at the current index
            lastPositions[bufferIndex] = currentPos;
            lastPositionTimes[bufferIndex] = Time.timeAsDouble;
            lastPositionRotations[bufferIndex] = currentRot * Quaternion.Euler(referenceClubHeadColliderRotationOffset);

            // Move to next position in circular buffer
            bufferIndex = (bufferIndex + 1) % lastPositions.Length;

            // Skip velocity smoothing on first frame only
            if (!CanTrackVelocity)
            {
                // A waiting hit still needs this speed when the collider is following a foot
                if (!hitPending)
                    FrameVelocitySmoothed = Vector3.zero;
                FrameVelocitySmoothedForScaling = Vector3.zero;
                return;
            }

            // Improved velocity smoothing
            var t = 1f - Mathf.Exp(-60f * Time.deltaTime);
            var tScaling = 1f - Mathf.Exp(-30f * Time.deltaTime);

            FrameVelocitySmoothed = Vector3.Lerp(FrameVelocitySmoothed, currFrameVelocity, t).Sanitized();
            FrameVelocitySmoothedForScaling = Vector3.Lerp(FrameVelocitySmoothedForScaling, currFrameVelocity, tScaling).Sanitized();
        }

        public override void PostLateUpdate()
        {
            // Physics for the next frame spreads the club's movement over roughly this long
            lastFrameDeltaTime = Time.deltaTime;
            physicsTimeThisFrame = 0f;

            UpdateVelocity();

            // Scale club collider based on current smoothed speed
            ResizeClubCollider();

            if (hitPending)
                ApplyPendingHit();
            else
                UpdateLineUpSide();
        }

        /// <summary>
        /// Club face direction flattened against up. The face points along the club's right vector in the left hand, and its negative in the right hand.
        /// </summary>
        private Vector3 GetFlatFaceDirection(Vector3 clubRight, Vector3 up)
        {
            var face = golfClub.CurrentHand == VRC_Pickup.PickupHand.Left ? clubRight : -clubRight;
            return golfBall.gravityMagnitude > .01f ? face.FlattenDirection(up) : face.normalized;
        }

        /// <summary>
        /// Follows which side of the head faces the ball while the club is close to it.
        /// </summary>
        private void UpdateLineUpSide()
        {
            if (golfClub.CurrentHand == VRC_Pickup.PickupHand.None || !Utilities.IsValid(golfBall))
                return;

            var toBall = golfBall.transform.position - putterTarget.transform.TransformPoint(putterTarget.center);
            if (toBall.sqrMagnitude > LINE_UP_RANGE * LINE_UP_RANGE)
                return;

            var side = Vector3.Dot(GetFlatFaceDirection(putterTarget.transform.right, -golfBall.gravityDirection), toBall) >= 0f ? 1f : -1f;
            lineUpSide = Mathf.Lerp(lineUpSide, side, 1f - Mathf.Exp(-Time.deltaTime / LINE_UP_MEMORY_SECONDS));
        }

        /// <summary>
        /// Latches a freshly detected hit. It's applied in PostLateUpdate, once the tracker has the
        /// frame after contact, so the swing can be measured on both sides of the ball.
        /// </summary>
        private void BeginHit()
        {
            hitPending = true;
            hitHand = golfClub.CurrentHand == VRC_Pickup.PickupHand.Left ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand;
            hitBallPosition = ballPositionBeforeStep;
        }

        /// <summary>
        /// Works out when the club met the ball: when the club head's centre passed closest to the ball's centre.<br/>
        /// Run once the frame after detection is recorded - the collider grows with speed, so the hit is usually
        /// detected before the club head's centre reaches the ball, inside a segment that wasn't known yet.
        /// </summary>
        private double EstimateContactTime(Vector3 ballPosition)
        {
            var headCentre = Vector3.Scale(golfClubHeadCollider.center, transform.lossyScale);

            var newerIndex = (bufferIndex == 0) ? lastPositions.Length - 1 : bufferIndex - 1;
            var bestTime = lastPositionTimes[newerIndex];
            var bestDistance = Mathf.Infinity;

            // A frame can have zero or several physics steps, so check a few segments back
            for (var framesAgo = 0; framesAgo < 4; framesAgo++)
            {
                var olderIndex = (newerIndex == 0) ? lastPositions.Length - 1 : newerIndex - 1;
                var olderTime = lastPositionTimes[olderIndex];
                if (olderTime <= 0d || olderTime >= lastPositionTimes[newerIndex]) break;

                var segmentStart = lastPositions[olderIndex] + lastPositionRotations[olderIndex] * headCentre;
                var segment = lastPositions[newerIndex] + lastPositionRotations[newerIndex] * headCentre - segmentStart;

                var fraction = 1f;
                if (segment.sqrMagnitude > 0.0000001f)
                    fraction = Mathf.Clamp01(Vector3.Dot(ballPosition - segmentStart, segment) / segment.sqrMagnitude);

                var distance = Vector3.Distance(ballPosition, segmentStart + segment * fraction);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTime = olderTime + (lastPositionTimes[newerIndex] - olderTime) * fraction;
                    hitClubCentreBeforeContact = segmentStart;
                }

                newerIndex = olderIndex;
            }

            return bestTime;
        }

        /// <summary>
        /// Consumes the pending hit, opens the cooldown window and sends the result to the ball.
        /// </summary>
        private void ApplyPendingHit()
        {
            hitPending = false;

            // Hold off further detections briefly - the club is still overlapping the ball right now,
            // so without this a single swing can register a second hit on the very next frame
            nextHitAllowedTime = Time.time + minSecondsBetweenHits;

            hitContactTime = EstimateContactTime(hitBallPosition);

            // Lever arm from this frame's hand sample and club pose, which are both post-IK here
            if (Utilities.IsValid(openPutt) && Utilities.IsValid(openPutt.controllerTracker))
            {
                // The tracker may not have run its PostLateUpdate yet this frame
                openPutt.controllerTracker._RecordCurrentFrame();

                hitClubHeadOffset = openPutt.controllerTracker.CalculateLocalOffsetFromWorldPosition(hitHand, putterTarget.transform.TransformPoint(putterTarget.center));
                hitClubLocalRotation = openPutt.controllerTracker.CalculateLocalRotationFromWorldRotation(hitHand, putterTarget.transform.rotation);
            }

            HandleBallHit(Vector3.zero, Vector3.zero);
        }

        private void OnCollisionEnter(Collision collision)
        {
            // We only care if this collided with the local players ball
            if (!Utilities.IsValid(collision) || !Utilities.IsValid(collision.rigidbody) || collision.rigidbody.gameObject != golfBall.gameObject)
                return;

            // Stops players from launching the ball by placing the club inside the ball and arming it,
            // and stops the same swing registering again while the club is still overlapping the ball
            if (!CanRegisterHit)
                return;

            LastKnownHitType = "(Collision)";

            if (collision.contactCount > 0)
            {
                var contact = collision.GetContact(0);
                if (Utilities.IsValid(contact))
                    lastHitWorldPos = contact.point;
            }

            BeginHit();
        }

        private void OnTriggerEnter(Collider other)
        {
            // Only the local player's ball should affect the club's contact state - without this any
            // trigger volume in the world flips it and changes whether hits get tracked
            if (!Utilities.IsValid(other) || other.gameObject != golfBall.gameObject) return;

            // Overlapping while guarded counts too, so the club stays a trigger until it leaves the ball
            if (framesSinceClubArmed > 5 && !IsArmGuarded) return;

            clubIsTouchingBall = true;
            if (openPutt.debugMode)
                OpenPuttUtils.Log(this, "Player armed the club and instantly hit the ball (collision).. ignoring this collision");
        }

        private void OnTriggerExit(Collider other)
        {
            if (!Utilities.IsValid(other) || other.gameObject != golfBall.gameObject) return;

            clubIsTouchingBall = false;
            if (openPutt.debugMode)
                OpenPuttUtils.Log(this, "Club is no longer in contact with the ball");
        }

        private void OnCollisionExit(Collision collision)
        {
            if (!Utilities.IsValid(collision) || !Utilities.IsValid(collision.rigidbody) || collision.rigidbody.gameObject != golfBall.gameObject)
                return;

            framesSinceClubArmed = 0;
        }

        public void HandleBallHit(Vector3 overrideHitVelocity, Vector3 overrideClubDirection)
        {
            if (!Utilities.IsValid(openPutt) || !Utilities.IsValid(playerManager))
            {
                OpenPuttUtils.LogError(this, "Missing references on GolfClubCollider! Cannot handle the ball hit!");
                return;
            }

            if (!_initialized)
                Initialize();

            var hasGravity = golfBall.gravityMagnitude > .01f;
            var currentCourse = playerManager.CurrentCourse;
            var currentCourseIsDrivingRange = Utilities.IsValid(currentCourse) && currentCourse.courseType != CourseType.Standard;

            // Volleying an already-airborne ball shouldn't get relaunched at the club's loft angle/backspin - just redirect it
            var isMidairHit = golfBall.BallIsMoving && !golfBall.OnGround;

            // Make sure the player isn't hitting with a club that isn't allowed on this course
            if (Utilities.IsValid(currentCourse))
            {
                if (!currentCourse._IsClubAllowed(golfClub.ClubType))
                    golfClub.ClubType = currentCourse._GetFirstAllowedClub();
            }
            else if (!openPutt.allowAnyClubOffCourse && golfClub.ClubType != GolfClubType.Putter)
            {
                golfClub.ClubType = GolfClubType.Putter;
            }

            // Hits detected by this collider are measured around their contact time. External callers
            // (desktop input, volleying an airborne ball) pass an override velocity instead.
            var usingLatchedHit = overrideHitVelocity.sqrMagnitude <= 0f;

            var tracker = playerManager.openPutt.controllerTracker;
            var clubHeadVelocity = Vector3.zero;

            // A zero override from outside (e.g. a contact with no enter velocity) has no fresh contact time
            var hasFreshContact = usingLatchedHit && Time.timeAsDouble - hitContactTime < 0.25d;
            if (usingLatchedHit)
            {
                if (hasFreshContact)
                    clubHeadVelocity = tracker.GetVelocityAroundTime(hitHand, hitClubHeadOffset, hitContactTime, contactFitWindowSeconds, contactFitMinSamples, contactFitMaxSecondsAfter);
                else
                    clubHeadVelocity = tracker.GetVelocityAtOffset(hitHand, hitClubHeadOffset);
            }

            var directionOfTravel = usingLatchedHit ? clubHeadVelocity : overrideHitVelocity;
            var velocityMagnitude = directionOfTravel.magnitude;

            var sideSpin = Vector3.zero;

            var gravityUp = -golfBall.gravityDirection;

            // Ground the ball is resting on, so putts on slopes and banked track run along the surface
            var surfaceUp = hasGravity && !isMidairHit ? golfBall._GetGroundNormalForHit() : gravityUp;

            var isAttachedToClub = !Utilities.IsValid(targetOverride);

            // Midair hits keep their real (unflattened) swing direction instead of being flattened+relofted
            if (golfBall.gravityMagnitude > 0f && !isMidairHit)
                directionOfTravel = directionOfTravel.FlattenDirection(surfaceUp);

            // Collider is following something other than the club - use its rigidbody velocity instead, no side spin
            if (!isAttachedToClub)
            {
                directionOfTravel = FrameVelocitySmoothed;
                velocityMagnitude = FrameVelocitySmoothed.magnitude;
            }

            // Capture the horizontal travel direction, used for face angle/spin calculations below.
            // Computed independently of the flatten skip above - faceDirection is always horizontal, so this must be too or the dot products below go wrong for midair hits.
            var flatDirectionOfTravel = (hasGravity ? directionOfTravel.FlattenDirection(surfaceUp) : directionOfTravel.normalized).Sanitized();

            // Dynamic loft: flattens launch loft/backspin as clubhead speed rises (driving range only)
            var loftFalloff = currentCourseIsDrivingRange ? loftSpeedFalloff.Evaluate(velocityMagnitude) : 1f;

            var shouldApplyLoft = hasGravity && !isMidairHit;
            var launchLoft = golfClub.ClubType.GetTypicalLaunchAngle() * loftFalloff;

            directionOfTravel = directionOfTravel.normalized.Sanitized();

            var rawDirectionOfTravel = shouldApplyLoft ? ApplyLoft(directionOfTravel, surfaceUp, launchLoft) : directionOfTravel;
            var faceAngleDiffToDirection = 1f;
            LastKnownHitDirBias = 0;

            // Only for the debug log
            var pathFlipped = false;
            var usedLineUpSide = false;

            if (isAttachedToClub)
            {
                // Work out which way the club head is facing (And correct if player is holding it backwards)
                var faceDirection = Vector3.zero;
                if (golfClub.CurrentHand != VRC_Pickup.PickupHand.None)
                {
                    // Face as it was at contact - the hit is applied a frame later, when the wrist has already turned further
                    var clubRight = putterTarget.transform.right;
                    if (hasFreshContact)
                        clubRight = tracker.GetRotationAtTime(hitHand, hitContactTime) * hitClubLocalRotation * Vector3.right;

                    faceDirection = GetFlatFaceDirection(clubRight, surfaceUp);
                }

                if (overrideClubDirection.sqrMagnitude > 0f)
                    faceDirection = overrideClubDirection.normalized;
                // Desktop/mobile have no way to aim the face, so square it to the shot and the ball flies straight
                else if (!usingLatchedHit)
                    faceDirection = flatDirectionOfTravel;

                if (hasFreshContact && faceDirection.sqrMagnitude > 0f)
                {
                    // Which side of the head the ball sat on before contact. On slow, wobbly hits the measured
                    // path is mostly noise, so it mustn't decide which way the face is pushing.
                    var contactSide = Vector3.Dot(faceDirection, hitBallPosition - hitClubCentreBeforeContact);

                    // Club beside the ball rather than behind it - fall back on the side that's been facing the ball
                    var ballRadius = Utilities.IsValid(ballCollider) ? ballCollider.radius * ballCollider.transform.lossyScale.x : 0.02f;
                    if (Mathf.Abs(contactSide) < ballRadius && Mathf.Abs(lineUpSide) > 0.5f)
                    {
                        contactSide = lineUpSide;
                        usedLineUpSide = true;
                    }

                    var hitSide = contactSide >= 0f ? faceDirection : -faceDirection;

                    // The ball can only leave away from the club, so mirror a path that points back into it
                    if (Vector3.Dot(flatDirectionOfTravel, hitSide) < 0f)
                    {
                        directionOfTravel = Vector3.Reflect(directionOfTravel, hitSide);
                        flatDirectionOfTravel = Vector3.Reflect(flatDirectionOfTravel, hitSide);
                        pathFlipped = true;
                    }
                }

                if (faceDirection.sqrMagnitude > 0f)
                {
                    faceAngleDiffToDirection = Vector3.Dot(faceDirection, flatDirectionOfTravel);

                    // Putter can hit with both sides - check if the player used the "backside"
                    if ((golfClub.ClubType == GolfClubType.Putter || !hasGravity) && faceAngleDiffToDirection < 0f)
                    {
                        faceDirection = -faceDirection;
                        faceAngleDiffToDirection = -faceAngleDiffToDirection;
                    }

                    // Stuff we can only do if people aren't hitting balls at stupid angles
                    if (faceAngleDiffToDirection > .2f)
                    {
                        // Face direction bias based on speed
                        LastKnownHitDirBias = clubHeadDirectionInfluence.Evaluate(velocityMagnitude);
                        directionOfTravel = directionOfTravel.BiasedDirection(faceDirection, LastKnownHitDirBias);
                    }

                    // Apply the momentum loss due to angle
                    velocityMagnitude *= momentumLossByAngle.Evaluate(faceAngleDiffToDirection);

                    // Side spin
                    if (hasGravity && golfClub.ClubType != GolfClubType.Putter)
                    {
                        // More angle past the dead zone => Faster side spin
                        var faceToPathAngle = Vector3.Angle(faceDirection, flatDirectionOfTravel);
                        var rawSpinMagnitude = Mathf.InverseLerp(sideSpinDeadZone, sideSpinFullAngle, faceToPathAngle);
                        var sideSpinSpeed = rawSpinMagnitude * velocityMagnitude * sideSpinMultiplier;

                        // Sign read against the ground both are flattened onto; axis stays on gravity as the curve happens in the air
                        var crossProduct = Vector3.Cross(flatDirectionOfTravel, faceDirection);
                        var sideSpinAxis = Vector3.Dot(crossProduct, surfaceUp) < 0 ? gravityUp : -gravityUp;
                        sideSpin = sideSpinAxis * sideSpinSpeed;

                        // Backspin from loft turns into lift so lofted shots float and land soft (independent of face angle)
                        if (!isMidairHit)
                        {
                            var backspinAxis = Vector3.Cross(gravityUp, flatDirectionOfTravel).normalized;
                            var loftRadians = golfClub.ClubType.GetTypicalLoft() * Mathf.Deg2Rad;
                            var backspinSpeed = Mathf.Sin(loftRadians) * velocityMagnitude * backspinMultiplier * loftFalloff;
                            sideSpin += backspinAxis * backspinSpeed;
                        }
                    }
                }
            }

            // Loft goes on after the face bias - the face direction is flat, so biasing a lofted direction towards it flattens the launch
            if (shouldApplyLoft)
                directionOfTravel = ApplyLoft(directionOfTravel, surfaceUp, launchLoft);

            // Scale the velocity back up a bit
            velocityMagnitude *= hitForceMultiplier.Evaluate(velocityMagnitude);

            // Apply the players final hit force multiplier
            velocityMagnitude *= golfClub.forceMultiplier;

            // Lower-loft clubs transfer swing speed more efficiently (smash factor, normalized to Driver = 1.0)
            velocityMagnitude *= golfClub.ClubType.GetSmashFactor();

            var shouldClampSpeed = !Utilities.IsValid(currentCourse) || currentCourse.clampClubSpeed;

            if (shouldClampSpeed)
            {
                var allowedMax = golfClub.ClubType.GetTypicalMaxSpeed();
                if (velocityMagnitude > allowedMax)
                {
                    velocityMagnitude = allowedMax;
                    if (openPutt.debugMode)
                        OpenPuttUtils.Log(this, $"Ball hit velocity was clamped to {velocityMagnitude} (Club:{golfClub.ClubType})");
                }
            }

            // Put the direction and magnitude back together
            // Use the modified directionOfTravel which incorporates flattening and loft relative to gravity
            var velocity = directionOfTravel * velocityMagnitude;

            // Fix NaNs so we don't die
            velocity = velocity.Sanitized();

            // Ignore nothing hits
            if (velocity.magnitude < golfBall.minBallHitSpeed)
                return;

            if (openPutt.debugMode)
                OpenPuttUtils.Log(this, $"Ball has been hit! Velocity:{velocity.magnitude}{LastKnownHitType} Fit({tracker.LastFitSampleCount} samples, {tracker.LastFitSpanSeconds * 1000f:F0}ms, spike:{tracker.LastFitRejectedSpike}, contact {(Time.timeAsDouble - hitContactTime) * 1000d:F0}ms ago, armed {(Time.time - armedTime) * 1000f:F0}ms ago{(armedNearBall ? " near ball" : "")}{(pathFlipped ? ", path flipped" : "")}, line-up side {lineUpSide:F2}{(usedLineUpSide ? " used" : "")}) Loft({golfClub.ClubType.GetTypicalLoft()}) SideSpin({sideSpin}) DirectionOfTravel({directionOfTravel}) FaceAngle({faceAngleDiffToDirection})");

            LastKnownHitVelocity = velocity.magnitude;

            // A debug line renderer to show the resulting hit direction
            if (Utilities.IsValid(visual))
                visual.OnBallHit(golfBall.transform.position, lastHitWorldPos, velocity, rawDirectionOfTravel);

            // Register the hit with the ball
            golfBall._OnBallHit(velocity, sideSpin);
        }

        /// <summary>
        /// Tilts a direction upwards (away from gravity) by the given loft angle in degrees.
        /// </summary>
        private Vector3 ApplyLoft(Vector3 direction, Vector3 gravityUp, float loftDegrees)
        {
            var rotationAxis = Vector3.Cross(direction, gravityUp);
            if (rotationAxis.sqrMagnitude == 0)
                rotationAxis = Vector3.Cross(gravityUp, Vector3.Cross(Vector3.forward, gravityUp).normalized).normalized;

            return (Quaternion.AngleAxis(loftDegrees, rotationAxis) * direction).normalized.Sanitized();
        }

        private void MoveToClubWithoutVelocity()
        {
            if (!Utilities.IsValid(myRigidbody))
                return;

            var target = CurrentTarget;

            var targetRotation = target.rotation * Quaternion.Euler(referenceClubHeadColliderRotationOffset);

            myRigidbody.position = target.position;
            myRigidbody.rotation = targetRotation;

            if (!myRigidbody.isKinematic)
            {
                myRigidbody.velocity = Vector3.zero;
                myRigidbody.angularVelocity = Vector3.zero;
            }

            // Reset position buffers
            bufferIndex = 0;
            for (var i = 0; i < lastPositions.Length; i++)
            {
                lastPositions[i] = target.position;
                lastPositionRotations[i] = targetRotation;
                lastPositionTimes[i] = 0d;
            }

            // Reset stored velocities
            FrameVelocitySmoothed = Vector3.zero;
            FrameVelocitySmoothedForScaling = Vector3.zero;

            // Reset collider size
            ResizeClubCollider();
        }
    }
}