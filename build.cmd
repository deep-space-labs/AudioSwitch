@echo off
rem Builds dist\AudioSwitch.exe and dist\AudioSwitch-Setup.exe with the C# compiler
rem that ships with Windows (.NET Framework 4.x). No SDK needed.
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "ROOT=%~dp0"
if not exist "%ROOT%dist" mkdir "%ROOT%dist"

"%CSC%" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:"%ROOT%res\app.ico" ^
  /out:"%ROOT%dist\AudioSwitch.exe" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "%ROOT%src\*.cs" || exit /b 1

"%CSC%" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:"%ROOT%res\app.ico" ^
  /out:"%ROOT%dist\AudioSwitch-Setup.exe" /r:System.dll /r:System.Core.dll /r:Microsoft.CSharp.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:"%ROOT%dist\AudioSwitch.exe",AudioSwitch.exe ^
  "%ROOT%setup\Setup.cs" "%ROOT%src\Lang.cs" || exit /b 1

echo Built dist\AudioSwitch.exe and dist\AudioSwitch-Setup.exe
