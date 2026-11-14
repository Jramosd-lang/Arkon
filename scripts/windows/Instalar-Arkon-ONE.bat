@echo off
setlocal EnableExtensions
set "SCRIPT_DIR=%~dp0"
set "PACKAGE_PATH="
set "PS_SCRIPT=%SCRIPT_DIR%Install-Arkon-ONE.ps1"

echo Carpeta del instalador: "%SCRIPT_DIR%"
echo.

if not exist "%PS_SCRIPT%" (
  echo No se encontro el script:
  echo "%PS_SCRIPT%"
  pause
  exit /b 1
)

for %%F in ("%SCRIPT_DIR%*.msix") do (
  if exist "%%~fF" (
    set "PACKAGE_PATH=%%~fF"
    goto :run
  )
)

for %%F in ("%SCRIPT_DIR%*.msixbundle") do (
  if exist "%%~fF" (
    set "PACKAGE_PATH=%%~fF"
    goto :run
  )
)

for /f "delims=" %%F in ('dir /b /s "%SCRIPT_DIR%*.msix" 2^>nul') do (
  set "PACKAGE_PATH=%%~fF"
  goto :run
)

for /f "delims=" %%F in ('dir /b /s "%SCRIPT_DIR%*.msixbundle" 2^>nul') do (
  set "PACKAGE_PATH=%%~fF"
  goto :run
)

:run
if not "%PACKAGE_PATH%"=="" (
  echo Paquete detectado:
  echo "%PACKAGE_PATH%"
  echo.
  powershell -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%" -PackagePath "%PACKAGE_PATH%"
) else (
  echo No se detecto paquete automaticamente. Ejecutando busqueda interna en PowerShell...
  echo.
  powershell -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%"
)
set EXIT_CODE=%ERRORLEVEL%
if %EXIT_CODE% neq 0 (
  echo.
  echo La instalacion fallo con codigo %EXIT_CODE%.
  pause
  exit /b %EXIT_CODE%
)
echo.
echo Proceso finalizado.
pause
