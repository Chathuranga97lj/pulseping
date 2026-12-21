@echo off
rem Builds dist\PulsePing-<version>-setup.exe, the per-user installer, with Inno Setup 6.3+.
rem Runs build.bat first. If Inno Setup isn't installed, it says so and exits 0 without an
rem installer, so the portable dist\PulsePing.exe is still built.
rem Signs the exe, setup and uninstaller only when signing secrets are set (docs/signing.md).
rem Pass /nopause when running from CI or a script. Set ISCC=<path to ISCC.exe> to pick one.
setlocal
cd /d "%~dp0"

set "NOPAUSE="
if /i "%~1"=="/nopause" set "NOPAUSE=1"

call "%~dp0build.bat" /nopause
if errorlevel 1 goto :fail

if defined ISCC if not exist "%ISCC%" set "ISCC="
if not defined ISCC for %%I in (ISCC.exe) do if not "%%~$PATH:I"=="" set "ISCC=%%~$PATH:I"
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC (
  echo.
  echo Inno Setup 6 not found - skipping the installer. dist\PulsePing.exe was built.
  echo To build the installer, install Inno Setup 6.3 or later from https://jrsoftware.org/isdl.php
  echo or set ISCC to the path of ISCC.exe.
  if not defined NOPAUSE pause
  exit /b 0
)

set "PS=%WINDIR%\System32\WindowsPowerShell\v1.0\powershell.exe"
set "SIGN=none"
for /f "usebackq delims=" %%M in (`"%PS%" -NoProfile -ExecutionPolicy Bypass -File installer\sign.ps1 -Check`) do set "SIGN=%%M"

if /i "%SIGN%"=="none" (
  echo Code signing skipped: no signing secrets are set ^(see docs\signing.md^).
  echo Building the installer with "%ISCC%" ...
  "%ISCC%" /Q installer\PulsePing.iss
) else (
  echo Signing dist\PulsePing.exe ^(%SIGN%^) ...
  "%PS%" -NoProfile -ExecutionPolicy Bypass -File installer\sign.ps1 dist\PulsePing.exe
  if errorlevel 1 goto :fail
  echo Building and signing the installer with "%ISCC%" ...
  "%ISCC%" /Q /DSign "/Spulseping=$q%PS%$q -NoProfile -ExecutionPolicy Bypass -File $q%~dp0installer\sign.ps1$q $f" installer\PulsePing.iss
)
if errorlevel 1 (
  echo.
  echo Installer build failed - see the errors above.
  goto :fail
)

echo.
for %%F in (dist\PulsePing-*-setup.exe) do echo Done: %%~fF
if not defined NOPAUSE pause
exit /b 0

:fail
if not defined NOPAUSE pause
exit /b 1
