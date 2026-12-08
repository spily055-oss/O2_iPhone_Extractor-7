@echo off
setlocal
cd /d "%~dp0"
dotnet restore
if errorlevel 1 exit /b 1
dotnet publish -c Release -r win-x64 --self-contained true
if errorlevel 1 exit /b 1
echo Publish complete. See bin\Release\net8.0-windows\win-x64\publish
pause
