@echo off
chcp 65001 >nul
cd /d "%~dp0"
dotnet run -c Release --project src\Accordeon_Project.Prototype
pause
