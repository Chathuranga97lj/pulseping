@echo off
rem Builds dist\PulsePing.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
rem Nothing to install. Pass /nopause when running from CI or a script.
setlocal
cd /d "%~dp0"

set "NOPAUSE="
if /i "%~1"=="/nopause" set "NOPAUSE=1"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find the .NET Framework C# compiler.
  echo It normally ships with Windows 10 and 11. Install .NET Framework 4.8 and try again.
  goto :fail
)

if not exist dist mkdir dist

echo Building dist\PulsePing.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /langversion:5 ^
  /out:dist\PulsePing.exe ^
  /win32icon:src\PulsePing\Resources\app.ico ^
  /win32manifest:src\PulsePing\app.manifest ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll ^
  /recurse:src\PulsePing\*.cs
if errorlevel 1 (
  echo.
  echo Build failed - see the errors above.
  goto :fail
)

echo.
echo Done: %~dp0dist\PulsePing.exe
if not defined NOPAUSE pause
exit /b 0

:fail
if not defined NOPAUSE pause
exit /b 1
