@echo off
rem Build WatheqScanner.exe into dist\  (the .NET SDK is needed on the build machine only;
rem the office PC runs the .exe on the .NET Framework 4.8 that comes with Windows 10/11).
setlocal
cd /d "%~dp0"
dotnet build WatheqScanner.csproj -c Release -o dist -nologo -v minimal || exit /b 1
echo.
echo Built: %~dp0dist\WatheqScanner.exe
