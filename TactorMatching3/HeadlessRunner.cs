using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TactorMatching3.Haptics;

namespace TactorMatching3
{
    /// <summary>
    /// Headless runner for command-line execution of tactor patterns.
    /// Runs patterns without showing the UI window.
    /// </summary>
    public class HeadlessRunner
    {
        private IHapticsBackend _backend;
        private AppConfig _cfg;
        
        /// <summary>
        /// Execute a tactor pattern based on command-line arguments.
        /// </summary>
        /// <param name="direction">Direction: left, right, front, rear</param>
        /// <param name="level">Urgency level: far, mid, near</param>
        /// <param name="durationMs">Optional: duration to play pattern in milliseconds (default: play once)</param>
        /// <returns>Exit code: 0 = success, 1 = error</returns>
        public async Task<int> RunAsync(string direction, string level, int durationMs = 0)
        {
            try
            {
                Console.WriteLine($"[TactorMatching3] Initializing...");
                Console.WriteLine($"  Direction: {direction}");
                Console.WriteLine($"  Level: {level}");
                if (durationMs > 0)
                    Console.WriteLine($"  Duration: {durationMs}ms");
                
                // Validate parameters
                if (!IsValidDirection(direction))
                {
                    Console.WriteLine($"ERROR: Invalid direction '{direction}'. Must be: left, right, front, or rear");
                    return 1;
                }
                
                if (!IsValidLevel(level))
                {
                    Console.WriteLine($"ERROR: Invalid level '{level}'. Must be: far, mid, or near");
                    return 1;
                }
                
                // Load config
                _cfg = LoadConfig();
                Console.WriteLine($"  Backend: {_cfg.Backend}");
                Console.WriteLine($"  Participant: {_cfg.ParticipantId}");
                
                // Initialize backend
                _backend = BackendFactory.Create(_cfg.Backend);
                await _backend.InitializeAsync();
                Console.WriteLine($"[TactorMatching3] Backend initialized successfully");
                
                // Build pattern
                var pattern = BuildPattern(direction, level);
                Console.WriteLine($"[TactorMatching3] Playing pattern: {pattern.Name}");
                Console.WriteLine($"  Frames: {pattern.Frames.Length}");
                Console.WriteLine($"  Burst: {pattern.BurstMs}ms");
                Console.WriteLine($"  ISI: {pattern.ISIMs}ms");
                Console.WriteLine($"  Repeat: {pattern.Repeat}");
                
                // Play pattern
                if (durationMs > 0)
                {
                    // Play for specified duration
                    var cts = new CancellationTokenSource();
                    cts.CancelAfter(durationMs);
                    
                    try
                    {
                        while (!cts.Token.IsCancellationRequested)
                        {
                            await _backend.PlayPatternAsync(pattern, cts.Token);
                        }
                    }
                    catch (TaskCanceledException)
                    {
                        // Duration elapsed, normal exit
                    }
                }
                else
                {
                    // Play once
                    await _backend.PlayPatternAsync(pattern, CancellationToken.None);
                }
                
                Console.WriteLine($"[TactorMatching3] Pattern completed successfully");
                
                // Cleanup - stop all tactors and dispose backend
                _backend.StopAll();
                _backend.Dispose();
                
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                
                // Cleanup even on error
                if (_backend != null)
                {
                    _backend.StopAll();
                    _backend.Dispose();
                }
                
                return 1;
            }
        }
        
        private static AppConfig LoadConfig()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "haptics.config.json");
            if (!File.Exists(path))
            {
                throw new InvalidOperationException(
                    $"Configuration file not found: {path}\n" +
                    "Please ensure haptics.config.json is in the same folder as the executable."
                );
            }
            
            var json = File.ReadAllText(path);
            var cfg = JsonConvert.DeserializeObject<AppConfig>(json);
            if (cfg == null)
                throw new InvalidOperationException("Invalid haptics.config.json");
            
            return cfg;
        }
        
        private TactilePattern BuildPattern(string direction, string level)
        {
            var frames = BuildFrames(direction);
            var (burstMs, isiMs) = GetUrgency(level);
            
            return new TactilePattern
            {
                Name = $"{direction}-{level}",
                Frames = frames,
                BurstMs = burstMs,
                ISIMs = isiMs,
                Repeat = 1
            };
        }
        
        private int[][] BuildFrames(string direction)
        {
            // Name → index mapping (same as MainWindow)
            string[] namesOrder = new[]
            {
                "A1","A2","A3","B1","B2","B3","C1","C2","C3",
                "D1","D2","D3","E1","E2","E3"
            };
            
            int Id(string name) => Array.IndexOf(namesOrder, name);
            
            switch (direction.ToLower())
            {
                case "front":
                    // W / Up: A row -> B row -> C row (rows together; frames sequential)
                    return new[]
                    {
                        new[]{ Id("A1"), Id("A2"), Id("A3") },
                        new[]{ Id("B1"), Id("B2"), Id("B3") },
                        new[]{ Id("C1"), Id("C2"), Id("C3") }
                    };
                    
                case "rear":
                    // S / Down: E row -> D row (rows together; frames sequential)
                    return new[]
                    {
                        new[]{ Id("E1"), Id("E2"), Id("E3") },
                        new[]{ Id("D1"), Id("D2"), Id("D3") }
                    };
                    
                case "left":
                    // A / Left: column 1 A1->B1->C1->D1->E1 (single tactor one-after-another)
                    return new[] { "A1","B1","C1","D1","E1" }.Select(n => new[] { Id(n) }).ToArray();
                    
                case "right":
                    // D / Right: column 3 A3->B3->C3->D3->E3 (single tactor one-after-another)
                    return new[] { "A3","B3","C3","D3","E3" }.Select(n => new[] { Id(n) }).ToArray();
                    
                default:
                    throw new ArgumentException($"Invalid direction: {direction}");
            }
        }
        
        private (int burstMs, int isiMs) GetUrgency(string level)
        {
            switch (level.ToLower())
            {
                case "near": return (110, 120);
                case "mid":  return (160, 190);
                case "far":  return (230, 280);
                default:
                    throw new ArgumentException($"Invalid level: {level}");
            }
        }
        
        private bool IsValidDirection(string direction)
        {
            var valid = new[] { "left", "right", "front", "rear" };
            return valid.Contains(direction.ToLower());
        }
        
        private bool IsValidLevel(string level)
        {
            var valid = new[] { "far", "mid", "near" };
            return valid.Contains(level.ToLower());
        }
    }
}

