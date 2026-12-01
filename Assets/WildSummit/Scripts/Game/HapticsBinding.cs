using WildSummit.Core;
using WildSummit.Player;

namespace WildSummit.Game
{
    /// <summary>
    /// Connects player and game events to <see cref="Haptics"/> (D-68). Hazard moments (trap warnings, rock hits, collapse,
    /// fail) are fired by the level runtime where they happen; results stars by the results screen.
    /// </summary>
    public static class HapticsBinding
    {
        private const float HardLandingSpeed = 7.5f;   // a big drop that does not hurt still lands with a thump
        private const float SoftLandingSpeed = 5f;     // ordinary jump landings (smaller drops stay silent)

        private static PlayerMotor _motor;
        private static GameEvents _events;

        public static void Bind(PlayerMotor motor)
        {
            Unbind();
            _motor = motor;
            if (_motor == null) return;
            _motor.Grabbed += OnGrab;
            _motor.Landed += OnLanded;
            _motor.MantleFinished += OnMantle;
        }

        public static void Unbind()
        {
            if (_motor == null) return;
            _motor.Grabbed -= OnGrab;
            _motor.Landed -= OnLanded;
            _motor.MantleFinished -= OnMantle;
            _motor = null;
        }

        /// <summary>Once per session (the event hub lives on the persistent game root).</summary>
        public static void BindEvents(GameEvents events)
        {
            if (_events == events) return;
            if (_events != null)
            {
                _events.CheckpointReached -= OnCheckpoint; _events.ItemCollected -= OnItem;
                _events.TokenFound -= OnToken; _events.ObjectiveCompleted -= OnObjective; _events.LevelCompleted -= OnComplete;
            }
            _events = events;
            if (_events == null) return;
            _events.CheckpointReached += OnCheckpoint; _events.ItemCollected += OnItem;
            _events.TokenFound += OnToken; _events.ObjectiveCompleted += OnObjective; _events.LevelCompleted += OnComplete;
        }

        private static void OnGrab() => Haptics.Play(HapticKind.Grab);
        private static void OnMantle() => Haptics.Play(HapticKind.Tick);

        private static void OnLanded(float speed, float damage)
        {
            if (damage > 0f || speed >= HardLandingSpeed) Haptics.Play(HapticKind.HardLanding);
            else if (speed >= SoftLandingSpeed) Haptics.Play(HapticKind.Land);
        }

        private static void OnCheckpoint(string id) => Haptics.Play(HapticKind.Checkpoint);
        private static void OnItem(string id, int count) => Haptics.Play(HapticKind.Tick);
        private static void OnToken(string id) => Haptics.Play(HapticKind.Star);
        private static void OnObjective(string id) => Haptics.Play(HapticKind.Checkpoint);
        private static void OnComplete() => Haptics.Play(HapticKind.Success);
    }
}
