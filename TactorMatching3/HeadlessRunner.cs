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
        /// <param name="direction">Direction: seatback-left, seatback-right, wrist-left, wrist-right</param>
        /// <param name="level">Urgency level: far (default), mid, near</param>
        /// <param name="durationMs">Optional: duration to play pattern in milliseconds (default: play once)</param>
        /// <param name="mode">Mode: sequential (default) or simultaneous</param>
        /// <param name="frequencyHz">Frequency in Hz (default: 250)</param>
        /// <param name="customTiming">Use custom 107.5ms ON/OFF timing (default: true, set false for urgency timing)</param>
        /// <returns>Exit code: 0 = success, 1 = error</returns>
        public async Task<int> RunAsync(string direction, string level = "far", int durationMs = 0, string mode = "simultaneous", int frequencyHz = 250, bool customTiming = true)
        {
            try
            {
                Console.WriteLine($"[TactorMatching3] Initializing...");
                Console.WriteLine($"  Direction: {direction}");
                Console.WriteLine($"  Level: {level}");
                Console.WriteLine($"  Mode: {mode}");
                if (frequencyHz > 0)
                    Console.WriteLine($"  Frequency: {frequencyHz}Hz");
                if (customTiming)
                    Console.WriteLine($"  Timing: 107.5ms ON/OFF (custom)");
                else
                    Console.WriteLine($"  Timing: Urgency-based");
                if (durationMs > 0)
                    Console.WriteLine($"  Duration: {durationMs}ms");
                
                // Validate parameters
                if (!IsValidDirection(direction))
                {
                    Console.WriteLine($"ERROR: Invalid direction '{direction}'. Must be: seatback-left, seatback-right, wrist-left, or wrist-right");
                    return 1;
                }
                
                // Level is optional, default to "far" if not provided
                if (string.IsNullOrEmpty(level))
                    level = "far";
                
                if (!IsValidLevel(level))
                {
                    Console.WriteLine($"ERROR: Invalid level '{level}'. Must be: far, mid, or near");
                    return 1;
                }
                
                if (!IsValidMode(mode))
                {
                    Console.WriteLine($"ERROR: Invalid mode '{mode}'. Must be: sequential or simultaneous");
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
                var pattern = BuildPattern(direction, level, mode, frequencyHz, customTiming);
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
        
        private TactilePattern BuildPattern(string direction, string level, string mode, int frequencyHz, bool customTiming)
        {
            var frames = BuildFrames(direction, mode);
            int burstMs, isiMs;
            
            if (customTiming)
            {
                // Custom 107.5ms ON/OFF pattern
                burstMs = 108; // 107.5ms rounded to nearest int
                isiMs = 108;   // 107.5ms rounded to nearest int
            }
            else
            {
                // Use urgency-based timing
                var timing = GetUrgency(level);
                burstMs = timing.burstMs;
                isiMs = timing.isiMs;
            }
            
            return new TactilePattern
            {
                Name = $"{direction}-{level}-{mode}" + (frequencyHz > 0 ? $"-{frequencyHz}Hz" : "") + (customTiming ? "-custom" : ""),
                Frames = frames,
                BurstMs = burstMs,
                ISIMs = isiMs,
                Repeat = 1,
                FrequencyHz = frequencyHz
            };
        }
        
        private int[][] BuildFrames(string direction, string mode = "simultaneous")
        {
            // Name → index mapping: Seatback (A1-A2, B1-B2, C1-C2) + Wrist (D1-D2, E1-E2, F1-F2)
            string[] namesOrder = new[]
            {
                "A1","A2","B1","B2","C1","C2",  // Seatback (6)
                "D1","D2","E1","E2","F1","F2"   // Wrist (6)
            };
            
            int Id(string name) => Array.IndexOf(namesOrder, name);
            
            switch (direction.ToLower())
            {
                case "seatback-left":
                    // A1, B1, C1
                    if (mode == "simultaneous")
                        return new[] { new[] { Id("A1"), Id("B1"), Id("C1") } };
                    else
                        return new[] { "A1", "B1", "C1" }.Select(n => new[] { Id(n) }).ToArray();
                        
                case "seatback-right":
                    // A2, B2, C2
                    if (mode == "simultaneous")
                        return new[] { new[] { Id("A2"), Id("B2"), Id("C2") } };
                    else
                        return new[] { "A2", "B2", "C2" }.Select(n => new[] { Id(n) }).ToArray();
                        
                case "wrist-left":
                    // D1, E1, F1
                    if (mode == "simultaneous")
                        return new[] { new[] { Id("D1"), Id("E1"), Id("F1") } };
                    else
                        return new[] { "D1", "E1", "F1" }.Select(n => new[] { Id(n) }).ToArray();
                        
                case "wrist-right":
                    // D2, E2, F2
                    if (mode == "simultaneous")
                        return new[] { new[] { Id("D2"), Id("E2"), Id("F2") } };
                    else
                        return new[] { "D2", "E2", "F2" }.Select(n => new[] { Id(n) }).ToArray();
                        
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
            var valid = new[] { "seatback-left", "seatback-right", "wrist-left", "wrist-right" };
            return valid.Contains(direction.ToLower());
        }
        
        private bool IsValidLevel(string level)
        {
            var valid = new[] { "far", "mid", "near" };
            return valid.Contains(level.ToLower());
        }
        
        private bool IsValidMode(string mode)
        {
            var valid = new[] { "sequential", "simultaneous" };
            return valid.Contains(mode.ToLower());
        }
    }
}
