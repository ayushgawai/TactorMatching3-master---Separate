# TDK Tactor Integration - Step-by-Step Setup Guide

Based on your original code, here are the exact steps to connect real TDK tactors.

---

## Step 1: Get TactorInterface.dll

### From Professor's Computer:
1. **Navigate to:** `C:\Users\minisim\Desktop\Tactors\TDKAPI_1.0.6.0\libraries\Windows\`
2. **Copy the file:** `TactorInterface.dll`
3. **Also copy any dependencies** (if there are other `.dll` files in that folder)

### Alternative Locations:
- Check if TDK/Taction Creator software is installed on your laptop
- Look in: `C:\Program Files\TDK\` or `C:\Program Files (x86)\TDK\`
- Download from TDK/Taction website if available

---

## Step 2: Place DLL in Your Project

### Option A: Copy to Output Folder (Recommended)
1. **Copy `TactorInterface.dll`** to:
   - `TactorMatching3\bin\Debug\` (for Debug builds)
   - `TactorMatching3\bin\Release\` (for Release builds)
2. **Or copy to both** to be safe

### Option B: Add to Project (Alternative)
1. **Create folder:** `TactorMatching3\Libs\`
2. **Copy `TactorInterface.dll`** to `TactorMatching3\Libs\`
3. **In Visual Studio:** Right-click project → Add → Existing Item → Select DLL
4. **Set properties:** Right-click DLL → Properties → Copy to Output Directory = "Copy always"

---

## Step 3: Install Drivers (if needed)

1. **Connect the TDK tactor device** to your laptop (USB/Bluetooth)
2. **Check Device Manager:**
   - Press `Win + X` → Device Manager
   - Look for "TDK", "Taction", or "Unknown device"
3. **If unknown device:**
   - Install drivers from TDK/Taction website
   - Or use drivers that came with the device
   - Or check the SDK folder for drivers

---

## Step 4: Update Configuration

1. **Open:** `TactorMatching3\haptics.config.json`
2. **Change:** `"backend": "mock"` → `"backend": "taction"`
3. **Save the file**

---

## Step 5: Adjust Tactor Mapping (if needed)

The code uses a default mapping from your 18 indices (A1..F3) to TDK tactor numbers.

**Current mapping:**
- Seat (A1..C3 = 0..8) → TDK tactors 1-9
- Back (D1..F3 = 9..17) → TDK tactors 10-18

**If your hardware uses different numbering:**

1. **Open:** `TactorMatching3\Haptics\TactionHapticsBackend.cs`
2. **Find the method:** `MapToSDKTactorNum(int ourIndex)`
3. **Adjust the mapping** based on your actual hardware

**Example:** If your seat uses tactors 1-6 and back uses 9-14 (like original code):
```csharp
private int MapToSDKTactorNum(int ourIndex)
{
    // Seat (A1..C3 = 0..8) → map to 1-6 (reuse if you have fewer)
    if (ourIndex < 9)
    {
        // Map 9 seat tactors to 6 pan tactors (adjust as needed)
        int[] seatMapping = { 1, 2, 3, 4, 5, 6, 1, 2, 3 }; // Example reuse
        return seatMapping[ourIndex];
    }
    else
    {
        // Back (D1..F3 = 9..17) → map to 9-14
        return ourIndex; // Adjust if needed
    }
}
```

---

## Step 6: Build and Test

1. **Build the project:**
   - Press `Ctrl+Shift+B` or Build → Build Solution
   - Check for errors

2. **Verify DLL is in output folder:**
   - Check `bin\Debug\TactorInterface.dll` exists
   - If not, copy it manually

3. **Connect tactor device** to your laptop

4. **Run the application:**
   - Press `F5` or Debug → Start Debugging
   - Check Output window for connection messages

5. **Expected behavior:**
   - Application should connect on startup
   - You should see "TDK Initialized" and "Connected" in Debug output
   - If connection fails, you'll see an error message

---

## Step 7: Testing

### Test 1: Connection
1. **Run the app**
2. **Check Debug Output** (View → Output → Show output from: Debug)
3. **Look for:**
   - "TDK Initialized"
   - "Tactors discovered: X" (should be > 0)
   - "Device name: [name]"
   - "Connected to device"

### Test 2: Single Pattern
1. **Press Arrow key or WASD** (e.g., W for front)
2. **Verify:**
   - UI cells light up
   - **Tactors physically vibrate** (not just visual)
   - Pattern matches expected direction

### Test 3: Urgency Levels
1. **Press W once** = Far (slow pattern)
2. **Press W twice quickly** = Mid (medium speed)
3. **Press W three times quickly** = Near (fast pattern)
4. **Verify tactors respond with correct speed**

### Test 4: Continuous Mode
1. **Hold Shift + W** = Continuous front pattern
2. **Press Space** = Should stop
3. **Verify tactors stop immediately**

### Test 5: Reaction Time
1. **Press W** to start pattern
2. **Press Numpad '+'** as soon as you feel/hear a frame
3. **Check:** `hmi_log.csv` in `bin\Debug\` folder
4. **Verify RT is recorded correctly**

---

## Troubleshooting

### Error: "TactorInterface.dll not found"
- **Solution:** Copy DLL to `bin\Debug\` folder manually
- **Or:** Update `DLL_PATH` in `TactionHapticsBackend.cs` to absolute path

### Error: "No TDK/Taction devices found"
- **Check:** Device is connected (USB/Bluetooth)
- **Check:** Device is powered on
- **Check:** Drivers are installed (Device Manager)
- **Try:** Run TDK/Taction Creator software first to test device connection

### Error: "Failed to connect to device"
- **Check:** Device is not already in use by another application
- **Check:** Close TDK/Taction Creator if it's running
- **Check:** USB/Bluetooth connection is stable

### Tactors Not Responding
- **Check:** `MapToSDKTactorNum()` mapping is correct
- **Test:** Try different tactor numbers to find correct mapping
- **Check:** Gain values (adjust `DEFAULT_GAIN` in code if needed)
- **Verify:** Tactors work with TDK/Taction Creator software

### Wrong Tactors Vibrating
- **Problem:** Tactor mapping is incorrect
- **Solution:** Adjust `MapToSDKTactorNum()` method
- **Test:** Systematically test each direction to find correct mapping

### Application Crashes on Startup
- **Check:** DLL is correct version (32-bit vs 64-bit)
- **Check:** .NET Framework 4.7.2+ is installed
- **Check:** DLL is in the correct folder

---

## Quick Reference Checklist

- [ ] `TactorInterface.dll` copied to `bin\Debug\` folder
- [ ] Tactor device connected to laptop
- [ ] Drivers installed (if needed)
- [ ] `haptics.config.json` set to `"backend": "taction"`
- [ ] Application builds without errors
- [ ] Application runs and connects successfully
- [ ] Tactors vibrate when patterns are triggered
- [ ] All directions work (left, right, front, rear)
- [ ] Urgency levels work (far, mid, near)
- [ ] Continuous mode works (Shift + Direction)
- [ ] Reaction time logging works
- [ ] `hmi_log.csv` is created and records data

---

## Next Steps After Setup

1. **Calibrate tactor mapping** if some tactors don't match
2. **Adjust gain values** if vibration is too weak/strong
3. **Test with wheelchair setup** to verify all 18 tactors work
4. **Document the correct tactor mapping** for future reference

---

## Files Modified/Created

- ✅ `TactionHapticsBackend.cs` - Updated with TDK API integration
- ✅ `haptics.config.json` - Change backend to "taction"
- ✅ `TactorInterface.dll` - Copy to project folder (you need to do this)

---

**Need Help?**
- Check Debug Output window for error messages
- Verify device works with TDK/Taction Creator software first
- Share error messages or behavior issues, and I can help troubleshoot

