@echo off
title Install FurniFlow v4.1 Complete Suite
echo ============================================================================
echo   Installing FurniFlow v4.1 Complete Suite for Rhino 8 / Rhino 9 Grasshopper
echo ============================================================================
echo.

:: Check if Rhino is currently running (open Rhino locks .gha files!)
tasklist /FI "IMAGENAME eq Rhino.exe" 2>NUL | find /I /N "Rhino.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo [!] Rhino is currently OPEN! Windows locks plugin files while Rhino is running.
    echo     Please CLOSE Rhino completely right now, then press any key to continue...
    pause
)

set "SRC=%~dp0FurniFlow.gha"
set "DEST_DIR=%APPDATA%\Grasshopper\Libraries"
set "DEST=%DEST_DIR%\FurniFlow.gha"
set "OLD=%DEST_DIR%\AutoFurnitureLayout.gha"

if not exist "%SRC%" (
    echo [ERROR] FurniFlow.gha was not found next to this script.
    echo Please make sure you right-clicked the ZIP and clicked "Extract All" first!
    pause
    exit /b 1
)

if not exist "%DEST_DIR%" mkdir "%DEST_DIR%"
if exist "%OLD%" del /F /Q "%OLD%" >nul 2>nul

powershell -NoProfile -ExecutionPolicy Bypass -Command "Unblock-File -Path '%SRC%' -ErrorAction SilentlyContinue"

copy /Y "%SRC%" "%DEST%"
if errorlevel 1 (
    echo.
    echo [ERROR] Copy FAILED! Rhino or Revit is still holding the old FurniFlow.gha open.
    echo         Close Rhino and Revit completely and double-click this file again.
    pause
    exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -Command "Unblock-File -Path '%DEST%' -ErrorAction SilentlyContinue"

echo.
echo [SUCCESS] FurniFlow v4.1 installed cleanly to:
echo           %DEST%
echo.
echo Open Rhino + Grasshopper and check the top ribbon:
echo    Architecture -^> FurniFlow  (4 components!)
echo.
echo NOTE: If you ever run Rhino 7 or Rhino.Inside.Revit 2024 (.NET Framework 4.8)
echo       and Grasshopper says "Could not load System.Runtime 7.0", simply run
echo       "Install_Net48_For_Revit2024_Or_Rhino7.bat" instead!
echo.
pause
