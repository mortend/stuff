@echo off
pushd "%~dp0"

if not defined VSINSTALLDIR call "%VS120COMNTOOLS%\vsvars32.bat"
msbuild /m /p:Configuration=Release Stuff.sln || goto ERROR

cd Stuff\bin\Release
%~dp0Rpx\Rpx stuff.exe Stuff.IfJson.dll /O %~dp0stuff.exe || goto ERROR

popd && exit /b 0

:ERROR
pause
popd && exit /b 1
