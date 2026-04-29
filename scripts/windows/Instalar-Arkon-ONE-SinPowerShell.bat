@echo off
setlocal EnableExtensions EnableDelayedExpansion

set "SCRIPT_DIR=%~dp0"
set "MSIX_FILE="
set "CER_FILE="

for %%F in ("%SCRIPT_DIR%*.msix" "%SCRIPT_DIR%*.msixbundle") do (
  if exist "%%~fF" (
    set "MSIX_FILE=%%~fF"
    goto :found_msix
  )
)

:found_msix
if "%MSIX_FILE%"=="" (
  for /f "delims=" %%F in ('dir /b /s "%SCRIPT_DIR%*.msix" 2^>nul') do (
    set "MSIX_FILE=%%~fF"
    goto :found_msix_recursive
  )
  for /f "delims=" %%F in ('dir /b /s "%SCRIPT_DIR%*.msixbundle" 2^>nul') do (
    set "MSIX_FILE=%%~fF"
    goto :found_msix_recursive
  )
)

:found_msix_recursive
if "%MSIX_FILE%"=="" (
  echo No se encontro ningun .msix o .msixbundle en:
  echo %SCRIPT_DIR%
  pause
  exit /b 1
)

for %%C in ("%SCRIPT_DIR%*.cer") do (
  if exist "%%~fC" (
    set "CER_FILE=%%~fC"
    goto :found_cer
  )
)

:found_cer
if not "%CER_FILE%"=="" (
  echo Instalando certificado: %CER_FILE%
  certutil -addstore TrustedPeople "%CER_FILE%" >nul 2>&1
  if errorlevel 1 (
    echo No se pudo instalar en TrustedPeople (LocalMachine).
    echo Ejecuta este .bat como Administrador o instala el .cer manualmente.
  ) else (
    echo Certificado instalado correctamente.
  )
)

echo.
echo Abriendo instalador de Windows para:
echo %MSIX_FILE%
start "" "%MSIX_FILE%"

if errorlevel 1 (
  echo No se pudo abrir el instalador del paquete.
  pause
  exit /b 1
)

echo.
echo Si no inicia, instala Microsoft App Installer desde Microsoft Store.
pause
exit /b 0
