using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json; 
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TactorMatching3.Haptics;
using TactorMatching3.Services;

namespace TactorMatching3
{
    public partial class MainWindow : Window
    {
        private IHapticsBackend _backend;
        private AppConfig _cfg;
        private Border[] _cells = Array.Empty<Border>();
        private readonly Brush _off = new SolidColorBrush(Color.FromRgb(45, 55, 72));
        private readonly Brush _onFar = new SolidColorBrush(Color.FromRgb(64, 196, 99));
        private readonly Brush _onMid = new SolidColorBrush(Color.FromRgb(54, 176, 89));
        private readonly Brush _onNear = new SolidColorBrush(Color.FromRgb(44, 156, 79));
        private Brush _currentOnBrush;

        // Scenario/RT state
        private string _currentDirection = "seatback-left";
        private string _currentLevel = "far"; // far | mid | near
        private string _currentMode = "simultaneous"; // simultaneous (default) | sequential
        private string _expectedResponseKey = "Add"; // Numpad '+' by default
        private readonly Stopwatch _sw = new Stopwatch(); // ← 不用 target-typed new()
        private bool _awaitingResponse = false;
        private CancellationTokenSource _cts; // 允許為 null（C# 7.3 沒有可空註記）

        // Multi-press detection (350ms window)
        private string _pendingDirection;
        private int _pendingPressCount;
        private CancellationTokenSource _pendingCts;

        // Name → index mapping: Seatback (A1-A2, B1-B2, C1-C2) + Wrist (D1-D2, E1-E2, F1-F2)
        private string[] _namesOrder = new[]
        {
            "A1","A2","B1","B2","C1","C2",  // Seatback (6)
            "D1","D2","E1","E2","F1","F2"   // Wrist (6)
        };

        // CSV logger
        private CsvLogger _logger = new CsvLogger(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hmi_log.csv"));

        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            KeyDown += OnKeyDown;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 1) Load config
            _cfg = LoadConfig();

            // 2) Backend selection (from config: "mock" or "taction")
            _backend = BackendFactory.Create(_cfg.Backend);
            await _backend.InitializeAsync();
            _backend.TactorVisualChanged += HandleTactorVisual;

            // 3) Build 12 cells: Seatback (A1-A2, B1-B2, C1-C2) and Wrist (D1-D2, E1-E2, F1-F2)
            _cells = new Border[_backend.TactorCount];
            for (int i = 0; i < _namesOrder.Length; i++)
            {
                var cell = CreateCellWithLabel(_namesOrder[i], i);
                _cells[i] = cell;
                if (i < 6) SeatPanel.Children.Add(cell); else BackPanel.Children.Add(cell);
            }

            // 4) Init UI
            _currentOnBrush = _onFar;
            TxtLevel.Text = _currentLevel;
            TxtScenario.Text = "-";
            Focus(); // ready for key events
        }

        private static AppConfig LoadConfig()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "haptics.config.json");
            if (!File.Exists(path))
                throw new InvalidOperationException("haptics.config.json not found in output folder.");

            var json = File.ReadAllText(path);
            var cfg = JsonConvert.DeserializeObject<AppConfig>(json); // Json.NET 預設對屬性名大小寫不敏感
            if (cfg == null) throw new InvalidOperationException("Invalid haptics.config.json");
            return cfg;
        }

        private Border CreateCellWithLabel(string label, int id)
        {
            var b = new Border
            {
                Background = _off,
                BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(6),
                CornerRadius = new CornerRadius(4),
                ToolTip = $"{label} (#{id})"
            };
            var tb = new TextBlock
            {
                Text = label,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.95,
                FontSize = 16,
                Foreground = new SolidColorBrush(Colors.White)
            };
            b.Child = tb;
            b.MinHeight = 56;
            return b;
        }

        private void HandleTactorVisual(int id, bool on)
        {
            Dispatcher.Invoke(() => _cells[id].Background = on ? _currentOnBrush : _off);
        }

        // ← C# 7.3 沒有可空參考型別，把 object? 換成 object
        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            // Pause/reset with Space
            if (e.Key == Key.Space)
            {
                _cts?.Cancel();
                _backend.StopAll();
                _awaitingResponse = false;
                TxtScenario.Text = "-";
                return;
            }

            bool shiftHeld = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            // Key mappings per image:
            // Q: Seatback Left (Static/Simultaneous)
            // W: Seatback Right (Static/Simultaneous)
            // O: Seatback Left (Dynamic/Sequential)
            // P: Seatback Right (Dynamic/Sequential)
            // A: Wrist Left (Static/Simultaneous)
            // S: Wrist Right (Static/Simultaneous)
            // K: Wrist Left (Dynamic/Sequential)
            // L: Wrist Right (Dynamic/Sequential)
            
            if (e.Key == Key.Q) { if (shiftHeld) { _ = SpawnContinuousAsync("seatback-left", _currentLevel, "simultaneous"); } else { RegisterPress("seatback-left", "simultaneous"); } return; }
            if (e.Key == Key.W) { if (shiftHeld) { _ = SpawnContinuousAsync("seatback-right", _currentLevel, "simultaneous"); } else { RegisterPress("seatback-right", "simultaneous"); } return; }
            if (e.Key == Key.O) { if (shiftHeld) { _ = SpawnContinuousAsync("seatback-left", _currentLevel, "sequential"); } else { RegisterPress("seatback-left", "sequential"); } return; }
            if (e.Key == Key.P) { if (shiftHeld) { _ = SpawnContinuousAsync("seatback-right", _currentLevel, "sequential"); } else { RegisterPress("seatback-right", "sequential"); } return; }
            if (e.Key == Key.A) { if (shiftHeld) { _ = SpawnContinuousAsync("wrist-left", _currentLevel, "simultaneous"); } else { RegisterPress("wrist-left", "simultaneous"); } return; }
            if (e.Key == Key.S) { if (shiftHeld) { _ = SpawnContinuousAsync("wrist-right", _currentLevel, "simultaneous"); } else { RegisterPress("wrist-right", "simultaneous"); } return; }
            if (e.Key == Key.K) { if (shiftHeld) { _ = SpawnContinuousAsync("wrist-left", _currentLevel, "sequential"); } else { RegisterPress("wrist-left", "sequential"); } return; }
            if (e.Key == Key.L) { if (shiftHeld) { _ = SpawnContinuousAsync("wrist-right", _currentLevel, "sequential"); } else { RegisterPress("wrist-right", "sequential"); } return; }

            // Respond (measure RT)
            if (_awaitingResponse)
            {
                string pressed = e.Key.ToString();
                bool correct = false;
                // Reaction time is captured with Numpad '+' (Key.Add)
                _expectedResponseKey = "Add";
                correct = (e.Key == Key.Add);

                long rt = _sw.ElapsedMilliseconds;
                _awaitingResponse = false;
                TxtRt.Text = rt.ToString();

                _logger.Append(_cfg.ParticipantId, _currentDirection, _currentLevel, _expectedResponseKey, pressed, rt, correct);
            }

            // Emergency stop
            if (e.Key == Key.Escape)
            {
                _cts?.Cancel();
                _backend.StopAll();
                _awaitingResponse = false;
                TxtScenario.Text = "-";
            }
        }

        private async Task SpawnAsync(string direction, string level, string mode = "simultaneous")
        {
            // Cancel any running pattern
            _cts?.Cancel();
            _backend.StopAll();

            _currentDirection = direction;
            _currentLevel = level;
            _currentMode = mode;
            TxtScenario.Text = $"{direction} ({level}, {mode})";
            TxtLevel.Text = level;

            var (burst, isi, brush) = GetUrgency(level);
            _currentOnBrush = brush;

            var frames = BuildFrames(direction, mode);
            var pat = new TactilePattern
            {
                Name = $"{direction}-{level}-{mode}",
                Frames = frames,
                BurstMs = burst,
                ISIMs = isi,
                Repeat = 1
            };

            // Start RT timer the moment pattern starts
            _sw.Reset();
            _awaitingResponse = true;
            _cts = new CancellationTokenSource();

            try
            {
                _sw.Start();
                await _backend.PlayPatternAsync(pat, _cts.Token);
                // If user still hasn't responded after the pattern ends, keep waiting (design choice).
            }
            catch (TaskCanceledException) { /* stopped */ }
        }

        private async Task SpawnContinuousAsync(string direction, string level, string mode = "simultaneous")
        {
            _cts?.Cancel();
            _backend.StopAll();

            _currentDirection = direction;
            _currentLevel = level;
            _currentMode = mode;
            TxtScenario.Text = $"{direction} ({level}, {mode})";
            TxtLevel.Text = level;

            var (burst, isi, brush) = GetUrgency(level);
            _currentOnBrush = brush;

            var frames = BuildFrames(direction, mode);
            var pat = new TactilePattern
            {
                Name = $"{direction}-{level}-{mode}-continuous",
                Frames = frames,
                BurstMs = burst,
                ISIMs = isi,
                Repeat = 1
            };

            _sw.Reset();
            _awaitingResponse = true;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            try
            {
                _sw.Start();
                while (!token.IsCancellationRequested)
                {
                    await _backend.PlayPatternAsync(pat, token);
                }
            }
            catch (TaskCanceledException) { }
        }

        private void RegisterPress(string direction, string mode = "simultaneous")
        {
            if (_pendingDirection != direction || _currentMode != mode)
            {
                _pendingCts?.Cancel();
                _pendingDirection = direction;
                _pendingPressCount = 0;
                _currentMode = mode;
            }

            _pendingPressCount = Math.Min(3, _pendingPressCount + 1);
            _pendingCts?.Cancel();
            _pendingCts = new CancellationTokenSource();
            var token = _pendingCts.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(350, token);
                    var level = _pendingPressCount == 1 ? "far" : (_pendingPressCount == 2 ? "mid" : "near");
                    await Dispatcher.InvokeAsync(async () => await SpawnAsync(direction, level, mode));
                }
                catch (TaskCanceledException) { }
            });
        }

        private (int burstMs, int isiMs, Brush onBrush) GetUrgency(string level)
        {
            switch (level)
            {
                case "near": return (110, 120, _onNear);
                case "mid": return (160, 190, _onMid);
                default: return (230, 280, _onFar);
            }
        }

        private int[][] BuildFrames(string direction, string mode = "simultaneous")
        {
            int Id(string name) => Array.IndexOf(_namesOrder, name);
            
            switch (direction)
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
                    return new int[0][];
            }
        }
    }

    #region Config POCO
    public sealed class AppConfig
    {
        public string Backend { get; set; } = "mock";
        public string ParticipantId { get; set; } = "P001";
        public KeyConfig Keys { get; set; } = new KeyConfig();   // ← 不用 target-typed new()
        public PatternSet Patterns { get; set; } = new PatternSet();  // ← 不用 target-typed new()
        public UrgencyMap UrgencyScale { get; set; } = new UrgencyMap();  // ← 不用 target-typed new()
    }

    public sealed class KeyConfig
    {
        public SpawnKeys Spawn { get; set; } = new SpawnKeys();     // ← 不用 target-typed new()
        public DistanceKeys Distance { get; set; } = new DistanceKeys();  // ← 不用 target-typed new()
        public RespondKeys Respond { get; set; } = new RespondKeys();   // ← 不用 target-typed new()
    }

    public sealed class SpawnKeys { public string Left { get; set; } = "L"; public string Right { get; set; } = "R"; public string Front { get; set; } = "F"; public string Rear { get; set; } = "B"; }
    public sealed class DistanceKeys { public string Far { get; set; } = "D1"; public string Mid { get; set; } = "D2"; public string Near { get; set; } = "D3"; }
    public sealed class RespondKeys { public string Left { get; set; } = "Left"; public string Right { get; set; } = "Right"; public string Front { get; set; } = "Up"; public string Rear { get; set; } = "Down"; }

    public sealed class PatternSet
    {
        public PatternTemplate Left { get; set; } = new PatternTemplate();
        public PatternTemplate Right { get; set; } = new PatternTemplate();
        public PatternTemplate Front { get; set; } = new PatternTemplate();
        public PatternTemplate Rear { get; set; } = new PatternTemplate();

        public PatternTemplate Get(string dir)
        {
            switch (dir)
            {
                case "left": return Left;
                case "right": return Right;
                case "front": return Front;
                case "rear": return Rear;
                default: throw new ArgumentOutOfRangeException(nameof(dir));
            }
        }
    }

    public sealed class PatternTemplate
    {
        public int[][] Frames { get; set; } = Array.Empty<int[]>();
        public int BurstMs { get; set; } = 215;
        public int IsiMs { get; set; } = 270;
        public int Repeat { get; set; } = 2;
    }

    public sealed class UrgencyMap
    {
        public UrgencyScaler Far { get; set; } = new UrgencyScaler { BurstFactor = 1.0, IsiFactor = 1.0, RepeatAdd = 0 };
        public UrgencyScaler Mid { get; set; } = new UrgencyScaler { BurstFactor = 0.7, IsiFactor = 0.7, RepeatAdd = 1 };
        public UrgencyScaler Near { get; set; } = new UrgencyScaler { BurstFactor = 0.5, IsiFactor = 0.5, RepeatAdd = 2 };

        public UrgencyScaler Get(string k)
        {
            switch (k)
            {
                case "far": return Far;
                case "mid": return Mid;
                case "near": return Near;
                default: return Far;
            }
        }
    }

    public sealed class UrgencyScaler
    {
        public double BurstFactor { get; set; }
        public double IsiFactor { get; set; }
        public int RepeatAdd { get; set; }
    }
    #endregion
}
