@echo off
rem Uruchamia build-dotnet.ps1 (dziala po dwukliku, omija ograniczenia ExecutionPolicy).
rem Przyklad: build-dotnet.cmd -Mode selfcontained
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-dotnet.ps1" %*
if errorlevel 1 pause
