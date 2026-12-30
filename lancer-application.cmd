@echo off
chcp 65001 >nul
cd /d "%~dp0"
dotnet run -c Release --project src\Accordeon_Project.App -p:Platform=x64
if errorlevel 1 pause
