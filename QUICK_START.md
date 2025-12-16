# 🚀 Quick Start Guide

## For You (The Developer)

### Step 1: Build the Project
```
1. Open TactorMatching3.sln in Visual Studio
2. Change to "Release" mode (top toolbar)
3. Press Ctrl+Shift+B to build
```

### Step 2: Test It Works
```bash
cd TactorMatching3\bin\Release
TactorMatching3.exe --direction front --level mid
```

### Step 3: Create Package for Distribution
```powershell
.\create_deployment_package.ps1
```

### Step 4: Test the Package
```bash
cd TactorMatching3_Package
python tactor_demo.py
```

### Step 5: Share with Your Team
```
Zip the TactorMatching3_Package folder and send it!
```

---

## For Your Team (The Recipients)

### Step 1: Extract Files
```
Extract the ZIP file to any folder
```

### Step 2: Test Connection
```bash
python tactor_demo.py
# Select option 9 (Test Connection)
```

### Step 3: Run Demos
```bash
python tactor_demo.py
# Explore the menu options
```

### Step 4: Integrate into Your Code
```python
from tactor_demo import trigger_tactor

# Use in your code
trigger_tactor('left', 'near')
trigger_tactor('front', 'mid')
```

---

## Command Reference

### All Commands
```bash
# Left direction
TactorMatching3.exe --direction left --level far
TactorMatching3.exe --direction left --level mid
TactorMatching3.exe --direction left --level near

# Right direction
TactorMatching3.exe --direction right --level far
TactorMatching3.exe --direction right --level mid
TactorMatching3.exe --direction right --level near

# Front direction
TactorMatching3.exe --direction front --level far
TactorMatching3.exe --direction front --level mid
TactorMatching3.exe --direction front --level near

# Rear direction
TactorMatching3.exe --direction rear --level far
TactorMatching3.exe --direction rear --level mid
TactorMatching3.exe --direction rear --level near

# With duration (continuous play)
TactorMatching3.exe --direction left --level near --duration 5000
```

### Python Usage
```python
from tactor_demo import trigger_tactor

# Basic
trigger_tactor('left', 'near')

# All directions
trigger_tactor('left', 'far')
trigger_tactor('right', 'mid')
trigger_tactor('front', 'near')
trigger_tactor('rear', 'mid')

# With duration
trigger_tactor('front', 'near', duration_ms=5000)
```

---

## Testing Without Hardware

Edit `haptics.config.json`:
```json
{
  "backend": "mock"
}
```

Now all commands work without physical tactors (visual feedback only).

---

## Need Help?

📖 **Detailed Documentation:**
- `IMPLEMENTATION_SUMMARY.md` - What changed and why
- `DEPLOYMENT_GUIDE.md` - Complete deployment guide
- `README_COMMAND_LINE.md` - Full feature overview

🧪 **Testing:**
- `python tactor_demo.py` - Interactive demos
- `test_all_patterns.bat` - Quick pattern test

---

## That's It! 🎉

You're ready to control tactors from Python! 🚀

