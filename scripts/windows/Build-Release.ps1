param(
    [string]$Configuration = "Release",
    # Versión 4 partes. Si se omite, se lee del Package.appxmanifest.
    [string]$Version = "",
    [string]$OutputDirectory = ""
)

$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$projectPath = Join-Path $repoRoot "Arkon-ONE\GUI.csproj"
$manifestPath = Join-Path $repoRoot "Arkon-ONE\Platforms\Windows\Package.appxmanifest"
$plantillasDir = Join-Path $PSScriptRoot "entrega"
$tfm = "net10.0-windows10.0.19041.0"

if (-not (Test-Path -LiteralPath $projectPath)) {
    throw "No se encontro el proyecto GUI.csproj en: $projectPath"
}

# --- Version ------------------------------------------------------------
if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$manifest = Get-Content -LiteralPath $manifestPath -Raw
    $Version = $manifest.Package.Identity.Version
}
if ($Version -notmatch '^\d+\.\d+\.\d+\.\d+$') {
    "La version debe tener 4 partes (ej: 1.2.0.0). Recibido: $Version" | Write-Error; exit 1
}
$versionCorta = ($Version -split '\.')[0..2] -join '.'

Write-Step "Empaquetando Arkon-ONE $Version (configuracion $Configuration)..."

# --- Publish MSIX -------------------------------------------------------
$publishArgs = @(
    "publish",
    "`"$projectPath`"",
    "-f", $tfm,
    "-p:TargetFramework=$tfm",
    "-c", $Configuration,
    "-p:GenerateAppxPackageOnBuild=true",
    "-p:AppxBundle=Never",
    "-p:UapAppxPackageBuildMode=SideloadOnly"
)
& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish fallo con codigo $LASTEXITCODE."
}

# --- Localizar paquete generado ----------------------------------------
$paquete = Get-ChildItem -Path (Join-Path $repoRoot "Arkon-ONE\bin\$Configuration") -Recurse -Include *.msix -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -like "GUI_$versionCorta.*" } |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $paquete) {
    throw "No se encontro el paquete GUI_$versionCorta.*.msix bajo Arkon-ONE\bin\$Configuration."
}
$carpetaPaquete = Split-Path -Parent $paquete.FullName

$certificado = Get-ChildItem -Path $carpetaPaquete -Filter "*.cer" -File -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $certificado) {
    throw "No se encontro el .cer del paquete en $carpetaPaquete."
}

$depsX64 = Join-Path $carpetaPaquete "Dependencies\x64"
if (-not (Test-Path $depsX64)) {
    throw "No se encontro la carpeta de dependencias: $depsX64"
}

# --- Armar carpeta de entrega ------------------------------------------
$destino = if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    Join-Path $repoRoot "artifacts\entrega-$versionCorta"
} else {
    [System.IO.Path]::GetFullPath((Join-Path $repoRoot $OutputDirectory))
}

if (Test-Path $destino) {
    Remove-Item -LiteralPath $destino -Recurse -Force
}
New-Item -ItemType Directory -Path (Join-Path $destino "App\Dependencies\x64") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $destino "Certificado") -Force | Out-Null

Write-Step "Copiando paquete, certificado y dependencias..."
Copy-Item -Path $paquete.FullName -Destination (Join-Path $destino "App\$($paquete.Name)") -Force
Copy-Item -Path $certificado.FullName -Destination (Join-Path $destino "Certificado\ArkonONE.cer") -Force
Copy-Item -Path (Join-Path $depsX64 "*.msix") -Destination (Join-Path $destino "App\Dependencies\x64") -Force -Recurse

Write-Step "Generando instalador y LEEME..."
$instalador = Join-Path $plantillasDir "Instalar.ps1"
$leeme = Join-Path $plantillasDir "LEEME.txt"
if (-not (Test-Path $instalador)) { throw "No se encontro $instalador" }
if (-not (Test-Path $leeme)) { throw "No se encontro $leeme" }

Copy-Item -Path $instalador -Destination (Join-Path $destino "Instalar.ps1") -Force

$contenidoLeeme = Get-Content -LiteralPath $leeme -Raw
$contenidoLeeme = $contenidoLeeme.Replace("{{VERSION}}", $versionCorta).Replace("{{MSIX}}", $paquete.Name)
Set-Content -LiteralPath (Join-Path $destino "LEEME.txt") -Value $contenidoLeeme -Encoding UTF8

Write-Host ""
Write-Host "Entrega generada: $destino" -ForegroundColor Green
Get-ChildItem -Path $destino -Recurse -File | ForEach-Object {
    Write-Host ("  {0}  ({1})" -f $_.FullName.Replace("$destino\", ""), [math]::Round($_.Length / 1KB, 1))
}
Write-Host ""
Write-Host "Siguiente paso en equipo destino: ejecutar Instalar.ps1 (clic derecho -> Ejecutar con PowerShell)." -ForegroundColor Yellow
