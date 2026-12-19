@echo off
rem Builds and runs the automated tests with the C# compiler that ships with Windows.
rem Pass /nopause when running from CI or a script. Exit code 1 means a test failed.
setlocal
cd /d "%~dp0"

set "NOPAUSE="
if /i "%~1"=="/nopause" set "NOPAUSE=1"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find the .NET Framework C# compiler.
  goto :fail
)

if not exist dist\tests mkdir dist\tests

echo Building tests ...
"%CSC%" /nologo /target:exe /langversion:5 /out:dist\tests\PulsePing.Tests.exe ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll ^
  /recurse:tests\*.cs ^
  src\PulsePing\Prober.cs src\PulsePing\StartupHelper.cs src\PulsePing\AppSettings.cs src\PulsePing\TargetPreset.cs src\PulsePing\StatsCalculator.cs ^
  src\PulsePing\CommandLine.cs src\PulsePing\NetAdapter.cs src\PulsePing\Strings.cs src\PulsePing\WifiPower.cs src\PulsePing.Linux\LinuxCli.cs
if errorlevel 1 (
  echo Test build failed - see the errors above.
  goto :fail
)

echo Running tests ...
dist\tests\PulsePing.Tests.exe
if errorlevel 1 (
  echo.
  echo Some tests FAILED.
  goto :fail
)

if not defined NOPAUSE pause
exit /b 0

:fail
if not defined NOPAUSE pause
exit /b 1
