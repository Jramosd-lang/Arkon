# ============================================================
#  Instalador de Arkon ONE
#  Clic derecho -> "Ejecutar con PowerShell" (se eleva solo)
#
#  Al terminar pregunta si existe una base de datos previa
#  (instalacion anterior, respaldo o archivo .db) y la copia
#  a la carpeta de datos de la aplicacion.
# ============================================================
param(
    # Omite la pregunta de base de datos (instalacion silenciosa).
    [switch]$SinBaseDeDatos
)

# Auto-elevación: si no es administrador, se relanza con UAC
$identidad = [Security.Principal.WindowsIdentity]::GetCurrent()
$esAdmin = (New-Object Security.Principal.WindowsPrincipal($identidad)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $esAdmin) {
    Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" $(if ($SinBaseDeDatos) { '-SinBaseDeDatos' })" -Verb RunAs
    exit
}

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$NombrePaquete = "co.com.david.arkone"   # Identity Name del Package.appxmanifest

function Pausar-Salida {
    Read-Host "Presiona Enter para salir"
    exit 1
}

Write-Host ""
Write-Host "=== Arkon ONE - Instalador ===" -ForegroundColor Green
Write-Host ""

# 0) Arquitectura
$arq = if ([Environment]::Is64BitOperatingSystem) { "x64" } else { "x86" }
if ($arq -ne "x64") {
    Write-Host "ERROR: esta versión requiere Windows de 64 bits." -ForegroundColor Red
    Pausar-Salida
}

# 1) Certificado -> Personas de confianza (equipo local)
Write-Host "[1/4] Instalando certificado de confianza..." -ForegroundColor Cyan
$cer = Join-Path $root "Certificado\ArkonONE.cer"
if (-not (Test-Path $cer)) { Write-Host "ERROR: no se encontró $cer" -ForegroundColor Red; Pausar-Salida }
Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
Write-Host "      Certificado instalado." -ForegroundColor Green

# 2) Dependencias (Windows App Runtime) - silencioso, tolera ya instaladas
Write-Host "[2/4] Instalando componentes de Windows..." -ForegroundColor Cyan
$deps = Get-ChildItem (Join-Path $root "App\Dependencies\$arq") -Filter *.msix -ErrorAction SilentlyContinue
foreach ($d in $deps) {
    try {
        Add-AppxPackage -Path $d.FullName -ErrorAction Stop
        Write-Host "      $($d.Name) instalado." -ForegroundColor Green
    } catch {
        # ya instalado con otra firma/versión: no es bloqueante
        Write-Host "      $($d.Name): se omite ($($_.Exception.Message.Split([char]10)[0]))" -ForegroundColor DarkYellow
    }
}

# 3) La aplicación
Write-Host "[3/4] Instalando Arkon ONE..." -ForegroundColor Cyan
$msix = Get-ChildItem (Join-Path $root "App") -Filter *.msix -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $msix) { Write-Host "ERROR: no se encontró ningún .msix en $root\App" -ForegroundColor Red; Pausar-Salida }
try {
    Add-AppxPackage -Path $msix.FullName -ErrorAction Stop
    Write-Host "      Arkon ONE instalado correctamente." -ForegroundColor Green
} catch {
    Write-Host "ERROR instalando la aplicación: $($_.Exception.Message)" -ForegroundColor Red
    Pausar-Salida
}

# ------------------------------------------------------------
# 4) Base de datos: ¿hay una instancia existente que usar?
# ------------------------------------------------------------
function Obtener-DirDatos {
    $paquete = Get-AppxPackage -Name $NombrePaquete -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $paquete) { return $null }
    return (Join-Path $env:LOCALAPPDATA "Packages\$($paquete.PackageFamilyName)\LocalState")
}

function Test-EsSqlite {
    param([string]$Ruta)
    try {
        $fs = [System.IO.File]::OpenRead($Ruta)
        try {
            if ($fs.Length -lt 100) { return $false }
            $buf = New-Object byte[] 16
            [void]$fs.Read($buf, 0, 16)
            return ([System.Text.Encoding]::ASCII.GetString($buf)) -eq "SQLite format 3`0"
        } finally { $fs.Dispose() }
    } catch { return $false }
}

function Obtener-Candidatas {
    param([string]$DirDatos)
    $lista = @()
    $vistas = @{}

    # a) base de una instalación anterior de Arkon en este equipo
    if ($DirDatos) {
        $actual = Join-Path $DirDatos "arkon_one.db"
        if ((Test-Path $actual) -and -not $vistas.ContainsKey($actual)) {
            $vistas[$actual] = $true
            $lista += [pscustomobject]@{ Ruta = $actual; Origen = "Instalación anterior en este equipo" }
        }
    }

    # b) archivos .db junto al instalador (USB, respaldo copiado a la carpeta)
    $enCarpeta = Get-ChildItem -Path $root -Filter *.db -File -Recurse -ErrorAction SilentlyContinue
    foreach ($f in $enCarpeta) {
        if (-not $vistas.ContainsKey($f.FullName)) {
            $vistas[$f.FullName] = $true
            $lista += [pscustomobject]@{ Ruta = $f.FullName; Origen = "Archivo junto al instalador" }
        }
    }
    return $lista
}

function Copiar-BaseDatos {
    param([string]$Fuente, [string]$DirDatos)

    $destino = Join-Path $DirDatos "arkon_one.db"

    if ([string]::Equals([System.IO.Path]::GetFullPath($Fuente), [System.IO.Path]::GetFullPath($destino), [System.StringComparison]::OrdinalIgnoreCase)) {
        Write-Host "      Se conserva la base instalada (no hay nada que copiar)." -ForegroundColor Green
        return
    }

    if (-not (Test-EsSqlite $Fuente)) {
        throw "'$([System.IO.Path]::GetFileName($Fuente))' no parece ser una base de datos SQLite válida."
    }

    if (-not (Test-Path $DirDatos)) { New-Item -ItemType Directory -Path $DirDatos -Force | Out-Null }

    # Si ya había datos, se respalda antes de reemplazarlos
    if (Test-Path $destino) {
        $respaldoDir = Join-Path $DirDatos "backups_instalacion"
        New-Item -ItemType Directory -Path $respaldoDir -Force | Out-Null
        $respaldo = Join-Path $respaldoDir "arkon_antes_de_instalar_$(Get-Date -Format yyyyMMdd_HHmmss).db"
        Copy-Item -Path $destino -Destination $respaldo -Force
        Remove-Item -Path $destino -Force
        Write-Host "      Datos existentes respaldados en: $respaldo" -ForegroundColor DarkYellow
    }

    Copy-Item -Path $Fuente -Destination $destino -Force

    # Transacciones pendientes del modo WAL (si las hay, viajan junto al .db)
    foreach ($sufijo in @("-wal", "-shm")) {
        if (Test-Path "$Fuente$sufijo") {
            Copy-Item -Path "$Fuente$sufijo" -Destination "$destino$sufijo" -Force
        }
    }

    $tam = (Get-Item $destino).Length
    $tamTxt = if ($tam -ge 1KB) { "$([math]::Round($tam / 1KB, 1)) KB" } else { "$tam bytes" }
    Write-Host "      Base de datos lista ($tamTxt)." -ForegroundColor Green
}

Write-Host "[4/4] Base de datos..." -ForegroundColor Cyan
try {
    if ($SinBaseDeDatos) {
        Write-Host "      Omitida (-SinBaseDeDatos)." -ForegroundColor DarkYellow
    } else {
        $dirDatos = Obtener-DirDatos
        if (-not $dirDatos) {
            Write-Host "      No se encontró la aplicación instalada; se omite el paso." -ForegroundColor DarkYellow
        } else {
            $enUso = Get-Process -Name "GUI", "Arkon-ONE" -ErrorAction SilentlyContinue
            if ($enUso) {
                Write-Host "      Arkon ONE está abierto. Ciérralo para poder usar otra base de datos." -ForegroundColor DarkYellow
            } else {
                Write-Host ""
                Write-Host "      ¿Hay una base de datos de Arkon que quieras usar?" -ForegroundColor Yellow
                Write-Host "      (instalación anterior, respaldo o archivo .db que tengas)" -ForegroundColor Yellow
                Write-Host ""

                $candidatas = @(Obtener-Candidatas -DirDatos $dirDatos)
                $indice = 1
                foreach ($c in $candidatas) {
                    $info = Get-Item $c.Ruta
                    Write-Host ("      [{0}] {1}  ({2}, {3})" -f $indice, $c.Ruta, $c.Origen, $info.LastWriteTime.ToString("dd/MM/yyyy"))
                    $indice++
                }
                if ($candidatas.Count -gt 0) { Write-Host "" }

                $respuesta = Read-Host "      Número de la base a usar, ruta de un archivo .db, o Enter para continuar con una base nueva"

                $fuente = $null
                if (-not [string]::IsNullOrWhiteSpace($respuesta)) {
                    $esNumero = $false
                    $num = 0
                    if ([int]::TryParse($respuesta, [ref]$num)) { $esNumero = $true }

                    if ($esNumero -and $num -ge 1 -and $num -le $candidatas.Count) {
                        $fuente = $candidatas[$num - 1].Ruta
                    } else {
                        $rutaLimpia = $respuesta.Trim('"')
                        if (Test-Path -LiteralPath $rutaLimpia -PathType Leaf) {
                            $fuente = (Resolve-Path -LiteralPath $rutaLimpia).Path
                        } else {
                            Write-Host "      No se encontró '$respuesta'." -ForegroundColor Red
                        }
                    }
                }

                if ($fuente) {
                    Copiar-BaseDatos -Fuente $fuente -DirDatos $dirDatos
                } elseif ($candidatas.Count -gt 0) {
                    Write-Host "      Se continuará con una base de datos nueva." -ForegroundColor DarkYellow
                } else {
                    Write-Host "      No se detectó ninguna base previa. Arkon creará una nueva." -ForegroundColor DarkYellow
                }
            }
        }
    }
} catch {
    Write-Host "      No fue posible preparar la base de datos: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "      La instalación NO se revierte; puedes copiar el .db a mano en:" -ForegroundColor Red
    Write-Host "      $dirDatos" -ForegroundColor Red
}

Write-Host ""
Write-Host "=== INSTALACIÓN COMPLETADA ===" -ForegroundColor Green
Write-Host "Busca 'Arkon-ONE' en el menú de inicio." -ForegroundColor Green
Read-Host "Presiona Enter para cerrar"
