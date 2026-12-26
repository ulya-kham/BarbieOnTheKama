@echo off
setlocal
cd /d "%~dp0"
if not exist ".local\data\PG_VERSION" exit /b 1
"%ProgramFiles%\PostgreSQL\18\bin\pg_ctl.exe" stop -D ".local\data" -w
if errorlevel 1 pause
