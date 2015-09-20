@echo off
pushd "%~dp0"

%SYSTEMROOT%\Microsoft.NET\Framework\v4.0.30319\MSBuild /m /p:Configuration=Release Stuff.sln || goto ERROR
copy /Y Stuff\bin\Release\stuff.exe . || goto ERROR
popd && exit /b 0

:ERROR
popd && pause && exit /b 1
