# Instalador do mod Turma do BLOX para Among Us (PC: Game Pass/app Xbox, Steam ou Epic).
# Copia o carregador de mods (BepInEx) e o mod para a pasta do jogo e cria atalhos na Área de Trabalho.
param([string]$Destino = "", [switch]$SemAtalhos, [switch]$SemPausa)
$ErrorActionPreference = "Stop"
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
$arquivos = Join-Path $aqui "arquivos"

function Pausar { if (-not $SemPausa) { Write-Host ""; Read-Host "Aperte ENTER para fechar" | Out-Null } }
function EhPastaDoJogo($p) { return $p -and (Test-Path (Join-Path $p "Among Us.exe")) -and (Test-Path (Join-Path $p "GameAssembly.dll")) }

function AcharJogo {
    $candidatas = New-Object System.Collections.Generic.List[string]
    # PC Game Pass / app Xbox (em qualquer disco)
    foreach ($d in [IO.DriveInfo]::GetDrives() | Where-Object { $_.DriveType -eq "Fixed" }) {
        $candidatas.Add((Join-Path $d.RootDirectory.FullName "XboxGames\Among Us\Content"))
    }
    # Steam (pasta principal + bibliotecas extras)
    try {
        $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction Stop).SteamPath
        if ($steam) {
            $candidatas.Add((Join-Path $steam "steamapps\common\Among Us"))
            $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
            if (Test-Path $vdf) {
                foreach ($m in [regex]::Matches((Get-Content -Raw $vdf), '"path"\s+"([^"]+)"')) {
                    $candidatas.Add((Join-Path ($m.Groups[1].Value -replace '\\\\', '\') "steamapps\common\Among Us"))
                }
            }
        }
    } catch { }
    # Epic Games
    $candidatas.Add("C:\Program Files\Epic Games\AmongUs")
    $candidatas.Add("C:\Program Files (x86)\Epic Games\AmongUs")
    foreach ($c in $candidatas) { if (EhPastaDoJogo $c) { return $c } }

    # Não achou: pede para a pessoa escolher a pasta.
    Add-Type -AssemblyName System.Windows.Forms
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = "Nao achei o Among Us. Escolha a pasta onde fica o arquivo 'Among Us.exe'."
    if ($dlg.ShowDialog() -eq "OK" -and (EhPastaDoJogo $dlg.SelectedPath)) { return $dlg.SelectedPath }
    return $null
}

Write-Host "=== Turma do BLOX - instalador ===" -ForegroundColor Magenta
if (-not (Test-Path $arquivos)) { Write-Host "A pasta 'arquivos' sumiu. Extraia o .zip inteiro antes de instalar." -ForegroundColor Red; Pausar; exit 1 }

$jogo = if ($Destino) { $Destino } else { AcharJogo }
if (-not (EhPastaDoJogo $jogo)) { Write-Host "Nao encontrei o Among Us. Instalacao cancelada." -ForegroundColor Red; Pausar; exit 1 }
Write-Host "Among Us encontrado em: $jogo"

if (Get-Process -Name "Among Us" -ErrorAction SilentlyContinue) {
    Write-Host "Feche o Among Us antes de instalar." -ForegroundColor Yellow; Pausar; exit 1
}

try {
    Copy-Item -Path (Join-Path $arquivos "*") -Destination $jogo -Recurse -Force
    # Garante o mod ligado.
    $ini = Join-Path $jogo "doorstop_config.ini"
    $t = Get-Content -Raw $ini
    $t = [regex]::new('(?m)^(\s*enabled\s*=\s*)(true|false)').Replace($t, '${1}true', 1)
    [IO.File]::WriteAllText($ini, $t)
} catch {
    Write-Host "Nao consegui copiar os arquivos: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Tente de novo clicando com o botao direito em 'Instalar Turma do BLOX.bat' > Executar como administrador."
    Pausar; exit 1
}

# Widget "Turma do BLOX" (Ativar/Desativar) na pasta do jogo + atalho na Área de Trabalho.
$widget = Join-Path $jogo "Turma do BLOX.exe"
foreach ($velho in "Ativar Turma do BLOX.bat", "Desativar Turma do BLOX.bat") {
    Remove-Item (Join-Path $jogo $velho) -ErrorAction SilentlyContinue
    if (-not $SemAtalhos) { Remove-Item (Join-Path ([Environment]::GetFolderPath("Desktop")) $velho) -ErrorAction SilentlyContinue }
}
if (-not $SemAtalhos -and (Test-Path $widget)) {
    $lnk = Join-Path ([Environment]::GetFolderPath("Desktop")) "Turma do BLOX.lnk"
    $sh = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
    $sh.TargetPath = $widget
    $sh.WorkingDirectory = $jogo
    $sh.IconLocation = "$widget,0"
    $sh.Description = "Ativar ou desativar o mod Turma do BLOX"
    $sh.Save()
}

Write-Host ""
Write-Host "Pronto! Turma do BLOX instalado." -ForegroundColor Green
Write-Host "- A PRIMEIRA vez que abrir o Among Us demora uns minutos (o carregador de mods se prepara). Espere."
Write-Host "- Com o mod ativado, jogue em partidas PRIVADAS por codigo. Todo mundo da sala precisa do mod."
Write-Host "- Na Area de Trabalho ficou o atalho 'Turma do BLOX': ali voce ativa ou desativa o mod."
Pausar
