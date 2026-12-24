using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ModernWestern.TiltSimulator.Tests
{
    public sealed class TiltMathTests
    {
        [Test]
        public void Gravity_MatchesHowThePhoneIsHeld()
        {
            AssertNear(new Vector3(0f, 0f, -1f), TiltMath.GravityOf(HoldPose.Flat, Vector2.zero));

            AssertNear(new Vector3(0f, -1f, 0f), TiltMath.GravityOf(HoldPose.Upright, Vector2.zero));

            var inHand = TiltMath.GravityOf(HoldPose.InHand, Vector2.zero);

            Assert.Less(inHand.y, 0f, inHand.ToString());

            Assert.Less(inHand.z, 0f, inHand.ToString());

            Assert.AreEqual(1f, inHand.magnitude, 1e-4f);
        }

        [Test]
        public void RoundPad_ACircleOnThePad_IsACircleOfTilt_AndTheSquarePadsIsNot()
        {
            // A phone turned in a circle leans the same angle all the way round. The square pad turns the phone sideways
            // and then forward, so a circle on it leans less in the diagonals: a rhombus, not a circle.
            foreach (var radius in new[] { 0.25f, 0.5f, 0.75f, 0.9f })
            {
                var round = Leans_Internal(radius, true);

                var square = Leans_Internal(radius, false);

                Assert.AreEqual(1f, round.Min() / round.Max(), 1e-3f, $"round pad, radius {radius}: the same lean all the way round");

                Assert.AreEqual(radius * TiltSimulator.MaxTilt, round.Average(), 0.02f, $"round pad, radius {radius}: how far is the distance");

                if (radius >= 0.5f)
                {
                    Assert.Less(square.Min() / square.Max(), 0.99f, $"square pad, radius {radius}: not a cone");
                }
            }

            // The shadow of the game goes by the lean to the fourth (QuartIn): at 45 degrees the square pad's circle gives
            // 0.90 of the radius in its diagonals (0.896 measured), the round pad's 1.00.
            var diagonal = Leans_Internal(0.75f, false);

            Assert.AreEqual(0.896f, Mathf.Pow(diagonal.Min() / diagonal.Max(), 4f), 0.01f);
        }

        [Test]
        public void RoundPad_LeansTowardWhereTheDotIs_AndTheFourEdgesAreTheSame()
        {
            for (var degrees = 0f; degrees < 360f; degrees += 15f)
            {
                var point = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * 0.6f;

                var normal = TiltMath.OrientationOf(HoldPose.Upright, TiltMath.PadTilt(point, true)) * Vector3.forward;

                Assert.AreEqual(degrees, (Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg + 360f) % 360f, 0.05f, "toward the dot");
            }

            foreach (var edge in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                AssertNear(edge * TiltSimulator.MaxTilt, TiltMath.PadTilt(edge, true));

                AssertNear(edge * TiltSimulator.MaxTilt, TiltMath.PadTilt(edge, false));
            }

            // Past the circle it holds at the edge, in the same direction.
            var corner = TiltMath.PadTilt(Vector2.one, true);

            Assert.AreEqual(TiltSimulator.MaxTilt, Vector3.Angle(Vector3.forward, TiltMath.OrientationOf(HoldPose.Upright, corner) * Vector3.forward), 0.01f);
        }

        [Test]
        public void SquarePad_IsTheOneOfBefore_AndTheConeHelpersGoBothWays()
        {
            foreach (var point in new[] { new Vector2(0.3f, -0.8f), new Vector2(1f, 1f), new Vector2(-1f, 0.4f), new Vector2(2f, -3f) })
            {
                var clamped = new Vector2(Mathf.Clamp(point.x, -1f, 1f), Mathf.Clamp(point.y, -1f, 1f));

                AssertNear(clamped * TiltSimulator.MaxTilt, TiltMath.PadTilt(point, false));
            }

            foreach (var lean in new[] { new Vector2(10f, 20f), new Vector2(-45f, 0f), new Vector2(0f, -30f), new Vector2(31.8f, 31.8f), new Vector2(-40f, 40f) })
            {
                AssertNear(lean, TiltMath.ConeOf(TiltMath.ConeTilt(lean)));
            }
        }

        [Test]
        public void TheTopGoingAway_TurnsTheScreenUp()
        {
            var gravity = TiltMath.GravityOf(HoldPose.Upright, new Vector2(0f, 30f));

            Assert.Less(gravity.z, -0.4f, gravity.ToString());

            Assert.Greater(gravity.y, -0.9f, gravity.ToString());
        }

        [Test]
        public void TheRightSideGoingAway_InTheHand_LowersTheRightSide()
        {
            var gravity = TiltMath.GravityOf(HoldPose.InHand, new Vector2(30f, 0f));

            Assert.Greater(gravity.x, 0.2f, gravity.ToString());
        }

        [Test]
        public void TheAttitude_IsTheIdentity_LyingFlat()
        {
            var attitude = TiltMath.AttitudeOf(HoldPose.Flat, Vector2.zero);

            Assert.Less(Quaternion.Angle(Quaternion.identity, attitude), 0.01f, attitude.eulerAngles.ToString());
        }

        [Test]
        public void TheAttitude_TurnsInThePhonesOwnAxes()
        {
            var rest = TiltMath.AttitudeOf(HoldPose.InHand, Vector2.zero);

            var tipped = TiltMath.AttitudeOf(HoldPose.InHand, new Vector2(20f, 0f));

            var turn = Quaternion.Inverse(rest) * tipped;

            turn.ToAngleAxis(out var angle, out var axis);

            Assert.AreEqual(20f, angle, 0.01f);

            AssertNear(Vector3.up, axis);
        }

        [Test]
        public void TheTurnRate_IsTheTurnOverTheTime()
        {
            var from = TiltMath.OrientationOf(HoldPose.Upright, Vector2.zero);

            var to = TiltMath.OrientationOf(HoldPose.Upright, new Vector2(45f, 0f));

            AssertNear(new Vector3(0f, Mathf.PI / 2f, 0f), TiltMath.AngularVelocityOf(from, to, 0.5f));

            Assert.AreEqual(Vector3.zero, TiltMath.AngularVelocityOf(from, from, 0.5f));
        }

        [TestCase(ScreenOrientation.Portrait)]
        [TestCase(ScreenOrientation.PortraitUpsideDown)]
        [TestCase(ScreenOrientation.LandscapeLeft)]
        [TestCase(ScreenOrientation.LandscapeRight)]
        public void TheInputSystemsCompensation_GivesTheScreensAxesBack(ScreenOrientation orientation)
        {
            var attitude = TiltMath.AttitudeOf(HoldPose.InHand, new Vector2(12f, -7f));

            var device = TiltMath.ToDeviceAxes(attitude, orientation);

            Assert.Less(Quaternion.Angle(attitude, device * TiltMath.RotationCompensation(orientation)), 0.01f);

            var gravity = TiltMath.GravityOf(HoldPose.InHand, new Vector2(12f, -7f));

            AssertNear(gravity, TiltMath.DirectionCompensation(orientation) * TiltMath.ToDeviceAxes(gravity, orientation));
        }

        [Test]
        public void InLandscape_TheDevicesAxes_AreTurnedAQuarter()
        {
            // Held sideways, the screen's right is the device's own up or down.
            var right = TiltMath.ToDeviceAxes(Vector3.right, ScreenOrientation.LandscapeLeft);

            Assert.AreEqual(0f, right.x, 1e-4f);

            Assert.AreEqual(1f, Mathf.Abs(right.y), 1e-4f);
        }

        // How far the screen leans, in degrees, round a circle of the pad.
        private static List<float> Leans_Internal(float radius, bool round)
        {
            var leans = new List<float>();

            for (var degrees = 0f; degrees < 360f; degrees += 5f)
            {
                var point = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;

                var normal = TiltMath.OrientationOf(HoldPose.Upright, TiltMath.PadTilt(point, round)) * Vector3.forward;

                leans.Add(Vector3.Angle(Vector3.forward, normal));
            }

            return leans;
        }

        internal static void AssertNear(Vector3 expected, Vector3 actual)
        {
            Assert.Less(Vector3.Distance(expected, actual), 1e-3f, $"expected {expected}, got {actual}");
        }
    }

    public sealed class TiltSimulatorTests : InputTestFixture
    {
        private bool _enabled;

        private Vector2 _tilt;

        private HoldPose _pose;

        private SimulatedSensors _sensors;

        private bool _compensate;

        public override void Setup()
        {
            base.Setup();

            _enabled = TiltSimulator.Enabled;

            _tilt = TiltSimulator.Tilt;

            _pose = TiltSimulator.Pose;

            _sensors = TiltSimulator.Sensors;

            _compensate = InputSystem.settings.compensateForScreenOrientation;

            TiltSimulator.Pose = HoldPose.InHand;

            TiltSimulator.Sensors = SimulatedSensors.All;

            TiltSimulator.Tilt = Vector2.zero;
        }

        public override void TearDown()
        {
            TiltSimulator.Enabled = _enabled;

            TiltSimulator.Tilt = _tilt;

            TiltSimulator.Pose = _pose;

            TiltSimulator.Sensors = _sensors;

            InputSystem.settings.compensateForScreenOrientation = _compensate;

            base.TearDown();
        }

        [Test]
        public void Enabled_AddsTheSensors_AndAGameReadsThePhone()
        {
            Assert.IsNull(AttitudeSensor.current, "no sensors before");

            TiltSimulator.Enabled = true;

            TiltSimulator.Tilt = new Vector2(15f, 10f);

            Send_Internal();

            Assert.IsNotNull(AttitudeSensor.current);

            Assert.IsNotNull(GravitySensor.current);

            Assert.IsNotNull(UnityEngine.InputSystem.Gyroscope.current);

            Assert.IsNotNull(Accelerometer.current);

            var orientation = Screen.orientation;

            var attitude = AttitudeSensor.current.attitude.ReadValue();

            Assert.Less(Quaternion.Angle(TiltMath.ToDeviceAxes(TiltSimulator.Attitude, orientation), attitude), 0.05f);

            TiltMathTests.AssertNear(TiltMath.ToDeviceAxes(TiltSimulator.Gravity, orientation), GravitySensor.current.gravity.ReadValue());

            TiltMathTests.AssertNear(TiltMath.ToDeviceAxes(TiltSimulator.Gravity, orientation), Accelerometer.current.acceleration.ReadValue());
        }

        [Test]
        public void WithCompensation_TheGameReadsTheScreensAxes()
        {
            InputSystem.settings.compensateForScreenOrientation = true;

            TiltSimulator.Enabled = true;

            TiltSimulator.Tilt = new Vector2(-20f, 5f);

            Send_Internal();

            Assert.Less(Quaternion.Angle(TiltSimulator.Attitude, AttitudeSensor.current.attitude.ReadValue()), 0.05f);

            TiltMathTests.AssertNear(TiltSimulator.Gravity, GravitySensor.current.gravity.ReadValue());
        }

        [Test]
        public void Disabled_RemovesTheSensors()
        {
            TiltSimulator.Enabled = true;

            Send_Internal();

            TiltSimulator.Enabled = false;

            Send_Internal();

            Assert.IsNull(AttitudeSensor.current);

            Assert.IsNull(GravitySensor.current);

            Assert.IsEmpty(InputSystem.devices.ToArray(), "nothing of the simulator stays");
        }

        [Test]
        public void LeavingASensorOut_TestsTheGamesFallback()
        {
            TiltSimulator.Enabled = true;

            TiltSimulator.Sensors = SimulatedSensors.Gravity;

            Send_Internal();

            Assert.IsNull(AttitudeSensor.current, "like a phone without one");

            Assert.IsNotNull(GravitySensor.current);

            Assert.IsNull(UnityEngine.InputSystem.Gyroscope.current);
        }

        [Test]
        public void ASensorTheGameTurnsOff_StopsReading_AndKeepsItsLastValue()
        {
            TiltSimulator.Enabled = true;

            TiltSimulator.Tilt = new Vector2(10f, 0f);

            Send_Internal();

            var before = GravitySensor.current.gravity.ReadValue();

            InputSystem.DisableDevice(GravitySensor.current);

            TiltSimulator.Tilt = new Vector2(-30f, 0f);

            Send_Internal();

            TiltMathTests.AssertNear(before, GravitySensor.current.gravity.ReadValue());
        }

        [Test]
        public void TheSamplingFrequency_IsAnswered_LikeARealSensor()
        {
            TiltSimulator.Enabled = true;

            Send_Internal();

            var gyroscope = UnityEngine.InputSystem.Gyroscope.current;

            Assert.Greater(gyroscope.samplingFrequency, 0f);

            gyroscope.samplingFrequency = 100f;

            Assert.AreEqual(100f, gyroscope.samplingFrequency);
        }

        [Test]
        public void TurningThePhone_ShowsOnTheGyroscope()
        {
            TiltSimulator.Enabled = true;

            Send_Internal();

            TiltSimulator.Tilt = new Vector2(40f, 0f);

            Send_Internal();

            Assert.Greater(UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue().magnitude, 0.1f);
        }

        [Test]
        public void TippingTheRightSideAway_InTheHand_PullsGravityRight()
        {
            TiltSimulator.Enabled = true;

            TiltSimulator.Tilt = new Vector2(30f, 0f);

            Send_Internal();

            var gravity = TiltMath.DirectionCompensation(Screen.orientation) * GravitySensor.current.gravity.ReadValue();

            Assert.Greater(gravity.x, 0f, gravity.ToString());
        }

        // One editor update of the simulator, then one of the Input System to take the readings in.
        private static void Send_Internal()
        {
            TiltSimulator.Refresh();

            InputSystem.Update();
        }
    }
}
