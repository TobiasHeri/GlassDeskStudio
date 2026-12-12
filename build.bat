@echo off
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0edition\build.ps1"
exit /b %errorlevel%
