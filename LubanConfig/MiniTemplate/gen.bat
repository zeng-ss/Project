@echo off
set WORKSPACE=..
set LUBAN_DLL=%WORKSPACE%\MiniTemplate\Luban\Luban.dll
set CONF_ROOT=.

rem Excel/WPS 打开表时会生成 ~$#xxx.xlsx 临时文件，Luban 扫到会报"文件被占用"，先清一遍
del /q "%~dp0Datas\~$*" 2>nul

dotnet %LUBAN_DLL% ^
    -t all ^
    -d json ^
    --conf %CONF_ROOT%\luban.conf ^
    -x outputDataDir=../../Assets/StreamingAssets/LubanConfig

if errorlevel 1 (
    echo.
    echo [失败] 如果提示 "~$#xxx.xlsx is being used by another process"，请先关闭 Excel/WPS 再重跑。
)

pause
