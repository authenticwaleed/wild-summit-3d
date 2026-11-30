using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WildSummit.Climbing;
using WildSummit.Core;
using WildSummit.Core.Definitions;
using WildSummit.Core.Input;
using WildSummit.Player;

namespace WildSummit.Tests.PlayMode
{
    /// <summary>Builds a player rig + geometry in code so each test is independent of authored scenes.</summary>
    public abstract class MotorTestBase
    {
        protected readonly List<Object> Spawned = new List<Object>();
        protected PlayerTuning Tuning;
        protected PlayerMotor Motor;
        protected PlayerVitals Vitals;
        protected ScriptedInputSource Input;
        protected GameClock Clock;
        protected InputHub Hub;

        protected static int ClimbLayer => LayerMask.NameToLayer(Ids.Layers.Climbable);

        [SetUp]
        public void BaseSetUp()
        {
            Assert.GreaterOrEqual(ClimbLayer, 0, "Climbable layer must exist (Wild Summit/Setup/Apply Project Baseline)");
            Tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            Spawned.Add(Tuning);
        }

        [TearDown]
        public void BaseTearDown()
        {
            foreach (var o in Spawned) if (o) Object.Destroy(o);
            Spawned.Clear();
        }

        protected GameObject Box(string name, Vector3 center, Vector3 size, bool climbable, float drain = 1f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.position = center; go.transform.localScale = size;
            if (climbable)
            {
                go.layer = ClimbLayer;
                var s = ScriptableObject.CreateInstance<SurfaceDefinition>(); s.staminaDrainMultiplier = drain; Spawned.Add(s);
                go.AddComponent<ClimbSurface>().SetSurface(s);
            }
            Spawned.Add(go);
            return go;
        }

        protected void Ground(bool climbable = false) => Box("Ground", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 60), climbable);

        protected void SpawnPlayer(Vector3 feet, float yaw = 0f)
        {
            Physics.SyncTransforms();
            var go = new GameObject("TestPlayer");
            go.transform.SetPositionAndRotation(feet, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<CharacterController>();
            Motor = go.AddComponent<PlayerMotor>();
            Clock = new GameClock(); Hub = new InputHub(); Input = new ScriptedInputSource(); Hub.Add(Input);
            Vitals = new PlayerVitals(Tuning);
            Motor.Initialize(Tuning, Clock, Hub, Vitals);
            var driver = new GameObject("Driver").AddComponent<FrameDriver>();
            driver.Clock = Clock; driver.Input = Hub;
            Spawned.Add(go); Spawned.Add(driver.gameObject);
        }

        protected static IEnumerator Seconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        protected IEnumerator Settle() { yield return Seconds(0.4f); }
    }

    public class MotorTests : MotorTestBase
    {
        [UnityTest]
        public IEnumerator Ground_WalkSpeedIsAbout3Point5()
        {
            Ground(); SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Assert.AreEqual(MotorState.Grounded, Motor.State);
            float z0 = Motor.transform.position.z;
            Input.Move = Vector2.up;
            yield return Seconds(1f);
            Input.Move = Vector2.zero;
            Assert.AreEqual(3.5f, Motor.transform.position.z - z0, 0.7f);
        }

        [UnityTest]
        public IEnumerator Grab_ValidWallWithinReach_StartsClimbing()
        {
            Ground(); Box("Wall", new Vector3(0, 3, 1.25f), new Vector3(4, 6, 1), climbable: true);
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Grab = true;
            yield return Seconds(0.3f);
            Assert.AreEqual(MotorState.Climbing, Motor.State);
        }

        [UnityTest]
        public IEnumerator Grab_OutOfReach_DoesNothing()
        {
            Ground(); Box("Wall", new Vector3(0, 3, 3.0f), new Vector3(4, 6, 1), climbable: true); // face at z=2.5 (> 1.5 m)
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Grab = true;
            yield return Seconds(0.4f);
            Assert.AreEqual(MotorState.Grounded, Motor.State);
        }

        [UnityTest]
        public IEnumerator Grab_WrongLayer_DoesNothing()
        {
            Ground(); Box("Wall", new Vector3(0, 3, 1.25f), new Vector3(4, 6, 1), climbable: false);
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Grab = true;
            yield return Seconds(0.4f);
            Assert.AreEqual(MotorState.Grounded, Motor.State);
        }

        [UnityTest]
        public IEnumerator Grab_ThroughBlockingWall_IsRejected()
        {
            Ground();
            Box("Glass", new Vector3(0, 2, 0.55f), new Vector3(4, 4, 0.05f), climbable: false);   // blocker in between
            Box("Wall", new Vector3(0, 3, 1.25f), new Vector3(4, 6, 1), climbable: true);
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Grab = true;
            yield return Seconds(0.4f);
            Assert.AreNotEqual(MotorState.Climbing, Motor.State);
        }

        [UnityTest]
        public IEnumerator Grab_FlatClimbableFloor_RejectedBySlopeCheck()
        {
            Ground(climbable: true);
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Look = new Vector2(0, -80f);   // look straight down at the (climbable) floor
            yield return null;
            Input.Grab = true;
            yield return Seconds(0.4f);
            Assert.AreNotEqual(MotorState.Climbing, Motor.State);
        }

        [UnityTest]
        public IEnumerator GripExhaustion_ReleasesSafely()
        {
            Ground(); Box("Wall", new Vector3(0, 3, 1.25f), new Vector3(4, 6, 1), climbable: true);
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Vitals.Restore(100f, 12f, 100f, false);
            Input.Grab = true;
            yield return Seconds(0.3f);
            Assert.AreEqual(MotorState.Climbing, Motor.State);
            yield return Seconds(1.8f);   // 12 stamina / 8 per s = 1.5 s
            Assert.AreNotEqual(MotorState.Climbing, Motor.State, "grip released at zero stamina");
            Assert.Less(Vitals.Stamina, Tuning.minGrabStamina);
        }

        [UnityTest]
        public IEnumerator Mantle_WithClearance_EndsStandingOnTop()
        {
            Ground(); Box("Ledge", new Vector3(0, 1.0f, 1.25f), new Vector3(4, 2, 1), climbable: true); // top at y=2
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Grab = true;
            yield return Seconds(0.3f);
            Input.Move = Vector2.up;
            float end = Time.time + 5f;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y > 1.9f)) yield return null;
            Input.Move = Vector2.zero; Input.Grab = false;
            Assert.AreEqual(MotorState.Grounded, Motor.State);
            Assert.Greater(Motor.transform.position.y, 1.9f, "standing on the ledge top");
        }

        [UnityTest]
        public IEnumerator Mantle_WithoutClearance_IsRefused()
        {
            Ground(); Box("Ledge", new Vector3(0, 1.0f, 1.25f), new Vector3(4, 2, 1), climbable: true);
            Box("Ceiling", new Vector3(0, 3.1f, 1.35f), new Vector3(4, 0.2f, 0.8f), climbable: false); // 1 m gap above the top
            SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Input.Grab = true;
            yield return Seconds(0.3f);
            Input.Move = Vector2.up;
            yield return Seconds(3f);
            Assert.AreEqual(MotorState.Climbing, Motor.State, "no room to stand: stays on the wall");
            Assert.Less(Motor.transform.position.y, 1.9f);
        }

        [UnityTest]
        public IEnumerator FallDamage_HighDropHurts_LowDropDoesNot()
        {
            Ground(); SpawnPlayer(new Vector3(0, 1.0f, 0));
            yield return Seconds(1f);
            Assert.AreEqual(100f, Vitals.Health, 0.01f, "1 m drop is safe");
            Motor.Teleport(new Vector3(0, 10f, 0), 0f);
            yield return Seconds(2f);
            Assert.Less(Vitals.Health, 100f);
            Assert.GreaterOrEqual(Vitals.Health, 100f - Tuning.fallDamageCap - 0.01f, "damage is capped");
        }

        [UnityTest]
        public IEnumerator PausedClock_FreezesMovement()
        {
            Ground(); SpawnPlayer(new Vector3(0, 0.05f, 0));
            yield return Settle();
            Clock.Pause();
            Vector3 p = Motor.transform.position;
            Input.Move = Vector2.up;
            yield return Seconds(0.5f);
            Assert.Less(Vector3.Distance(p, Motor.transform.position), 0.001f);
            Clock.Resume();
        }
    }
}
