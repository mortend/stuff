@echo off
pushd "%~dp0"

"%PROGRAMFILES(X86)%\MSBuild\14.0\bin\MSBuild" /m /p:Configuration=Release Stuff.sln || goto ERROR
copy /Y Stuff\bin\Release\stuff.exe . || goto ERROR
:: Build .NUPKG (expects to find NuGet in PATH)
:: nuget pack Stuff\Stuff.csproj -Properties Configuration=Release
popd && exit /b 0

:ERROR
popd && pause && exit /b 1
