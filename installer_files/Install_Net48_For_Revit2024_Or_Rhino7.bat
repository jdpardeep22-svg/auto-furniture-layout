@echo off
title Install FurniFlow v4.1 (Net48 Compatibility Mode for Rhino 7 / Revit 2024)
echo ============================================================================
echo   Installing FurniFlow v4.1 (.NET Framework 4.8 Compatibility Build)
echo ============================================================================
echo.

tasklist /FI "IMAGENAME eq Rhino.exe" 2>NUL | find /I /N "Rhino.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo [!] Please CLOSE Rhino / Revit completely first, then press any key...
    pause
)

set "SRC=%~dp0Compatibility_Net48\FurniFlow.gha"
set "DEST_DIR=%APPDATA%\Grasshopper\Libraries"
set "DEST=%DEST_DIR%\FurniFlow.gha"
set "OLD=%DEST_DIR%\AutoFurnitureLayout.gha"

if not exist "%SRC%" (
    echo [ERROR] Compatibility_Net48\FurniFlow.gha not found. Extract the entire ZIP first!
    pause
    exit /b 1
)

if not exist "%DEST_DIR%" mkdir "%DEST_DIR%"
if exist "%OLD%" del /F /Q "%OLD%" >nul 2>nul

powershell -NoProfile -ExecutionPolicy Bypass -Command "Unblock-File -Path '%SRC%' -ErrorAction SilentlyContinue"

copy /Y "%SRC%" "%DEST%"
if errorlevel 1 (
    echo [ERROR] Copy FAILED! Close Rhino and Revit completely and try again.
    pause
    exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -Command "Unblock-File -Path '%DEST%' -ErrorAction SilentlyContinue"

echo.
echo [SUCCESS] FurniFlow v4.1 (Net48 Build) installed cleanly!
echo Restart Rhino / Revit and check: Architecture -^> FurniFlow
echo.
pause
