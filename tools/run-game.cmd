@echo off
rem run-game.cmd - thin wrapper so the documented command works from cmd.exe too.
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run-game.ps1" %*
exit /b %ERRORLEVEL%
