# ============================================================================
# TactorMatching3 - Deployment Package Creator
# ============================================================================
# This script automatically creates a deployment package from your Release build
# ============================================================================

Write-Host ""
Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "TactorMatching3 - Deployment Package Creator" -ForegroundColor Cyan
Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host ""

# Configuration
$deployFolder = "TactorMatching3_Package"
$sourceFolder = "TactorMatching3\bin\Release"

# Check if Release folder exists
if (!(Test-Path $sourceFolder)) {
    Write-Host "ERROR: Release folder not found at: $sourceFolder" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please build the project in Release mode first:" -ForegroundColor Yellow
    Write-Host "  1. Open TactorMatching3.sln in Visual Studio" -ForegroundColor Yellow
    Write-Host "  2. Change from 'Debug' to 'Release' at the top" -ForegroundColor Yellow
    Write-Host "  3. Press Ctrl+Shift+B to build" -ForegroundColor Yellow
    Write-Host ""
    pause
    exit 1
}

# Create deployment folder
Write-Host "Creating deployment folder..." -ForegroundColor Green
if (Test-Path $deployFolder) {
    Remove-Item $deployFolder -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $deployFolder | Out-Null

# Copy core files
Write-Host "Copying core files..." -ForegroundColor Green
$coreFiles = @(
    "TactorMatching3.exe",
    "TactorMatching3.exe.config",
    "Newtonsoft.Json.dll"
)

foreach ($file in $coreFiles) {
    $sourcePath = Join-Path $sourceFolder $file
    if (Test-Path $sourcePath) {
        Copy-Item $sourcePath -Destination $deployFolder
        Write-Host "  [OK] $file" -ForegroundColor Gray
    } else {
        Write-Host "  [MISSING] $file" -ForegroundColor Red
    }
}

# Copy tactor DLLs
Write-Host "Copying tactor DLLs..." -ForegroundColor Green
$tactorDlls = @(
    "TactorInterface.dll",
    "TActionManager.dll",
    "eai_common.dll",
    "eai_serial.dll",
    "eai_winusb.dll",
    "eai_winbluetooth.dll",
    "mpusbapi.dll",
    "SiUSBXp.dll"
)

foreach ($dll in $tactorDlls) {
    $sourcePath = Join-Path $sourceFolder $dll
    if (Test-Path $sourcePath) {
        Copy-Item $sourcePath -Destination $deployFolder
        Write-Host "  [OK] $dll" -ForegroundColor Gray
    } else {
        Write-Host "  [MISSING] $dll (may be optional)" -ForegroundColor Yellow
    }
}

# Copy config file
Write-Host "Copying configuration..." -ForegroundColor Green
$configPath = Join-Path $sourceFolder "haptics.config.json"
if (Test-Path $configPath) {
    Copy-Item $configPath -Destination $deployFolder
    Write-Host "  [OK] haptics.config.json" -ForegroundColor Gray
} else {
    # Try project root
    $configPath = "TactorMatching3\haptics.config.json"
    if (Test-Path $configPath) {
        Copy-Item $configPath -Destination $deployFolder
        Write-Host "  [OK] haptics.config.json (from project root)" -ForegroundColor Gray
    } else {
        Write-Host "  [MISSING] haptics.config.json" -ForegroundColor Red
    }
}

# Copy demo files
Write-Host "Copying demo files..." -ForegroundColor Green
$demoFiles = @(
    "tactor_demo.py",
    "DEPLOYMENT_README.txt",
    "test_all_patterns.bat"
)

foreach ($file in $demoFiles) {
    if (Test-Path $file) {
        Copy-Item $file -Destination $deployFolder
        Write-Host "  [OK] $file" -ForegroundColor Gray
    } else {
        Write-Host "  [MISSING] $file" -ForegroundColor Yellow
    }
}

# Copy documentation (optional)
Write-Host "Copying documentation (optional)..." -ForegroundColor Green
$docFiles = @(
    "DEPLOYMENT_GUIDE.md",
    "BUILD_RELEASE.md"
)

foreach ($file in $docFiles) {
    if (Test-Path $file) {
        Copy-Item $file -Destination $deployFolder
        Write-Host "  [OK] $file" -ForegroundColor Gray
    }
}

# Count files
$fileCount = (Get-ChildItem $deployFolder).Count

Write-Host ""
Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "Package Created Successfully!" -ForegroundColor Green
Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Location: $deployFolder" -ForegroundColor Yellow
Write-Host "Files copied: $fileCount" -ForegroundColor Yellow
Write-Host ""

# Verify key files
Write-Host "Verification:" -ForegroundColor Cyan
$requiredFiles = @(
    "TactorMatching3.exe",
    "haptics.config.json",
    "tactor_demo.py"
)

$allPresent = $true
foreach ($file in $requiredFiles) {
    $path = Join-Path $deployFolder $file
    if (Test-Path $path) {
        Write-Host "  [OK] $file" -ForegroundColor Green
    } else {
        Write-Host "  [MISSING] $file - REQUIRED!" -ForegroundColor Red
        $allPresent = $false
    }
}

Write-Host ""

if ($allPresent) {
    Write-Host "All required files present!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "  1. Test the package:" -ForegroundColor White
    Write-Host "     cd $deployFolder" -ForegroundColor Gray
    Write-Host "     python tactor_demo.py" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  2. If tests pass, create a ZIP file" -ForegroundColor White
    Write-Host ""
    Write-Host "  3. Distribute to your team!" -ForegroundColor White
    Write-Host ""
    
    # Offer to create ZIP
    $createZip = Read-Host "Create ZIP file now? (y/n)"
    if ($createZip -eq "y" -or $createZip -eq "Y") {
        $zipName = "$deployFolder.zip"
        if (Test-Path $zipName) {
            Remove-Item $zipName -Force
        }
        Compress-Archive -Path $deployFolder -DestinationPath $zipName
        Write-Host ""
        Write-Host "ZIP created: $zipName" -ForegroundColor Green
        Write-Host "Size: $((Get-Item $zipName).Length / 1MB) MB" -ForegroundColor Gray
    }
} else {
    Write-Host "WARNING: Some required files are missing!" -ForegroundColor Red
    Write-Host "Please check the build output and try again." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host ""

