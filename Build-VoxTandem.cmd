@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Windows .NET Framework 4.8 is required to compile VoxTandem.
  exit /b 1
)
if not exist out mkdir out
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32manifest:src\Sayline.manifest /win32icon:src\Sayline.ico /out:out\VoxTandem.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Speech.dll /reference:UIAutomationClient.dll /reference:UIAutomationTypes.dll /reference:WindowsBase.dll src\BrowserGame.cs src\Planner.cs src\LocalNotes.cs src\Desktop.cs src\AssemblyInfo.cs src\LocalSpeech.cs src\VoiceWave.cs src\VoiceBar.cs src\VoiceSettings.cs src\VoicePreferences.cs src\CalculatorPlan.cs src\CalculatorSurface.cs
exit /b %ERRORLEVEL%
