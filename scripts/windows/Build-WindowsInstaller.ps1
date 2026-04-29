param(
    [string]$Configuration = "Release",
    [string]$RuntimeIdentifier = "",
    [string]$OutputDirectory = ".\artifacts\windows-installer"
)

$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$projectPath = Join-Path $repoRoot "Arkon-ONE\GUI.csproj"
$publishRoot = (Resolve-Path $repoRoot).Path
$targetDir = Join-Path $publishRoot $OutputDirectory
$targetDir = [System.IO.Path]::GetFullPath($targetDir)
$appxPackageDir = $targetDir.TrimEnd('\') + "\"

if (-not (Test-Path -LiteralPath $projectPath)) {
    throw "No se encontro el proyecto GUI.csproj en: $projectPath"
}

if (-not (Test-Path -LiteralPath $targetDir)) {
    New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
}

if ([string]::IsNullOrWhiteSpace($RuntimeIdentifier)) {
    Write-Step "Generando paquete MSIX para Windows (RID por defecto del proyecto)..."
}
else {
    Write-Step "Generando paquete MSIX para Windows ($RuntimeIdentifier)..."
}

$publishCommand = @(
    "publish",
    "`"$projectPath`"",
    "-f", "net10.0-windows10.0.19041.0",
    "-p:TargetFramework=net10.0-windows10.0.19041.0",
    "-c", $Configuration,
    "-p:GenerateAppxPackageOnBuild=true",
    "-p:AppxBundle=Never",
    "-p:UapAppxPackageBuildMode=SideloadOnly",
    "-p:AppxPackageDir=$appxPackageDir"
)

if (-not [string]::IsNullOrWhiteSpace($RuntimeIdentifier)) {
    $publishCommand += "-p:RuntimeIdentifier=$RuntimeIdentifier"
}

& dotnet @publishCommand

$package = Get-ChildItem -Path $targetDir -Recurse -Include *.msix,*.msixbundle -File |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $package) {
    throw "No se pudo encontrar el paquete generado en $targetDir."
}

Write-Step "Copiando lanzador de instalacion al directorio de salida..."
$packageFolder = Split-Path -Parent $package.FullName
Copy-Item -Path (Join-Path $PSScriptRoot "Install-Arkon-ONE.ps1") -Destination $packageFolder -Force
Copy-Item -Path (Join-Path $PSScriptRoot "Instalar-Arkon-ONE.bat") -Destination $packageFolder -Force
Copy-Item -Path (Join-Path $PSScriptRoot "Instalar-Arkon-ONE-SinPowerShell.bat") -Destination $packageFolder -Force

Write-Host ""
Write-Host "Paquete generado: $($package.FullName)" -ForegroundColor Green
Write-Host "Lanzador creado en: $packageFolder" -ForegroundColor Green
Write-Host ""
Write-Host "Siguiente paso en equipo destino:" -ForegroundColor Yellow
Write-Host "1) Copiar carpeta completa de salida."
Write-Host "2) Ejecutar Instalar-Arkon-ONE.bat (PowerShell) o Instalar-Arkon-ONE-SinPowerShell.bat."
