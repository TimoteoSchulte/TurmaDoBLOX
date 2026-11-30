@echo off
chcp 65001 >nul
set "INI=C:\XboxGames\Among Us\Content\doorstop_config.ini"
if not exist "%INI%" (
  echo Nao encontrei o Among Us com o carregador de mods em C:\XboxGames\Among Us\Content.
  pause
  exit /b 1
)
powershell -NoProfile -Command "$p='%INI%'; $t=Get-Content -Raw $p; $t=[regex]::new('(?m)^(\s*enabled\s*=\s*)(true|false)').Replace($t,'${1}true',1); [IO.File]::WriteAllText($p,$t)"
echo Turma do BLOX ATIVADO. Abra o Among Us pelo app Xbox (so partidas privadas por codigo).
pause
