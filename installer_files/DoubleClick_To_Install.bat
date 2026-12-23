@echo off
title Install FurniFlow v3.0 (NBC 2016 Indian Standard)
echo ===============================================================
echo   Installing FurniFlow v3.0 (NBC 2016) for Rhino Grasshopper
echo ===============================================================
echo.

set "SRC=%~dp0FurniFlow.gha"
set "DEST_DIR=%APPDATA%\Grasshopper\Libraries"
set "DEST=%DEST_DIR%\FurniFlow.gha"
set "OLD=%DEST_DIR%\AutoFurnitureLayout.gha"

if not exist "%SRC%" (
    echo [ERROR] FurniFlow.gha was not found next to this script.
    echo Please make sure you extracted the ZIP folder first!
    pause
    exit /b 1
)

if not exist "%DEST_DIR%" mkdir "%DEST_DIR%"
if exist "%OLD%" del /F /Q "%OLD%" >nul 2>nul

powershell -NoProfile -ExecutionPolicy Bypass -Command "Unblock-File -Path '%SRC%' -ErrorAction SilentlyContinue"
copy /Y "%SRC%" "%DEST%" >nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "Unblock-File -Path '%DEST%' -ErrorAction SilentlyContinue"

echo [SUCCESS] FurniFlow v3.0 (NBC 2016 Edition) installed cleanly!
echo.
echo Next Steps:
echo   1. Close Rhino completely and reopen Rhino + Grasshopper.
echo   2. Double-click the Grasshopper canvas and type: FurniFlow
echo      (Also under top ribbon: Architecture -^> FurniFlow)
echo.
pause
