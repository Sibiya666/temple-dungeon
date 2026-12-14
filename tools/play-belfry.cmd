@echo off
setlocal
set "ENGINE=%GODOT_BIN%"
if not defined ENGINE set "ENGINE=%USERPROFILE%\Tools\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
if not exist "%ENGINE%" (
    echo Set GODOT_BIN to your Godot .NET executable.
    pause
    exit /b 2
)
pushd "%~dp0.."
dotnet build game --no-restore
if errorlevel 1 (
    popd
    pause
    exit /b 1
)
"%ENGINE%" --path game -- --belfry
popd
