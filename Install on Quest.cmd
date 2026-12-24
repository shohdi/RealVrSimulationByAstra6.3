@echo off
setlocal
title Vesper Wilds - Install on Quest
set "ADB=C:\Program Files\Unity\Hub\Editor\6000.2.6f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
set "APK=%~dp0Builds\Vesper-Quest3.apk"
if not exist "%ADB%" set "ADB=adb.exe"
if not exist "%APK%" (
  echo Could not find Builds\Vesper-Quest3.apk.
  goto :problem
)
echo Checking for one connected and authorized Quest 3 or 3S...
"%ADB%" shell getprop ro.product.model | "%SystemRoot%\System32\findstr.exe" /X /I /C:"Quest 3" /C:"Quest 3S" >nul
if errorlevel 1 (
  echo Connect one Quest with developer mode enabled via a USB data cable.
  echo Accept the USB debugging prompt in your headset, then try again.
  echo For multiple headsets, see the -Serial option in README.md.
  goto :problem
)
if /i "%~1"=="-CheckOnly" exit /b 0
echo Installing Vesper Wilds...
"%ADB%" install -r "%APK%"
if errorlevel 1 goto :problem
echo Ready. Open Vesper Wilds from Unknown Sources in the headset.
pause
exit /b 0
:problem
if /i not "%~1"=="-CheckOnly" pause
exit /b 1
