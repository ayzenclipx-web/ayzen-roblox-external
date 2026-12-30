@echo off
setlocal
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERREUR] csc.exe introuvable : %CSC%
  exit /b 1
)
"%CSC%" /nologo /optimize+ /codepage:65001 /platform:x64 /target:winexe ^
  /out:"%~dp0AyzenExternal.exe" ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  "%~dp0Program.cs" "%~dp0Core.cs" "%~dp0Lang.cs" "%~dp0BulletCurve.cs" "%~dp0MemoryEsp.cs" "%~dp0FlyController.cs" "%~dp0Engine.cs" "%~dp0Ui.cs" "%~dp0DropDown.cs" "%~dp0HudForm.cs" "%~dp0EspSelectForm.cs" "%~dp0MainForm.cs" "%~dp0MainForm.Ui.cs"
if errorlevel 1 (
  echo [ERREUR] compilation echouee
  exit /b 1
)
echo OK : %~dp0AyzenExternal.exe
