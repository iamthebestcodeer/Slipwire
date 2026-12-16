@echo off
setlocal
cd /d "%~dp0"
set "game=bin\Release\net11.0\win-x64\publish\Slipwire.exe"
if exist "Slipwire.exe" set "game=Slipwire.exe"
if not exist "%game%" (
    dotnet publish Slipwire.csproj -c Release -r win-x64
    if errorlevel 1 exit /b 1
)
start "" /wait "%game%" %*
exit /b %errorlevel%
