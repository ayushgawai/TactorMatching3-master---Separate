using System;
using System.Linq;
using System.Media;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace TactorMatching3.Haptics
{
    /// <summary>
    /// Visual-only mock: lights an 18-cell panel to mimic seat (A..C) and back (D..F) tactors.
    /// Index map (0-based) is defined by the UI build order in MainWindow (A1..A3,B1..B3,C1..C3,D1..D3,E1..E3,F1..F3).
    /// </summary>
    public sealed class MockHapticsBackend : IHapticsBackend
    {
        public event Action<int, bool> TactorVisualChanged;
        public int TactorCount => 12; // Seatback: A1-A2, B1-B2, C1-C2 (6) + Wrist: D1-D2, E1-E2, F1-F2 (6) = 12

        private SoundPlayer _player;
        private bool _hasCustomSound;

        public Task InitializeAsync()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var wavPath = Path.Combine(baseDir, "frame.wav");
                if (File.Exists(wavPath))
                {
                    // Preload the wav into memory for fast playback
                    var bytes = File.ReadAllBytes(wavPath);
                    var ms = new MemoryStream(bytes);
                    _player = new SoundPlayer(ms);
                    _player.Load();
                    _hasCustomSound = true;
                }
            }
            catch { _hasCustomSound = false; }
            return Task.CompletedTask;
        }

        public async Task PlayPatternAsync(TactilePattern pattern, CancellationToken ct = default)
        {
            for (int r = 0; r < pattern.Repeat; r++)
            {
                foreach (var frame in pattern.Frames)
                {
                    if (ct.IsCancellationRequested) break;

                    // short auditory cue per frame
                    try
                    {
                        if (_hasCustomSound && _player != null)
                        {
                            // SoundPlayer.Play is async; the wav should be very short to avoid overlap
                            _player.Play();
                        }
                        else
                        {
                            // Fallback tiny beep if no wav provided
                            Console.Beep(1800, 35);
                        }
                    }
                    catch { }

                    // turn on this frame
                    foreach (var id in frame.Distinct()) TactorVisualChanged?.Invoke(id, true);
                    await Task.Delay(pattern.BurstMs, ct);

                    // turn off this frame
                    foreach (var id in frame.Distinct()) TactorVisualChanged?.Invoke(id, false);
                    await Task.Delay(pattern.ISIMs, ct);
                }
            }
        }

        public void StopAll()
        {
            for (int i = 0; i < TactorCount; i++) TactorVisualChanged?.Invoke(i, false);
        }

        public void Dispose()
        {
            // Dispose sound player if it exists
            if (_player != null)
            {
                _player.Dispose();
                _player = null;
            }
        }
    }
}