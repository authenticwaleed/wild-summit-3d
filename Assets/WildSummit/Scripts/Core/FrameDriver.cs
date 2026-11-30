using UnityEngine;
using WildSummit.Core.Input;

namespace WildSummit.Core
{
    /// <summary>
    /// Ticks the pausable game clock and samples input once per frame, before any gameplay script (Guide §5.3).
    /// The composition root (or a test harness) assigns the clock and hub.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class FrameDriver : MonoBehaviour
    {
        public GameClock Clock { get; set; }
        public InputHub Input { get; set; }

        private void Update()
        {
            Clock?.Tick(Time.deltaTime);
            Input?.Tick();
        }
    }
}
