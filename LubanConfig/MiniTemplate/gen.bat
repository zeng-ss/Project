@echo off
set WORKSPACE=..
set LUBAN_DLL=%WORKSPACE%\MiniTemplate\Luban\Luban.dll
set CONF_ROOT=.

rem Excel/WPS creates "~$xxx.xlsx" lock files; Luban would fail reading them.
del /q "%~dp0Datas\~$*" 2>nul

dotnet %LUBAN_DLL% ^
    -t all ^
    -d json ^
    --conf %CONF_ROOT%\luban.conf ^
    -x outputDataDir=../../Assets/StreamingAssets/LubanConfig

if errorlevel 1 (
    echo.
    echo [FAILED] If it says "~$#xxx.xlsx is being used by another process", close Excel/WPS and run again.
)

pause
