@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
set "PY=backend\.venv\Scripts\python.exe"
if exist "%PY%" goto dependencies
py -3 -m venv backend\.venv && goto dependencies
python -m venv backend\.venv && goto dependencies
uv venv --python 3.12 --seed backend\.venv || goto failed
:dependencies
"%PY%" -c "import backend.server" 2>nul || "%PY%" -m pip install -r backend\requirements.txt || goto failed
if not defined GUDU_HOST set "GUDU_HOST=127.0.0.1"
if not defined GUDU_PORT set "GUDU_PORT=8765"
echo Web: http://%GUDU_HOST%:%GUDU_PORT%/
echo API: http://%GUDU_HOST%:%GUDU_PORT%/docs
echo Database: database\gudu.db
echo Press Ctrl+C to stop.
"%PY%" -m backend.server
if not errorlevel 1 exit /b 0
:failed
echo Startup failed. Check Python 3.10+, dependencies and port.
pause
exit /b 1
