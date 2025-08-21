@echo off
echo 正在发布麻将对决记录复盘程序...
echo.

echo 清理之前的发布文件...
if exist "publish" rmdir /s /q "publish"

echo 发布程序...
dotnet publish -c Release -r win-x64 --self-contained false -o publish

echo.
echo 发布完成！可执行文件位于 publish 文件夹中
echo 请确保目标机器已安装 .NET 6.0 Runtime
echo.
pause
