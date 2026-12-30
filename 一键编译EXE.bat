@echo off
chcp 65001 >nul
title Build EXE
cd /d "%~dp0"

echo ==================================================
echo   Building single-file EXE
echo ==================================================
echo.

set "CSC="
for %%F in (
  "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
  "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
  "%WINDIR%\Microsoft.NET\Framework64\v3.5\csc.exe"
  "%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe"
  "%WINDIR%\Microsoft.NET\Framework64\v2.0.50727\csc.exe"
  "%WINDIR%\Microsoft.NET\Framework\v2.0.50727\csc.exe"
) do if exist %%F if not defined CSC set "CSC=%%~F"

if not defined CSC (
  echo [ERROR] Compiler not found. Looked in:
  echo   %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\
  echo   %WINDIR%\Microsoft.NET\Framework\v4.0.30319\
  echo.
  echo If none exist, enable .NET Framework in Windows Features:
  echo   Settings ^> Apps ^> Optional features ^> More Windows features
  echo   tick ".NET Framework 3.5" and "4.8 Advanced Services", OK, reboot.
  echo.
  pause
  exit /b 1
)

echo Compiler: %CSC%
echo.

echo [1/2] Embedding UI...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
  echo [ERROR] Failed to embed UI.
  pause
  exit /b 1
)
if not exist "_generated.cs" (
  echo [ERROR] _generated.cs not created.
  pause
  exit /b 1
)

echo [2/2] Compiling EXE...
set "ICON_OPT="
if exist "app.ico" set "ICON_OPT=/win32icon:app.ico"
"%CSC%" /nologo /target:winexe /out:"AutoShutdown.exe" %ICON_OPT% /reference:System.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:Microsoft.CSharp.dll _generated.cs

if errorlevel 1 (
  echo.
  echo [ERROR] Compile failed. Send the red text above to the assistant.
  del _generated.cs >nul 2>&1
  pause
  exit /b 1
)

del _generated.cs >nul 2>&1

echo.
echo ==================================================
echo   DONE : AutoShutdown.exe
echo   Single-file portable app. Copy it anywhere.
echo ==================================================
echo.
pause
