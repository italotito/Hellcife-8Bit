<#
.SYNOPSIS
    Pipeline de build e exportação Release (Windows x86_64) do Hellcife 8-Bit: Mangue Invertido (3D HD-2D).
.DESCRIPTION
    1. Compila HellcifeBit.Core e HellcifeBit.Client3D em modo Release.
    2. Publica o servidor multiplayer HellcifeBit.Server em Release\Server\.
    3. Exporta o cliente Godot 4 (.NET) via CLI para Release\Client\Hellcife8Bit_3D.exe.
    4. Gera os launchers Release\Jogar_Hellcife_3D.bat e Release\Iniciar_Servidor_Multiplayer.bat.
.EXAMPLE
    .\build_release.ps1 -GodotExe "C:\Godot\Godot_v4.8-stable_mono_win64.exe"
#>
param(
    [string]$GodotExe = "",
    [string]$DotnetExe = "",
    [switch]$SkipServer,
    [switch]$SkipGodotExport
)

$ErrorActionPreference = "Stop"

$RepoRoot   = Split-Path -Parent $MyInvocation.MyCommand.Path
$CoreProj   = Join-Path $RepoRoot "HellcifeBit.Core\Hellcifebit.Core.csproj"
$ServerProj = Join-Path $RepoRoot "HellcifeBit.Server\HellcifeBit.Server.csproj"
$ClientDir  = Join-Path $RepoRoot "HellcifeBit.Client3D"
$ClientProj = Join-Path $ClientDir "HellcifeBit.Client3D.csproj"

$ReleaseRoot   = Join-Path $RepoRoot "Release"
$ReleaseClient = Join-Path $ReleaseRoot "Client"
$ReleaseServer = Join-Path $ReleaseRoot "Server"
$ClientExePath = Join-Path $ReleaseClient "Hellcife8Bit_3D.exe"

function Resolve-DotnetPath {
    param([string]$Requested)
    if (-not [string]::IsNullOrWhiteSpace($Requested) -and (Test-Path $Requested)) {
        return $Requested
    }
    $programFilesDotnet = "C:\Program Files\dotnet\dotnet.exe"
    if (Test-Path $programFilesDotnet) {
        return $programFilesDotnet
    }
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    throw "Executável dotnet não encontrado. Informe -DotnetExe ou instale o .NET SDK."
}

function Resolve-GodotPath {
    param([string]$Requested)
    if (-not [string]::IsNullOrWhiteSpace($Requested)) {
        if (Test-Path $Requested) { return $Requested }
        throw "GodotExe informado não existe: $Requested"
    }
    if (-not [string]::IsNullOrWhiteSpace($env:GODOT_EXE) -and (Test-Path $env:GODOT_EXE)) {
        return $env:GODOT_EXE
    }
    foreach ($candidate in @("godot", "godot4", "godot-mono")) {
        $cmd = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($cmd) { return $cmd.Source }
    }
    return ""
}

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  HELLCIFE 8-BIT: MANGUE INVERTIDO (3D) - RELEASE BUILD"      -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

$resolvedDotnet = Resolve-DotnetPath -Requested $DotnetExe
Write-Host "[INFO] Usando dotnet: $resolvedDotnet" -ForegroundColor Gray

# Garante diretórios de saída
New-Item -ItemType Directory -Force -Path $ReleaseClient | Out-Null
New-Item -ItemType Directory -Force -Path $ReleaseServer | Out-Null

# 1. Compilar HellcifeBit.Core e HellcifeBit.Client3D em Release
Write-Host "`n[1/4] Compilando HellcifeBit.Core (Release)..." -ForegroundColor Yellow
& $resolvedDotnet build $CoreProj -c Release
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar HellcifeBit.Core (exit $LASTEXITCODE)." }

Write-Host "`n[1/4] Compilando HellcifeBit.Client3D (Release)..." -ForegroundColor Yellow
& $resolvedDotnet build $ClientProj -c Release
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar HellcifeBit.Client3D (exit $LASTEXITCODE)." }

# 2. Publicar HellcifeBit.Server
if (-not $SkipServer) {
    Write-Host "`n[2/4] Publicando HellcifeBit.Server em Release\Server\..." -ForegroundColor Yellow
    & $resolvedDotnet publish $ServerProj -c Release -o $ReleaseServer
    if ($LASTEXITCODE -ne 0) { throw "Falha ao publicar HellcifeBit.Server (exit $LASTEXITCODE)." }
} else {
    Write-Host "`n[2/4] Publicação do servidor pulada (-SkipServer)." -ForegroundColor DarkYellow
}

# 3. Exportar cliente Windows Desktop (.exe) via Godot CLI
if (-not $SkipGodotExport) {
    $resolvedGodot = Resolve-GodotPath -Requested $GodotExe
    if ([string]::IsNullOrWhiteSpace($resolvedGodot)) {
        Write-Warning "Executável da Godot 4 (.NET) não encontrado no PATH nem em `$env:GODOT_EXE."
        Write-Host "Para exportar o .exe automaticamente, execute novamente passando o caminho da Godot:" -ForegroundColor Yellow
        Write-Host '  .\build_release.ps1 -GodotExe "C:\caminho\para\Godot_v4.x_mono_win64.exe"' -ForegroundColor White
    } else {
        Write-Host "`n[3/4] Exportando cliente Windows Desktop via Godot CLI..." -ForegroundColor Yellow
        Write-Host "      Godot: $resolvedGodot" -ForegroundColor Gray
        & $resolvedGodot --headless --path $ClientDir --export-release "Windows Desktop" "../Release/Client/Hellcife8Bit_3D.exe"
        if ($LASTEXITCODE -ne 0) {
            throw "Falha na exportação da Godot (exit $LASTEXITCODE). Verifique se os Export Templates da sua versão da Godot 4 (.NET) estão instalados."
        }
        Write-Host "[OK] Executável gerado em: $ClientExePath" -ForegroundColor Green
    }
} else {
    Write-Host "`n[3/4] Exportação da Godot pulada (-SkipGodotExport)." -ForegroundColor DarkYellow
}

# 4. Gerar launchers .bat na pasta Release\
Write-Host "`n[4/4] Gerando launchers .bat em Release\..." -ForegroundColor Yellow

$batClient = @"
@echo off
title Hellcife 8-Bit: Mangue Invertido (3D)
cd /d "%~dp0Client"
if not exist "Hellcife8Bit_3D.exe" (
    echo [ERRO] Hellcife8Bit_3D.exe nao encontrado em Release\Client\.
    echo Execute build_release.ps1 informando o caminho da Godot 4 (.NET).
    pause
    exit /b 1
)
start "" "Hellcife8Bit_3D.exe"
"@

$batServer = @"
@echo off
title Hellcife 8-Bit - Servidor Multiplayer (SignalR)
cd /d "%~dp0Server"
echo ============================================================
echo   HELLCIFE 8-BIT - SERVIDOR MULTIPLAYER (ASP.NET + SignalR)
echo   Endpoint padrao: http://localhost:5000 (Hub: /gamehub)
echo   Pressione Ctrl+C para encerrar o servidor.
echo ============================================================
if exist "HellcifeBit.Server.exe" (
    "HellcifeBit.Server.exe" --urls "http://0.0.0.0:5000"
) else if exist "HellcifeBit.Server.dll" (
    dotnet "HellcifeBit.Server.dll" --urls "http://0.0.0.0:5000"
) else (
    echo [ERRO] Binarios do servidor nao encontrados em Release\Server\.
    pause
    exit /b 1
)
pause
"@

[System.IO.File]::WriteAllText((Join-Path $ReleaseRoot "Jogar_Hellcife_3D.bat"), $batClient, [System.Text.Encoding]::ASCII)
[System.IO.File]::WriteAllText((Join-Path $ReleaseRoot "Iniciar_Servidor_Multiplayer.bat"), $batServer, [System.Text.Encoding]::ASCII)

Write-Host "`n============================================================" -ForegroundColor Green
Write-Host "  PIPELINE CONCLUÍDO!" -ForegroundColor Green
Write-Host "  - Cliente:  Release\Client\Hellcife8Bit_3D.exe" -ForegroundColor White
Write-Host "  - Servidor: Release\Server\" -ForegroundColor White
Write-Host "  - Atalhos:  Release\Jogar_Hellcife_3D.bat" -ForegroundColor White
Write-Host "              Release\Iniciar_Servidor_Multiplayer.bat" -ForegroundColor White
Write-Host "============================================================" -ForegroundColor Green
