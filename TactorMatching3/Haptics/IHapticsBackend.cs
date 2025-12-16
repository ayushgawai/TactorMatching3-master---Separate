using System;
using System.Threading;
using System.Threading.Tasks;

namespace TactorMatching3.Haptics
{
    /// <summary>
    /// Abstraction for any haptics provider (mock now, real DLL later).
    /// </summary>
    public interface IHapticsBackend : IDisposable
    {
        /// <summary>Initialize hardware/state. For mock, it does nothing.</summary>
        Task InitializeAsync();

        /// <summary>
        /// Play a tactile pattern. The backend will raise TactorVisualChanged for UI.
        /// </summary>
        Task PlayPatternAsync(TactilePattern pattern, CancellationToken ct = default);

        /// <summary>Stop everything immediately.</summary>
        void StopAll();

        /// <summary>Fired when a tactor cell should light up (true) or turn off (false).</summary>
        event Action<int, bool> TactorVisualChanged;

        /// <summary>Total number of tactors in the mock panel (seat back 9 + pan 6 + belt 5 = 20).</summary>
        int TactorCount { get; }
    }

    /// <summary>Single pattern descriptor the backend can play.</summary>
    public sealed class TactilePattern
    {
        /// <summary>Human-readable name (e.g., "Front-Near").</summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// A "frame list": each frame is the set of tactor indices to turn on together.
        /// Example: new[]{0,1,2} then wait BurstMs, then off, then ISIMs, then next frame, repeat...
        /// </summary>
        public int[][] Frames { get; set; } = Array.Empty<int[]>();

        /// <summary>How long each "on" burst lasts (milliseconds).</summary>
        public int BurstMs { get; set; } = 120;

        /// <summary>Inter-stimulus-interval (off) between frames (milliseconds).</summary>
        public int ISIMs { get; set; } = 120;

        /// <summary>How many times to repeat the whole sequence.</summary>
        public int Repeat { get; set; } = 2;

        /// <summary>Frequency in Hz (0 = use hardware default). For 250Hz, set to 250.</summary>
        public int FrequencyHz { get; set; } = 0;
    }
}
