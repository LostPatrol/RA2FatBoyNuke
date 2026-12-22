@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not exist ".venv\Scripts\python.exe" python -m venv .venv
if errorlevel 1 goto failed
".venv\Scripts\python.exe" -m pip install --disable-pip-version-check --only-binary=:all: -r requirements.txt
if errorlevel 1 goto failed
".venv\Scripts\python.exe" -B rebuild.py
if errorlevel 1 goto failed
popd
if /i not "%~1"=="--no-pause" pause
exit /b 0
:failed
echo Rebuild failed. Check Python 3.12, Node.js 24 and network access.
popd
if /i not "%~1"=="--no-pause" pause
exit /b 1
