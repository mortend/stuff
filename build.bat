@echo off
pushd "%~dp0"

if not defined VSINSTALLDIR (
    call "%VS120COMNTOOLS%\vsvars32.bat"
)
msbuild /m /p:Configuration=Release Stuff.sln || goto ERROR
copy /Y Stuff\bin\Release\stuff.exe . || goto ERROR

popd && exit /b 0

:ERROR
pause
popd && exit /b 1
