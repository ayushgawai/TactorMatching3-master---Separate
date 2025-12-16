using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace TactorMatching3.Haptics
{
    /// <summary>
    /// Real TDK/Taction haptics backend using TactorInterface.dll
    /// 
    /// SETUP:
    /// 1. Copy TactorInterface.dll to your project folder (see TACTOR_SETUP_GUIDE.md)
    /// 2. Update DllPath below to point to your DLL location
    /// 3. Set haptics.config.json "backend" to "taction"
    /// 4. Connect tactors to your laptop
    /// </summary>
    public sealed class TactionHapticsBackend : IHapticsBackend
    {
        #region TDK API DllImport
        // IMPORTANT: Copy TactorInterface.dll to bin\Debug or bin\Release folder
        // The DLL must be in the same folder as the executable
        
        // Option 1: Use relative path (recommended - DLL must be in executable folder)
        private const string DLL_PATH = "TactorInterface.dll";
        
        // Option 2: Use absolute path (uncomment if you want to use absolute path)
        // private const string DLL_PATH = @"C:\Users\minisim\Desktop\Tactors\TDKAPI_1.0.6.0\libraries\Windows\TactorInterface.dll";

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern int Discover(int type);

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern int Connect(string name, int type, IntPtr callback);

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern int InitializeTI();

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern int Pulse(int deviceID, int tacNum, int msDuration, int delay);

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern IntPtr GetDiscoveredDeviceName(int index);

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern int ChangeGain(int deviceID, int tacNum, int gainval, int delay);

        [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        private static extern int CloseAll();
        
        // Try to find alternative API functions - these might exist in the DLL
        // Commented out until we verify they exist
        // [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl)]
        // private static extern int Start(int deviceID);
        // [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl)]
        // private static extern int Enable(int deviceID, int enabled);
        // [DllImport(DLL_PATH, CallingConvention = CallingConvention.Cdecl)]
        // private static extern int SetTactor(int deviceID, int tactorNum, int state);
        #endregion

        public event Action<int, bool> TactorVisualChanged;
        public int TactorCount => 12; // Seatback: A1-A2, B1-B2, C1-C2 (6) + Wrist: D1-D2, E1-E2, F1-F2 (6) = 12

        private bool _isConnected = false;
        private int _deviceID = 0;
        private const int DEFAULT_GAIN = 150;
        
        // Thread affinity: DLL requires all calls on the same thread
        private Thread _dllThread = null;
        private readonly ManualResetEvent _dllThreadReady = new ManualResetEvent(false);
        private volatile bool _dllThreadRunning = false;
        
        // Use ManualResetEvent for direct Pulse calls (like test pulse)
        private readonly ManualResetEvent _pulseReady = new ManualResetEvent(false);
        private readonly ManualResetEvent _pulseComplete = new ManualResetEvent(false);
        private readonly object _pulseLock = new object();
        private int _pendingTactorNum = 0;
        private int _pendingDuration = 0;
        private int _pendingDelay = 0;
        private int _pulseResult = -999; // Use -999 to indicate "not set yet" (different from -1 which is a valid error)

        private void DllThreadWorker()
        {
            // All DLL calls must happen on this dedicated thread
            System.Diagnostics.Debug.WriteLine($"DLL thread started: {Thread.CurrentThread.ManagedThreadId}");
            
            try
            {
                // Check if DLL exists
                string dllPath = DLL_PATH;
                if (!Path.IsPathRooted(dllPath))
                {
                    dllPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DLL_PATH);
                }
                
                if (!File.Exists(dllPath))
                {
                    throw new FileNotFoundException(
                        $"TactorInterface.dll not found at: {dllPath}\n" +
                        "Please copy TactorInterface.dll to the application folder (bin\\Debug or bin\\Release)."
                    );
                }

                // Initialize TDK API on this thread
                int initResult = InitializeTI();
                if (initResult == 0)
                {
                    System.Diagnostics.Debug.WriteLine("TDK Initialized successfully on DLL thread");
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Failed to initialize TDK API. Return code: {initResult}\n" +
                        "Check if DLL is correct and compatible with this version."
                    );
                }

                // Longer delay after initialization
                Thread.Sleep(500);

                // Discover devices on this thread
                int deviceCount = 0;
                int[] discoveryTypes = { 1, 0, 2, 3 };
                int maxRetries = 5;
                
                foreach (int discoveryType in discoveryTypes)
                {
                    System.Diagnostics.Debug.WriteLine($"Trying discovery with type={discoveryType}");
                    
                    for (int retry = 0; retry < maxRetries; retry++)
                    {
                        deviceCount = Discover(discoveryType);
                        System.Diagnostics.Debug.WriteLine($"  Attempt {retry + 1}: Found {deviceCount} device(s)");
                        
                        if (deviceCount > 0)
                        {
                            System.Diagnostics.Debug.WriteLine($"Successfully discovered {deviceCount} device(s) using type={discoveryType}");
                            break;
                        }
                        
                        if (retry < maxRetries - 1)
                        {
                            Thread.Sleep(300);
                        }
                    }
                    
                    if (deviceCount > 0) break;
                }

                if (deviceCount <= 0)
                {
                    throw new InvalidOperationException(
                        $"No TDK/Taction devices found after trying multiple discovery methods.\n\n" +
                        "Troubleshooting steps:\n" +
                        "1. ✓ Verify device is physically connected\n" +
                        "2. ✓ Check Device Manager\n" +
                        "3. ✓ Ensure device is powered on\n" +
                        "4. ✓ Close TAction Creator if running"
                    );
                }

                // Get device name and connect on this thread
                IntPtr namePtr = GetDiscoveredDeviceName(0);
                string deviceName = Marshal.PtrToStringAnsi(namePtr);
                System.Diagnostics.Debug.WriteLine($"Device name: {deviceName}");

                if (string.IsNullOrEmpty(deviceName))
                {
                    throw new InvalidOperationException(
                        "Device was discovered but device name is empty or invalid.\n" +
                        "This may indicate a driver or API compatibility issue."
                    );
                }

                int connectResult = Connect(deviceName, 1, IntPtr.Zero);
                if (connectResult >= 0)
                {
                    // Some APIs return a device handle/index from Connect; others return 0 for success.
                    // Use the returned value as deviceID if positive; otherwise fall back to 0 (first discovered).
                    _deviceID = connectResult > 0 ? connectResult : 0;
                    System.Diagnostics.Debug.WriteLine($"Connected to device '{deviceName}' successfully on DLL thread. Connect returned: {connectResult}, Using deviceID: {_deviceID}");
                    _isConnected = true;

                    // Wait for device to fully initialize
                    Thread.Sleep(1000);
                    
                    // Test Pulse on this thread
                    System.Diagnostics.Debug.WriteLine("Testing Pulse function with tactor 1 on DLL thread...");
                    int testPulseResult = Pulse(_deviceID, 1, 100, 0);
                    System.Diagnostics.Debug.WriteLine($"Test Pulse result: {testPulseResult} (deviceID={_deviceID}, tactor=1, duration=100ms, delay=0)");
                    Thread.Sleep(150);
                    
                    int testPulseWithDelay = Pulse(_deviceID, 1, 100, 10);
                    System.Diagnostics.Debug.WriteLine($"Test Pulse with delay result: {testPulseWithDelay}");
                    Thread.Sleep(150);

                    // Set gain on this thread
                    SetGain();
                    System.Diagnostics.Debug.WriteLine("Device gain settings applied successfully");

                    // Sanity check: try another test pulse AFTER SetGain
                    System.Diagnostics.Debug.WriteLine("Testing Pulse after SetGain (tactor 1, 100ms, delay 0)...");
                    int postGainPulse = Pulse(_deviceID, 1, 100, 0);
                    System.Diagnostics.Debug.WriteLine($"Post-SetGain Pulse result: {postGainPulse}");
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Failed to connect to device '{deviceName}'. Connection returned code: {connectResult}"
                    );
                }
                
                // Signal that initialization is complete
                _dllThreadReady.Set();
                
                // Process Pulse requests directly (like test pulse)
                System.Diagnostics.Debug.WriteLine("DLL thread entering Pulse processing loop...");
                while (_dllThreadRunning)
                {
                    // Wait for Pulse request
                    if (_pulseReady.WaitOne(100)) // Check every 100ms
                    {
                        _pulseReady.Reset(); // Reset the event
                        
                        lock (_pulseLock)
                        {
                            try
                            {
                                // EXACT SAME CALL as working test pulse:
                                // Pulse(deviceID, tactor, duration, delay)
                                // Test pulse: Pulse(_deviceID, 1, 100, 0) - returns 0, works!
                                System.Diagnostics.Debug.WriteLine($"[DLL THREAD {Thread.CurrentThread.ManagedThreadId}] Calling Pulse: deviceID={_deviceID}, tactor={_pendingTactorNum}, duration={_pendingDuration}ms, delay={_pendingDelay}ms");
                                
                                // EXACT SAME syntax as test pulse - direct call
                                int result = Pulse(_deviceID, _pendingTactorNum, _pendingDuration, _pendingDelay);
                                _pulseResult = result;
                                
                                if (result < 0)
                                {
                                    int lastErr = Marshal.GetLastWin32Error();
                                    System.Diagnostics.Debug.WriteLine($"[DLL THREAD {Thread.CurrentThread.ManagedThreadId}] Pulse result: {result}, LastError: {lastErr}");
                                }
                                else
                                {
                                    System.Diagnostics.Debug.WriteLine($"[DLL THREAD {Thread.CurrentThread.ManagedThreadId}] Pulse result: {result}");
                                }
                                
                                // Signal that pulse is complete
                                _pulseComplete.Set();
                                
                                // No enforced inter-pulse delay; allow same-frame tactors to fire back-to-back
                                // If needed, a tiny delay can be added here (e.g., Thread.Sleep(1))
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Exception in Pulse on DLL thread: {ex.Message}");
                                _pulseResult = -1;
                                _pulseComplete.Set();
                            }
                        }
                    }
                }
                System.Diagnostics.Debug.WriteLine("DLL thread exiting Pulse processing loop");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception in DLL thread: {ex.Message}");
                _dllThreadReady.Set(); // Signal even on error
            }
        }

        public async Task InitializeAsync()
        {
            await Task.Run(() =>
            {
                // Create and start dedicated DLL thread
                _dllThreadRunning = true;
                _dllThread = new Thread(DllThreadWorker)
                {
                    IsBackground = false,
                    Name = "TDK_DLL_Thread"
                };
                _dllThread.Start();
                
                // Wait for DLL thread to complete initialization
                if (_dllThreadReady.WaitOne(10000)) // 10 second timeout
                {
                    System.Diagnostics.Debug.WriteLine("DLL thread initialization completed");
                }
                else
                {
                    throw new TimeoutException("DLL thread initialization timed out");
                }
            });
        }

        private void SetGain()
        {
            // Set gain for tactors 1-16 (device has 16 tactors based on SetGain success)
            // This is called from DllThreadWorker, so it's on the correct thread
            System.Diagnostics.Debug.WriteLine($"SetGain: Using deviceID={_deviceID}, gain={DEFAULT_GAIN}");
            
            for (int x = 1; x <= 16; x++)
            {
                try
                {
                    int result = ChangeGain(_deviceID, x, DEFAULT_GAIN, 0);
                    if (result >= 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"SetGain: tactor {x} succeeded");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"SetGain: tactor {x} returned {result}");
                    }
                    
                    // Small delay between SetGain calls
                    Thread.Sleep(5);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"SetGain: Could not set gain for tactor {x}: {ex.Message}");
                }
            }
        }
        
        private async Task<int> QueuePulseAsync(int tactorNum, int duration, int delay)
        {
            // Use EXACT SAME approach as test pulse - direct call on DLL thread
            // Test pulse works with: Pulse(_deviceID, 1, 100, 0) on DLL thread
            return await Task.Run(() =>
            {
                // Wait for DLL thread to be ready
                if (!_dllThreadReady.WaitOne(1000))
                {
                    System.Diagnostics.Debug.WriteLine("[MAIN] DLL thread not ready!");
                    return -1;
                }
                
                lock (_pulseLock)
                {
                    _pendingTactorNum = tactorNum;
                    _pendingDuration = duration;
                    _pendingDelay = delay;
                    _pulseResult = -999; // Reset result (use -999 to indicate "not set yet")
                    _pulseComplete.Reset(); // Reset completion event
                }
                
                System.Diagnostics.Debug.WriteLine($"[MAIN THREAD {Thread.CurrentThread.ManagedThreadId}] Signaling DLL thread to call Pulse: tactor={tactorNum}, duration={duration}ms, delay={delay}ms");
                _pulseReady.Set(); // Signal DLL thread
                
                // Wait for pulse to complete (DLL thread will signal when done)
                if (_pulseComplete.WaitOne(2000)) // 2 second timeout
                {
                    lock (_pulseLock)
                    {
                        int result = _pulseResult;
                        _pulseResult = -999; // Reset for next call
                        _pendingTactorNum = 0; // Reset
                        System.Diagnostics.Debug.WriteLine($"[MAIN THREAD {Thread.CurrentThread.ManagedThreadId}] Got Pulse result: {result}");
                        return result;
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[MAIN] Pulse timeout - no result received!");
                    return -1;
                }
            });
        }

        public async Task PlayPatternAsync(TactilePattern pattern, CancellationToken ct = default)
        {
            if (!_isConnected)
            {
                // Fallback to visual-only if not connected
                for (int r = 0; r < pattern.Repeat; r++)
                {
                    foreach (var frame in pattern.Frames)
                    {
                        if (ct.IsCancellationRequested) break;
                        foreach (var id in frame.Distinct()) TactorVisualChanged?.Invoke(id, true);
                        await Task.Delay(pattern.BurstMs, ct);
                        foreach (var id in frame.Distinct()) TactorVisualChanged?.Invoke(id, false);
                        await Task.Delay(pattern.ISIMs, ct);
                    }
                }
                return;
            }
            
            // Play pattern with real tactors
            // All Pulse calls are queued to the dedicated DLL thread
            for (int r = 0; r < pattern.Repeat; r++)
            {
                foreach (var frame in pattern.Frames)
                {
                    if (ct.IsCancellationRequested) break;

                    // Turn on tactors in this frame
                    // Queue each Pulse to the dedicated DLL thread
                    foreach (var tactorId in frame.Distinct())
                    {
                        int sdkTactorNum = MapToSDKTactorNum(tactorId);
                        
                        // Limit to valid tactors (1-16) - device only has 16 tactors
                        if (sdkTactorNum < 1 || sdkTactorNum > 16)
                        {
                            System.Diagnostics.Debug.WriteLine($"Skipping invalid tactor {sdkTactorNum} (must be 1-16)");
                            TactorVisualChanged?.Invoke(tactorId, true); // Still update UI
                            continue;
                        }
                        
                        // Queue Pulse to DLL thread (same thread that initialization used)
                        System.Diagnostics.Debug.WriteLine($"[MAIN THREAD {Thread.CurrentThread.ManagedThreadId}] Queueing Pulse for tactor {sdkTactorNum} (duration=100ms, delay=0)");
                        
                        int pulseResult = await QueuePulseAsync(sdkTactorNum, 100, 0);
                        
                        System.Diagnostics.Debug.WriteLine($"[MAIN THREAD {Thread.CurrentThread.ManagedThreadId}] Got Pulse result: {pulseResult}");
                        
                        if (pulseResult < 0)
                        {
                            System.Diagnostics.Debug.WriteLine($"WARNING: Pulse for tactor {sdkTactorNum} returned {pulseResult}");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"SUCCESS: Pulse for tactor {sdkTactorNum} returned {pulseResult}");
                        }
                        
                        // Update UI
                        TactorVisualChanged?.Invoke(tactorId, true);
                        
                        // No per-tactor delay within a frame; fire as close together as possible
                    }

                    // Wait for burst duration
                    await Task.Delay(pattern.BurstMs, ct);

                    // Turn off tactors (UI only - Pulse already completed, but update UI)
                    foreach (var tactorId in frame.Distinct())
                    {
                        TactorVisualChanged?.Invoke(tactorId, false);
                    }

                    // Wait for ISI before next frame
                    await Task.Delay(pattern.ISIMs, ct);
                }
            }
        }

        public void StopAll()
        {
            // Do NOT close the device here. This method is called before starting patterns.
            // Closing the device would make subsequent Pulse calls fail with -1.

            // Always update UI
            for (int i = 0; i < TactorCount; i++)
                TactorVisualChanged?.Invoke(i, false);
        }
        
        // Cleanup when disposing
        public void Dispose()
        {
            _dllThreadRunning = false;
            if (_dllThread != null && _dllThread.IsAlive)
            {
                _dllThread.Join(1000); // Wait up to 1 second for thread to finish
            }
        }

        /// <summary>
        /// Maps our 12 UI indices (A1-A2, B1-B2, C1-C2, D1-D2, E1-E2, F1-F2) to TDK's actual tactor numbers (1-based).
        /// HARDCODED mapping 1→1 for tactors 1..12.
        /// </summary>
        private int MapToSDKTactorNum(int ourIndex)
        {
            // HARDCODED mapping: UI index → TDK tactor number (1..12)
            // Order of UI indices must match MainWindow._namesOrder (A1-A2, B1-B2, C1-C2, D1-D2, E1-E2, F1-F2)
            int[] hardcodedMapping = new int[]
            {
                1,  2,  3,  4,  5,  6,   // A1-A2, B1-B2, C1-C2 (Seatback: 0..5)
                7,  8,  9,  10, 11, 12  // D1-D2, E1-E2, F1-F2 (Wrist: 6..11)
            };
            
            if (ourIndex >= 0 && ourIndex < hardcodedMapping.Length)
            {
                int sdkTactor = hardcodedMapping[ourIndex];
                System.Diagnostics.Debug.WriteLine($"Mapping: UI index {ourIndex} → TDK tactor {sdkTactor}");
                return sdkTactor;
            }
            
            // Fallback: simple +1 mapping
            System.Diagnostics.Debug.WriteLine($"Mapping fallback: UI index {ourIndex} → TDK tactor {ourIndex + 1}");
            return ourIndex + 1;
        }
    }
}
