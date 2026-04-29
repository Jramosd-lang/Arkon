param(
    [string]$PackagePath = "",
    [switch]$SkipCertificateInstall
)

$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Resolve-PackagePath {
    param([string]$PathFromParam)

    if (-not [string]::IsNullOrWhiteSpace($PathFromParam)) {
        if (-not (Test-Path -LiteralPath $PathFromParam)) {
            throw "No se encontro el paquete MSIX en: $PathFromParam"
        }
        return (Resolve-Path -LiteralPath $PathFromParam).Path
    }

    $scriptDir = Split-Path -Parent $PSCommandPath
    $package = @(
        Get-ChildItem -Path $scriptDir -Filter *.msix -File -ErrorAction SilentlyContinue
        Get-ChildItem -Path $scriptDir -Filter *.msixbundle -File -ErrorAction SilentlyContinue
        Get-ChildItem -Path $scriptDir -Filter *.msix -File -Recurse -ErrorAction SilentlyContinue
        Get-ChildItem -Path $scriptDir -Filter *.msixbundle -File -Recurse -ErrorAction SilentlyContinue
    ) | Sort-Object LastWriteTime -Descending | Select-Object -First 1

    if (-not $package) {
        throw "No se encontro ningun archivo .msix o .msixbundle en la carpeta del script ni en subcarpetas."
    }

    return $package.FullName
}

function Install-CertificateIfPresent {
    param([string]$PackageFile)

    if ($SkipCertificateInstall) {
        Write-Step "Omitiendo instalacion de certificado (SkipCertificateInstall)."
        return
    }

    $packageDir = Split-Path -Parent $PackageFile
    $cer = Get-ChildItem -Path $packageDir -Filter *.cer -File | Select-Object -First 1

    if (-not $cer) {
        Write-Step "No se encontro .cer. Se asume certificado ya confiable."
        return
    }

    Write-Step "Instalando certificado: $($cer.Name)"
    try {
        Import-Certificate -FilePath $cer.FullName -CertStoreLocation "Cert:\LocalMachine\TrustedPeople" | Out-Null
        Write-Host "Certificado instalado en LocalMachine\\TrustedPeople."
    }
    catch {
        Write-Warning "No fue posible instalar en LocalMachine. Intentando en CurrentUser..."
        Import-Certificate -FilePath $cer.FullName -CertStoreLocation "Cert:\CurrentUser\TrustedPeople" | Out-Null
        Write-Host "Certificado instalado en CurrentUser\\TrustedPeople."
    }
}

function Install-DependenciesIfAny {
    param([string]$PackageFile)

    $packageDir = Split-Path -Parent $PackageFile
    $depsDir = Join-Path $packageDir "Dependencies"

    if (-not (Test-Path -LiteralPath $depsDir)) {
        return
    }

    $depPackages = Get-ChildItem -Path $depsDir -Recurse -Include *.appx,*.msix -File
    foreach ($dep in $depPackages) {
        Write-Step "Instalando dependencia: $($dep.Name)"
        Add-AppxPackage -Path $dep.FullName -ErrorAction Stop | Out-Null
    }
}

try {
    $resolvedPackage = Resolve-PackagePath -PathFromParam $PackagePath
    Write-Step "Paquete detectado: $(Split-Path -Leaf $resolvedPackage)"

    Install-CertificateIfPresent -PackageFile $resolvedPackage
    Install-DependenciesIfAny -PackageFile $resolvedPackage

    Write-Step "Instalando Arkon-ONE..."
    Add-AppxPackage -Path $resolvedPackage -ForceApplicationShutdown -ErrorAction Stop
    Write-Host ""
    Write-Host "Instalacion completada con exito." -ForegroundColor Green
}
catch {
    Write-Host ""
    Write-Host "Error durante la instalacion:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
