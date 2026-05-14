# Script para copiar os sprites gerados pelo Antigravity para a pasta wwwroot
# Execute este script UMA VEZ antes de rodar o servidor

$origem = "C:\Users\italo\.gemini\antigravity\brain\fb6c858a-1fc2-4739-bd19-f5a1deb7c3d7"
$destino = $PSScriptRoot

$mapa = @{
    "guerreiro" = "sprite_guerreiro_*.png"
    "mago"      = "sprite_mago_*.png"
    "ladino"    = "sprite_ladino_*.png"
    "druida"    = "sprite_druida_*.png"
}

foreach ($classe in $mapa.Keys) {
    $padrao = $mapa[$classe]
    $arquivo = Get-ChildItem -Path $origem -Filter $padrao | Select-Object -Last 1
    if ($arquivo) {
        Copy-Item $arquivo.FullName (Join-Path $destino "$classe.png") -Force
        Write-Host "✅ $classe.png copiado de $($arquivo.Name)"
    } else {
        Write-Warning "⚠ Sprite para '$classe' não encontrado em $origem"
    }
}

Write-Host "`n🎮 Sprites prontos! Reinicie o servidor Blazor."
