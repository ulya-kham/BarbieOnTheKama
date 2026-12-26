@echo off
setlocal
cd /d "%~dp0"
if defined ConnectionStrings__Game goto run
if not exist ".local\data\PG_VERSION" goto setup
set "PGCTL=%ProgramFiles%\PostgreSQL\18\bin\pg_ctl.exe"
if not exist "%PGCTL%" goto setup
"%PGCTL%" status -D ".local\data" >nul 2>&1
if not errorlevel 1 goto run
"%PGCTL%" start -D ".local\data" -l "%CD%\.local\log" -o "-h 127.0.0.1 -p 55438" -w
if errorlevel 1 goto fail
:run
echo Open http://127.0.0.1:5127 after "Now listening on". Press Ctrl+C to stop.
dotnet run --project Kama.Web -c Release --no-launch-profile -- --urls http://127.0.0.1:5127
if errorlevel 1 goto fail
exit /b 0
:setup
echo Set up PostgreSQL first. See README.md and Documentation/Launch.md.
:fail
pause
exit /b 1
