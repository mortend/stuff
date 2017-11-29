@echo off
pushd "%~dp0"

"%PROGRAMFILES(X86)%\MSBuild\14.0\bin\MSBuild" /m /p:Configuration=Release /v:minimal stuff.sln || goto ERROR
stuff sln || goto ERROR

:: Build .NUPKG (expects to find NuGet in PATH)
:: nuget pack src\Stuff.csproj -Properties Configuration=Release
popd && exit /b 0

:ERROR
popd && pause && exit /b 1
