# TDK/Taction Tactor Integration Guide - End-to-End Steps

## Prerequisites
- Windows 10/11 with .NET Framework 4.7.2 or later
- Visual Studio 2019/2022 (or VS Code with C# extension)
- TDK/Taction Creator software installed (if available)
- Physical TDK/Taction tactors connected to your laptop

---

## Step 1: Locate the TDK/Taction SDK DLL

### Option A: From TDK/Taction Creator Software
1. **Open TDK/Taction Creator** on the professor's computer
2. **Find the SDK/DLL location:**
   - Common locations:
     - `C:\Program Files\TDK\Taction Creator\SDK\`
     - `C:\Program Files (x86)\TDK\Taction Creator\lib\`
     - `C:\Program Files\TDK\Taction Creator\bin\`
     - Check installation folder for `.dll` files
3. **Look for DLL files like:**
   - `TactionSDK.dll`
   - `TDKTaction.dll`
   - `TactionAPI.dll`
   - `TactionCore.dll`
   - Or similar names
4. **Copy the DLL file(s)** to your project folder (you'll reference them later)

### Option B: Download from TDK/Taction Website
1. Visit TDK/Taction official website or developer portal
2. Download the SDK package (usually includes DLLs and documentation)
3. Extract the SDK to a folder
4. Find the main DLL file (usually in `bin\`, `lib\`, or `SDK\` folder)

### Option C: Check Documentation/Examples
1. Look for sample projects or SDK documentation
2. SDK usually comes with:
   - `.dll` file (main library)
   - `.xml` file (IntelliSense documentation)
   - `README.md` or integration guide
   - Example projects in C#/C++

---

## Step 2: Install Drivers (if needed)

1. **Connect the Taction device to your laptop** (USB/Bluetooth)
2. **Check Device Manager:**
   - Press `Win + X` → Device Manager
   - Look for "TDK", "Taction", or "Unknown device" under USB/Bluetooth devices
3. **If device shows as unknown:**
   - Install drivers from TDK/Taction website
   - Or use drivers included with Creator software
   - Common driver location: `C:\Program Files\TDK\Taction Creator\Drivers\`
4. **Verify device is recognized:**
   - Device should appear with proper name (not "Unknown device")
   - Note the COM port if it's a serial device

---

## Step 3: Add DLL Reference to Your Project

### Method 1: Using Visual Studio (Recommended)

1. **Open your project** in Visual Studio
2. **Right-click `TactorMatching3` project** in Solution Explorer
3. **Select "Add" → "Reference"**
4. **Click "Browse" tab**
5. **Click "Browse..." button**
6. **Navigate to where you saved the TDK/Taction DLL**
7. **Select the `.dll` file** (e.g., `TactionSDK.dll`)
8. **Click "Add" → "OK"**
9. **Verify the reference appears** in Solution Explorer under "References"

### Method 2: Manual Edit (Alternative)

1. **Copy the DLL** to your project folder:
   - Create folder: `TactorMatching3\Libs\`
   - Copy `TactionSDK.dll` to `TactorMatching3\Libs\TactionSDK.dll`
2. **Edit `TactorMatching3.csproj`** and add:
```xml
<ItemGroup>
  <Reference Include="TactionSDK">
    <HintPath>Libs\TactionSDK.dll</HintPath>
  </Reference>
</ItemGroup>
```
3. **Also copy DLL to output folder** (add to `TactorMatching3.csproj`):
```xml
<ItemGroup>
  <None Include="Libs\TactionSDK.dll">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

---

## Step 4: Find SDK API Documentation

1. **Look for SDK documentation:**
   - `README.md` in SDK folder
   - `API_Reference.pdf` or similar
   - `TactionSDK.xml` (IntelliSense docs)
   - Example projects in SDK package
2. **Common API methods to look for:**
   - `Initialize()` or `Connect()`
   - `SetTactor(int index, bool state)` or `ActivateTactor(int index)`
   - `SetAllTactors(bool state)` or `StopAll()`
   - `GetTactorCount()` or `GetDeviceCount()`
   - `Disconnect()` or `Close()`

---

## Step 5: Update TactionHapticsBackend.cs

### 5.1 Add Using Statement
At the top of `TactionHapticsBackend.cs`, add:
```csharp
using TactionSDK; // or whatever namespace the SDK uses
```

### 5.2 Add SDK Instance Variable
Replace the TODO section with:
```csharp
private TactionDevice _device; // Adjust class name based on SDK
private bool _isConnected = false;
```

### 5.3 Implement InitializeAsync()
Replace the TODO section with actual SDK calls:
```csharp
public async Task InitializeAsync()
{
    try
    {
        _device = new TactionDevice(); // Adjust based on SDK
        await Task.Run(() => _device.Connect()); // or _device.Initialize()
        _isConnected = true;
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException(
            "Failed to connect to Taction device. " +
            "Make sure drivers are installed and device is connected.", ex);
    }
}
```

### 5.4 Implement PlayPatternAsync()
Replace the fallback code with:
```csharp
public async Task PlayPatternAsync(TactilePattern pattern, CancellationToken ct = default)
{
    for (int r = 0; r < pattern.Repeat; r++)
    {
        foreach (var frame in pattern.Frames)
        {
            if (ct.IsCancellationRequested) break;

            // Turn on tactors in this frame
            foreach (var tactorId in frame.Distinct())
            {
                var sdkTactorIndex = MapToSDKIndex(tactorId);
                _device.SetTactor(sdkTactorIndex, true); // Adjust method name
                TactorVisualChanged?.Invoke(tactorId, true);
            }
            await Task.Delay(pattern.BurstMs, ct);

            // Turn off tactors in this frame
            foreach (var tactorId in frame.Distinct())
            {
                var sdkTactorIndex = MapToSDKIndex(tactorId);
                _device.SetTactor(sdkTactorIndex, false); // Adjust method name
                TactorVisualChanged?.Invoke(tactorId, false);
            }
            await Task.Delay(pattern.ISIMs, ct);
        }
    }
}
```

### 5.5 Implement StopAll()
```csharp
public void StopAll()
{
    if (_isConnected && _device != null)
    {
        // Option 1: SDK has StopAll method
        _device.StopAll(); // Adjust method name
        
        // Option 2: Loop through all tactors
        // for (int i = 0; i < TactorCount; i++)
        // {
        //     var sdkIndex = MapToSDKIndex(i);
        //     _device.SetTactor(sdkIndex, false);
        // }
    }
    
    // Always update UI
    for (int i = 0; i < TactorCount; i++)
        TactorVisualChanged?.Invoke(i, false);
}
```

### 5.6 Implement MapToSDKIndex()
This maps your 18 indices (A1..F3 = 0..17) to SDK's tactor indices:
```csharp
private int MapToSDKIndex(int ourIndex)
{
    // Your mapping depends on how SDK numbers tactors
    // Example 1: Direct mapping (if SDK uses 0-17)
    return ourIndex;
    
    // Example 2: If SDK uses different numbering
    // int[] sdkMapping = { 5, 6, 7, 8, 9, 10, ... }; // SDK's actual indices
    // return sdkMapping[ourIndex];
    
    // Example 3: If SDK uses channel-based addressing
    // return ourIndex + 1; // or some offset
}
```

**Note:** You'll need to figure out the correct mapping by:
- Reading SDK documentation
- Testing with SDK's example code
- Using SDK's test/calibration tool

---

## Step 6: Update Configuration

1. **Open `haptics.config.json`**
2. **Change backend from "mock" to "taction":**
```json
{
  "backend": "taction",
  ...
}
```

---

## Step 7: Build and Test

1. **Build the project:**
   - Press `Ctrl+Shift+B` or Build → Build Solution
   - Check for errors
2. **Copy DLL to output folder** (if not auto-copied):
   - Copy `TactionSDK.dll` to `bin\Debug\` (or `bin\Release\`)
3. **Run the application:**
   - Press `F5` or Debug → Start Debugging
4. **Verify connection:**
   - Application should connect to device on startup
   - If connection fails, check error message
5. **Test patterns:**
   - Press Arrow keys or WASD to trigger patterns
   - Tactors should vibrate instead of just visual feedback

---

## Step 8: Troubleshooting

### DLL Not Found Error
- **Solution:** Copy DLL to `bin\Debug\` folder manually
- **Or:** Set DLL to "Copy to Output Directory = Always" in project properties

### Device Not Found Error
- Check USB/Bluetooth connection
- Verify drivers are installed (Device Manager)
- Try running TDK/Taction Creator first to test device connection
- Check if device needs to be powered on or in specific mode

### API Method Not Found
- Verify you're using correct namespace: `using TactionSDK;`
- Check SDK documentation for exact method names
- Look at SDK example projects for reference

### Tactors Not Responding
- Verify `MapToSDKIndex()` mapping is correct
- Test with SDK's example/test application first
- Check if SDK requires initialization sequence
- Verify tactor indices match your hardware setup

---

## Step 9: Deployment to Another Computer

1. **Copy entire `bin\Release\` folder** (or `bin\Debug\` if using debug build)
2. **Include these files:**
   - `TactorMatching3.exe`
   - `TactorMatching3.exe.config`
   - `TactionSDK.dll` (and any other DLL dependencies)
   - `haptics.config.json`
   - `frame.wav` (if using custom sound)
3. **On target computer:**
   - Install .NET Framework 4.7.2+ (if not already installed)
   - Install TDK/Taction drivers (if needed)
   - Connect tactors
   - Run `TactorMatching3.exe`

---

## Quick Reference: What You Need

1. ✅ **TDK/Taction SDK DLL** (from Creator software or website)
2. ✅ **SDK Documentation** (API reference, example code)
3. ✅ **Drivers installed** (if device requires them)
4. ✅ **DLL reference added** to project
5. ✅ **TactionHapticsBackend.cs updated** with SDK calls
6. ✅ **Config set to "taction"** instead of "mock"
7. ✅ **Tactor mapping verified** (indices 0-17 to SDK indices)

---

## Next Steps After Integration

1. Test each direction (left, right, front, rear)
2. Verify urgency levels (far, mid, near) work correctly
3. Test continuous mode (Shift + Direction)
4. Verify reaction time logging still works
5. Calibrate tactor intensity if SDK supports it

---

**Need Help?**
- Check SDK documentation first
- Look at SDK example projects
- Contact TDK/Taction support if SDK documentation is unclear
- Share the SDK API methods you find, and I can help implement them

