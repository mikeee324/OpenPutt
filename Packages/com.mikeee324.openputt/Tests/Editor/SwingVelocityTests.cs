using System;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using VRC.SDKBase;

namespace dev.mikeee324.OpenPutt.Tests
{
    /// <summary>
    /// Feeds synthetic swings into ControllerTracker at different framerates and checks the hit speed it measures.<br/>
    /// The swing is a pendulum around a shoulder pivot: hand on a short radius, club head further out,
    /// with a known speed and acceleration at the moment the club head passes the ball.
    /// </summary>
    public class SwingVelocityTests
    {
        private const float ClubHeadRadius = 1.5f;
        private const float HandRadius = 0.6f;
        private const float WindowSeconds = 0.1f;
        private const int MinSamples = 4;
        private const float MaxSecondsAfter = 0.025f;
        private const int Trials = 200;

        // Hours into an instance, where float timestamps would have lost precision
        private const double SessionTime = 7200.0;

        private static readonly Vector3 Pivot = new Vector3(0f, 1.2f, 0f);
        private static readonly Vector3 ClubHeadOffset = new Vector3(0f, -(ClubHeadRadius - HandRadius), 0f);
        private static readonly Vector3 BallContactPoint = Pivot + new Vector3(0f, -ClubHeadRadius, 0f);

        private GameObject trackerObject;
        private ControllerTracker tracker;

        private struct Stroke
        {
            public string Name;
            public float AngularSpeed; // rad/s at contact
            public float AngularAccel; // rad/s^2 at contact

            public Stroke(string name, float angularSpeed, float angularAccel)
            {
                Name = name;
                AngularSpeed = angularSpeed;
                AngularAccel = angularAccel;
            }

            public float TrueSpeed => ClubHeadRadius * AngularSpeed;
        }

        private static readonly Stroke SlowPuttAccelerating = new Stroke("slow putt, accelerating", 0.667f, 3f);
        private static readonly Stroke SlowPuttDecelerating = new Stroke("slow putt, decelerating", 0.667f, -3f);
        private static readonly Stroke FirmPuttDecelerating = new Stroke("firm putt, decelerating", 2f, -8f);
        private static readonly Stroke Drive = new Stroke("drive", 10f, 30f);

        private struct Conditions
        {
            public float Fps;
            public float FrameJitter; // +- fraction of a frame each frame length varies by
            public float StampError; // +- fraction of a frame the pose time differs from its timestamp
            public float PositionNoise; // metres, per axis
            public float SpikeMetres; // displaces the first sample after contact
            public float PullBackDelay; // seconds after contact the club gets yanked back, 0 = swings through
        }

        private struct Reading
        {
            public float OldError;
            public float NewError;
            public float NewDirectionError; // degrees off the club's travel at contact
            public bool SpikeRejected;
        }

        [SetUp]
        public void SetUp()
        {
            trackerObject = new GameObject("ControllerTracker (test)");
            tracker = trackerObject.AddComponent<ControllerTracker>();
            tracker.bufferSize = 30;
            tracker.trackingSmoothingSeconds = 0.022f;
            tracker.trackingRewindSeconds = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(trackerObject);
        }

        #region Tests

        [TestCase(20f, 0.09f)]
        [TestCase(30f, 0.05f)]
        [TestCase(72f, 0.02f)]
        [TestCase(90f, 0.02f)]
        public void HitSpeedMatchesSwingSpeed(float fps, float driveTolerance)
        {
            var conditions = Clean(fps);

            AssertAccurate(SlowPuttAccelerating, conditions, 0.02f, 0.03f);
            AssertAccurate(SlowPuttDecelerating, conditions, 0.02f, 0.03f);
            AssertAccurate(FirmPuttDecelerating, conditions, 0.02f, 0.03f);
            AssertAccurate(Drive, conditions, driveTolerance, 0.03f);
        }

        [Test]
        public void PuttSpeedIsTheSameAtEveryFramerate()
        {
            foreach (var stroke in new[] { SlowPuttAccelerating, FirmPuttDecelerating })
            {
                var at20 = Mean(Run(stroke, Clean(20f), 1), false);
                var at90 = Mean(Run(stroke, Clean(90f), 1), false);
                Assert.That(Mathf.Abs(at20 - at90), Is.LessThan(0.03f), $"{stroke.Name}: 20fps reads {Pct(at20)}, 90fps reads {Pct(at90)}");
            }
        }

        [TestCase(20f)]
        [TestCase(30f)]
        [TestCase(72f)]
        public void NewMethodIsMoreConsistentThanOld(float fps)
        {
            // Pose times that don't match Time.time exactly, like predicted tracking on an uneven framerate
            var conditions = Clean(fps);
            conditions.StampError = 0.25f;

            foreach (var stroke in new[] { SlowPuttAccelerating, FirmPuttDecelerating })
            {
                var readings = Run(stroke, conditions, 2);
                var oldSpread = StdDev(readings, true);
                var newSpread = StdDev(readings, false);
                Debug.Log($"Pose time error, {stroke.Name} at {fps}fps: new spread {Pct(newSpread)}, old spread {Pct(oldSpread)}");

                // Leaving out the follow-through costs some of the margin, so this only has to beat the old method
                Assert.That(newSpread, Is.LessThan(oldSpread), $"{stroke.Name} at {fps}fps: new spread {Pct(newSpread)}, old spread {Pct(oldSpread)}");
            }
        }

        // Below ~90fps the window holds too few samples to reject spikes safely
        [TestCase(90f)]
        [TestCase(120f)]
        public void TrackingSpikeIsRejected(float fps)
        {
            var conditions = Clean(fps);
            conditions.SpikeMetres = 0.03f;

            var readings = Run(FirmPuttDecelerating, conditions, 3);
            var rejected = 0;
            var worst = 0f;
            foreach (var reading in readings)
            {
                if (reading.SpikeRejected) rejected++;
                worst = Mathf.Max(worst, Mathf.Abs(reading.NewError));
            }

            Debug.Log($"Spike at {fps}fps: {rejected}/{Trials} rejected, worst {Pct(worst)}");
            Assert.That(rejected, Is.GreaterThan(Trials * 0.9f), $"Only {rejected}/{Trials} spikes were rejected");
            Assert.That(worst, Is.LessThan(0.05f), $"Worst hit with a spike was off by {Pct(worst)}");
        }

        [TestCase(20f)]
        [TestCase(30f)]
        [TestCase(90f)]
        public void ClubFaceIsReadAtContact(float fps)
        {
            // Wrist turning the face over through impact, still speeding up
            const float turnRate = 600f; // deg/s at contact
            const float turnAccel = 4000f; // deg/s^2

            var rng = new System.Random(5);
            var frame = 1.0 / fps;
            var worstNew = 0f;
            var worstLate = 0f;

            for (var trial = 0; trial < Trials; trial++)
            {
                tracker._ResetHistory();
                var contactTime = SessionTime + 2.0 + rng.NextDouble() * frame;
                var time = SessionTime;
                var contactFrame = -1;

                for (var i = 0; i < 1000; i++)
                {
                    var d = (float)(time - contactTime);
                    var rotation = Quaternion.AngleAxis(turnRate * d + 0.5f * turnAccel * d * d, Vector3.up);
                    tracker._RecordSample(time, Vector3.zero, Quaternion.identity, Vector3.zero, Quaternion.identity, Vector3.zero, rotation);

                    if (contactFrame < 0 && time >= contactTime)
                        contactFrame = i;

                    // Applied in PostLateUpdate of the frame after contact, like GolfClubCollider
                    if (contactFrame >= 0 && i == contactFrame + 1)
                    {
                        var atContact = tracker.GetRotationAtTime(VRCPlayerApi.TrackingDataType.RightHand, contactTime);
                        worstNew = Mathf.Max(worstNew, Quaternion.Angle(atContact, Quaternion.identity));
                        worstLate = Mathf.Max(worstLate, Quaternion.Angle(rotation, Quaternion.identity));
                        break;
                    }

                    time += frame * (1.0 + 0.25 * (rng.NextDouble() * 2.0 - 1.0));
                }
            }

            Debug.Log($"Club face at {fps}fps: worst error at contact {worstNew:F1} deg, read when applied {worstLate:F1} deg");
            Assert.That(worstNew, Is.LessThan(2.5f), $"Face at contact was off by up to {worstNew:F1} deg at {fps}fps (reading it when the hit is applied would be off by up to {worstLate:F1} deg)");
        }

        // Club stopped and pulled back up and sideways soon after contact, which must not leak into the hit
        // A drive at 20fps turns ~30 degrees per frame and the fit reaches back 3 frames, so its path bends
        [TestCase(20f, 12f)]
        [TestCase(30f, 6f)]
        [TestCase(72f, 3f)]
        [TestCase(90f, 3f)]
        public void PullBackAfterContactIsIgnored(float fps, float directionTolerance)
        {
            var conditions = Clean(fps);
            conditions.PullBackDelay = 1f / fps;

            foreach (var stroke in new[] { FirmPuttDecelerating, Drive })
            {
                var readings = Run(stroke, conditions, 6);
                var worstDirection = 0f;
                foreach (var reading in readings)
                    worstDirection = Mathf.Max(worstDirection, reading.NewDirectionError);

                var bias = Mean(readings, false);
                Debug.Log($"Pull back, {stroke.Name} at {fps}fps: speed {Pct(bias)} / {Pct(StdDev(readings, false))}, worst direction {worstDirection:F1} deg");
                Assert.That(Mathf.Abs(bias), Is.LessThan(0.1f), $"{stroke.Name} at {fps}fps reads {Pct(bias)} off when pulled back after contact");
                Assert.That(worstDirection, Is.LessThan(directionTolerance), $"{stroke.Name} at {fps}fps direction off by up to {worstDirection:F1} deg when pulled back after contact");
            }
        }

        [Test]
        public void TooFewSamplesStillGivesASpeed()
        {
            tracker._ResetHistory();
            var rotation = Quaternion.identity;
            for (var i = 0; i < 40; i++)
            {
                var time = SessionTime + i * 0.05;
                var position = new Vector3(i * 0.05f, 0f, 0f);
                tracker._RecordSample(time, Vector3.zero, rotation, Vector3.zero, rotation, position, rotation);
            }

            // Ask for more samples than exist inside the window - it should widen, not return zero
            var velocity = tracker.GetVelocityAroundTime(VRCPlayerApi.TrackingDataType.RightHand, Vector3.zero, SessionTime + 38 * 0.05, 0.01f, 4, MaxSecondsAfter);
            Assert.That(velocity.x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(tracker.LastFitSampleCount, Is.EqualTo(4));
        }

        /// <summary>
        /// Always passes - logs old vs new bias and spread for every stroke and framerate, for tuning.
        /// </summary>
        [Test]
        public void Report()
        {
            var report = new StringBuilder("Hit speed error vs true swing speed (bias / spread)\n");
            foreach (var stampError in new[] { 0f, 0.25f })
            {
                report.AppendLine($"\nPose time error +-{stampError * 100f:F0}% of a frame:");
                foreach (var stroke in new[] { SlowPuttAccelerating, SlowPuttDecelerating, FirmPuttDecelerating, Drive })
                {
                    foreach (var fps in new[] { 20f, 30f, 72f, 90f })
                    {
                        var conditions = Clean(fps);
                        conditions.StampError = stampError;
                        var readings = Run(stroke, conditions, 4);
                        report.AppendLine($"  {stroke.Name,-24} {fps,3:F0}fps   old {Pct(Mean(readings, true)),7} / {Pct(StdDev(readings, true)),6}   new {Pct(Mean(readings, false)),7} / {Pct(StdDev(readings, false)),6}");
                    }
                }
            }

            Debug.Log(report.ToString());
            Assert.Pass(report.ToString());
        }

        #endregion

        #region Simulation

        private static Conditions Clean(float fps)
        {
            return new Conditions
            {
                Fps = fps,
                FrameJitter = fps < 40f ? 0.25f : 0.05f,
                StampError = 0f,
                PositionNoise = 0.0005f,
                SpikeMetres = 0f,
            };
        }

        private void AssertAccurate(Stroke stroke, Conditions conditions, float biasTolerance, float spreadTolerance)
        {
            var readings = Run(stroke, conditions, 1);
            var bias = Mean(readings, false);
            var spread = StdDev(readings, false);
            Assert.That(Mathf.Abs(bias), Is.LessThan(biasTolerance), $"{stroke.Name} at {conditions.Fps}fps reads {Pct(bias)} off on average");
            Assert.That(spread, Is.LessThan(spreadTolerance), $"{stroke.Name} at {conditions.Fps}fps varies by {Pct(spread)} between identical swings");
        }

        private Reading[] Run(Stroke stroke, Conditions conditions, int seed)
        {
            var rng = new System.Random(seed);
            var readings = new Reading[Trials];
            for (var i = 0; i < Trials; i++)
                readings[i] = Swing(stroke, conditions, rng);
            return readings;
        }

        /// <summary>
        /// One swing: records frames up to contact, reads the old way (as the hit was detected), records the
        /// frame after contact and reads the new way (as the hit is applied in PostLateUpdate).
        /// </summary>
        private Reading Swing(Stroke stroke, Conditions c, System.Random rng)
        {
            tracker._ResetHistory();

            var frame = 1.0 / c.Fps;
            var contactTime = SessionTime + 2.0 + rng.NextDouble() * frame;

            var time = SessionTime;
            var previousHead = Vector3.zero;
            var previousTime = 0.0;
            var reading = new Reading();
            var oldVelocity = Vector3.zero;
            var contactFrame = -1;
            var estimatedContactTime = 0.0;

            for (var i = 0; i < 1000; i++)
            {
                var poseTime = time + c.StampError * frame * (rng.NextDouble() * 2.0 - 1.0);
                var d = (float)(poseTime - contactTime);
                var angle = stroke.AngularSpeed * d + 0.5f * stroke.AngularAccel * d * d;

                var rotation = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.forward);
                var handPosition = Pivot + rotation * new Vector3(0f, -HandRadius, 0f) + Noise(rng, c.PositionNoise);

                // Yank: stops the club within 30ms and drags it back, up and sideways
                var sinceYank = d - c.PullBackDelay;
                if (c.PullBackDelay > 0f && sinceYank > 0f)
                    handPosition += new Vector3(-1f, 0.6f, 0.4f).normalized * (0.5f * stroke.TrueSpeed / 0.03f * sinceYank * sinceYank);
                var headPosition = handPosition + rotation * ClubHeadOffset;

                if (contactFrame < 0 && poseTime >= contactTime)
                {
                    contactFrame = i;

                    // Same as GolfClubCollider.EstimateContactTime: how far along this frame's club movement the ball sits
                    var segment = headPosition - previousHead;
                    var fraction = Mathf.Clamp01(Vector3.Dot(BallContactPoint - previousHead, segment) / segment.sqrMagnitude);
                    estimatedContactTime = previousTime + (time - previousTime) * fraction;

                    if (c.SpikeMetres > 0f)
                        handPosition += Vector3.right * c.SpikeMetres;
                }

                tracker._RecordSample(time, Vector3.zero, Quaternion.identity, Vector3.zero, Quaternion.identity, handPosition, rotation);

                // Old: hit detected next frame in physics, before the tracker has that frame, read over the old 22ms window
                if (i == contactFrame)
                    oldVelocity = tracker.GetVelocityAtOffset(VRCPlayerApi.TrackingDataType.RightHand, ClubHeadOffset);

                // New: applied in PostLateUpdate of the frame after contact, fitted around the estimated contact time
                if (contactFrame >= 0 && i == contactFrame + 1)
                {
                    var newVelocity = tracker.GetVelocityAroundTime(VRCPlayerApi.TrackingDataType.RightHand, ClubHeadOffset, estimatedContactTime, WindowSeconds, MinSamples, MaxSecondsAfter);
                    reading.OldError = oldVelocity.magnitude / stroke.TrueSpeed - 1f;
                    reading.NewError = newVelocity.magnitude / stroke.TrueSpeed - 1f;
                    reading.NewDirectionError = Vector3.Angle(newVelocity, Vector3.right);
                    reading.SpikeRejected = tracker.LastFitRejectedSpike;
                    return reading;
                }

                previousHead = headPosition;
                previousTime = time;
                time += frame * (1.0 + c.FrameJitter * (rng.NextDouble() * 2.0 - 1.0));
            }

            throw new InvalidOperationException("Swing never reached the ball");
        }

        private static Vector3 Noise(System.Random rng, float sigma)
        {
            return new Vector3(Gaussian(rng), Gaussian(rng), Gaussian(rng)) * sigma;
        }

        private static float Gaussian(System.Random rng)
        {
            var u1 = 1.0 - rng.NextDouble();
            var u2 = rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        private static float Mean(Reading[] readings, bool old)
        {
            var sum = 0f;
            foreach (var r in readings)
                sum += old ? r.OldError : r.NewError;
            return sum / readings.Length;
        }

        private static float StdDev(Reading[] readings, bool old)
        {
            var mean = Mean(readings, old);
            var sum = 0f;
            foreach (var r in readings)
            {
                var e = (old ? r.OldError : r.NewError) - mean;
                sum += e * e;
            }

            return Mathf.Sqrt(sum / readings.Length);
        }

        private static string Pct(float fraction)
        {
            return $"{fraction * 100f:+0.0;-0.0}%";
        }

        #endregion
    }
}
