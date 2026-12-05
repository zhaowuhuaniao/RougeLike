@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0test-checks.ps1" %*
exit /b %ERRORLEVEL%
