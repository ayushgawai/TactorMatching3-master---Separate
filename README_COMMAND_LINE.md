# TactorMatching3 - Command-Line Control 🎯

## Overview

Your TactorMatching3 application now supports **command-line control** for automated triggering from Python scripts!

**Key Features:**
- ✅ Single executable works both ways (UI and command-line)
- ✅ No breaking changes to existing functionality
- ✅ Python integration ready out-of-the-box
- ✅ 12 tactor patterns (4 directions × 3 urgency levels)
- ✅ Optional continuous play mode
- ✅ Zero additional Python dependencies required

---

## 🚀 Quick Start

### For Interactive Testing

```bash
python tactor_demo.py
```

### For Python Integration

```python
from tactor_demo import trigger_tactor
trigger_tactor('left', 'near')
```

### For Command-Line

```bash
TactorMatching3.exe --direction left --level near
```

---

## 📂 Project Files

### Modified Files (Your Existing Code)
- ✅ `TactorMatching3/App.xaml.cs` - Added command-line detection
- ✅ `TactorMatching3/TactorMatching3.csproj` - Added new file reference

### New Files (Created for CLI Support)
- ✅ `TactorMatching3/HeadlessRunner.cs` - Headless execution engine
- ✅ `tactor_demo.py` - Python demo script (comprehensive!)
- ✅ `DEPLOYMENT_GUIDE.md` - Complete deployment documentation
- ✅ `DEPLOYMENT_README.txt` - Quick reference for deployment
- ✅ `BUILD_RELEASE.md` - How to build release package
- ✅ `IMPLEMENTATION_SUMMARY.md` - What was done and how it works
- ✅ `test_all_patterns.bat` - Windows batch script for quick testing
- ✅ `create_deployment_package.ps1` - Automated packaging script
- ✅ `README_COMMAND_LINE.md` - This file!

---

## 🔨 Building

### Quick Build (Visual Studio)

1. Open `TactorMatching3.sln`
2. Change to **Release** mode (top toolbar)
3. Press `Ctrl+Shift+B`
4. Files will be in `TactorMatching3\bin\Release\`

### Automated Packaging

```powershell
.\create_deployment_package.ps1
```

This creates a `TactorMatching3_Package` folder with all required files.

---

## 📦 Deployment

### What to Share with Other Teams

1. **Run the packaging script:**
   ```powershell
   .\create_deployment_package.ps1
   ```

2. **Test the package:**
   ```bash
   cd TactorMatching3_Package
   python tactor_demo.py
   ```

3. **Create ZIP and distribute:**
   - The script will offer to create a ZIP
   - Or manually: Right-click folder → Send to → Compressed folder

### Package Contents

```
TactorMatching3_Package/
├── TactorMatching3.exe          (Your application)
├── Newtonsoft.Json.dll          (JSON parser)
├── TactorInterface.dll          (Tactor hardware API)
├── eai_*.dll                    (Hardware drivers)
├── haptics.config.json          (Configuration)
└── tactor_demo.py               (Python demo)
```

All files must stay together in the same folder!

---

## 🎯 Usage Examples

### Example 1: Simple Trigger

```python
from tactor_demo import trigger_tactor

# Trigger a single pattern
trigger_tactor('left', 'near')
```

### Example 2: Distance-Based Warning

```python
def collision_warning(direction, distance_meters):
    """Trigger warning based on distance"""
    if distance_meters < 5:
        trigger_tactor(direction, 'near')
    elif distance_meters < 15:
        trigger_tactor(direction, 'mid')
    else:
        trigger_tactor(direction, 'far')

collision_warning('front', 3)  # Critical!
```

### Example 3: Progressive Alert

```python
import time

# Escalating warning
for level in ['far', 'mid', 'near']:
    trigger_tactor('front', level)
    time.sleep(1)
```

### Example 4: 360° Awareness

```python
# Scan all directions
for direction in ['front', 'right', 'rear', 'left']:
    trigger_tactor(direction, 'mid')
    time.sleep(0.8)
```

### Example 5: Continuous Play

```python
# Play for 5 seconds continuously
trigger_tactor('left', 'near', duration_ms=5000)
```

---

## 🎨 Available Patterns

| Direction | Level | Timing | Use Case |
|-----------|-------|--------|----------|
| **left** | far | Slow, gentle | Vehicle distant on left |
| **left** | mid | Moderate | Vehicle approaching left |
| **left** | near | Fast, urgent | Vehicle close on left |
| **right** | far | Slow, gentle | Vehicle distant on right |
| **right** | mid | Moderate | Vehicle approaching right |
| **right** | near | Fast, urgent | Vehicle close on right |
| **front** | far | Slow, gentle | Object ahead (distant) |
| **front** | mid | Moderate | Slowing vehicle ahead |
| **front** | near | Fast, urgent | Collision imminent! |
| **rear** | far | Slow, gentle | Vehicle behind (distant) |
| **rear** | mid | Moderate | Vehicle approaching from rear |
| **rear** | near | Fast, urgent | Rear collision imminent! |

**Urgency Mapping:**
- **far**: 230ms burst, 280ms ISI (gentle)
- **mid**: 160ms burst, 190ms ISI (moderate)
- **near**: 110ms burst, 120ms ISI (urgent)

---

## 🧪 Testing

### Method 1: Interactive Demo
```bash
python tactor_demo.py
```
Choose from 9 different demo scenarios!

### Method 2: Batch Script
```bash
test_all_patterns.bat
```
Tests all 12 patterns sequentially.

### Method 3: Direct Command
```bash
TactorMatching3.exe --direction front --level mid
```

### Method 4: Mock Mode (No Hardware)
Edit `haptics.config.json`:
```json
{
  "backend": "mock"
}
```
Now run any test without hardware!

---

## 🔧 Configuration

### haptics.config.json

```json
{
  "backend": "taction",        // "taction" or "mock"
  "participantId": "P001"      // For logging
}
```

**Backend Options:**
- `taction` - Use real tactor hardware
- `mock` - Visual-only mode (no hardware required)

---

## 📖 Documentation Files

| File | Purpose |
|------|---------|
| `IMPLEMENTATION_SUMMARY.md` | What was changed and why |
| `DEPLOYMENT_GUIDE.md` | Complete deployment instructions |
| `DEPLOYMENT_README.txt` | Quick reference for deployment |
| `BUILD_RELEASE.md` | How to build release package |
| `README_COMMAND_LINE.md` | This file - overview |

---

## ✅ Verification

Before sharing with another team, verify:

1. **UI Mode Still Works:**
   ```bash
   TactorMatching3.exe
   ```
   (Double-click, no arguments)

2. **Command-Line Mode Works:**
   ```bash
   TactorMatching3.exe --direction front --level mid
   ```

3. **Python Integration Works:**
   ```bash
   python tactor_demo.py
   ```

4. **All Required Files Present:**
   - TactorMatching3.exe ✓
   - Newtonsoft.Json.dll ✓
   - Tactor DLLs ✓
   - haptics.config.json ✓
   - tactor_demo.py ✓

---

## 🐛 Troubleshooting

### "exe not found"
Update `TACTOR_EXE_PATH` in `tactor_demo.py` (line 42).

### "DLL not found"
Ensure all DLLs are in same folder as TactorMatching3.exe.

### "No devices found"
- Check hardware connection
- Try mock mode: `"backend": "mock"` in config
- Close TAction Creator if running

### UI doesn't appear
You're probably passing command-line arguments. To show UI:
```bash
TactorMatching3.exe
# NOT: TactorMatching3.exe --direction ...
```

---

## 🎓 Integration Patterns

### Pattern 1: Sensor Integration

```python
class CollisionWarningSystem:
    def __init__(self):
        from tactor_demo import trigger_tactor
        self.trigger = trigger_tactor
    
    def on_sensor_data(self, sensor_data):
        for obstacle in sensor_data['obstacles']:
            direction = obstacle['direction']
            distance = obstacle['distance']
            
            if distance < 5:
                self.trigger(direction, 'near')
            elif distance < 15:
                self.trigger(direction, 'mid')
```

### Pattern 2: Event-Based

```python
import subprocess

def on_collision_risk(event):
    subprocess.run([
        'TactorMatching3.exe',
        '--direction', event.direction,
        '--level', event.urgency
    ])
```

### Pattern 3: Continuous Monitoring

```python
import threading

class TactorController:
    def start_continuous_warning(self, direction, level):
        self.stop_event = threading.Event()
        thread = threading.Thread(
            target=self._continuous_loop,
            args=(direction, level, self.stop_event)
        )
        thread.start()
        return thread
    
    def stop_warning(self):
        self.stop_event.set()
    
    def _continuous_loop(self, direction, level, stop_event):
        from tactor_demo import trigger_tactor
        while not stop_event.is_set():
            trigger_tactor(direction, level)
            stop_event.wait(1)  # 1 sec between repeats
```

---

## 🌟 Features

### What's New
- ✅ Command-line argument support
- ✅ Headless mode (no UI window)
- ✅ Python integration functions
- ✅ Comprehensive demo script
- ✅ Automated packaging scripts
- ✅ Complete documentation

### What's Unchanged
- ✅ UI mode works exactly as before
- ✅ All keyboard shortcuts preserved
- ✅ Tactor hardware integration unchanged
- ✅ CSV logging still works
- ✅ Mock mode still available

---

## 📞 Support

For questions or issues:

1. Check `IMPLEMENTATION_SUMMARY.md` for details on what changed
2. Check `DEPLOYMENT_GUIDE.md` for deployment help
3. Check `BUILD_RELEASE.md` for build instructions
4. Review error messages (they're descriptive!)

---

## 🎉 Success!

You now have a **fully functional command-line tactor control system** that:

✅ Works from Python  
✅ Requires zero code changes to existing functionality  
✅ Supports 12 tactor patterns  
✅ Includes comprehensive demos  
✅ Has complete documentation  
✅ Is ready to share with other teams  

**Your tactors can now be controlled from any Python script!** 🚀

---

**Version:** 1.0  
**Date:** 2025-11-12  
**Status:** Production Ready ✅

