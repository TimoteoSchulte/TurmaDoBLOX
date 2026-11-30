"""Monta o pacote para download: dist/TurmaDoBLOX-v<versão>.zip
Conteúdo: instalador + pasta 'arquivos' (carregador BepInEx, .NET dele, Reactor e o mod).
A pasta 'interop' (93 MB) fica de fora: o jogo gera sozinho na primeira vez que abrir.
Uso: python tools/empacotar.py   (compile o mod antes)"""
import os, re, shutil, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, ".."))
GAME = r"C:\XboxGames\Among Us\Content"  # de onde copiamos o carregador já testado
DLL = os.path.join(ROOT, "TurmaDoBlox", "bin", "Release", "net6.0", "TurmaDoBlox.dll")
REACTOR = os.path.join(ROOT, "lib", "Reactor.dll")

version = re.search(r'Version = "([^"]+)"', open(os.path.join(ROOT, "TurmaDoBlox", "src", "TurmaDoBloxPlugin.cs"), encoding="utf-8").read()).group(1)
dist = os.path.join(ROOT, "dist")
stage = os.path.join(dist, "Turma do BLOX")
files = os.path.join(stage, "arquivos")
shutil.rmtree(stage, ignore_errors=True)
os.makedirs(os.path.join(files, "BepInEx", "plugins"), exist_ok=True)
os.makedirs(os.path.join(files, "BepInEx", "config"), exist_ok=True)

for f in ("winhttp.dll", "doorstop_config.ini", ".doorstop_version"):
    shutil.copy2(os.path.join(GAME, f), files)
shutil.copytree(os.path.join(GAME, "dotnet"), os.path.join(files, "dotnet"), dirs_exist_ok=True)
shutil.copytree(os.path.join(GAME, "BepInEx", "core"), os.path.join(files, "BepInEx", "core"), dirs_exist_ok=True)
shutil.copytree(os.path.join(GAME, "BepInEx", "unity-libs"), os.path.join(files, "BepInEx", "unity-libs"),
                ignore=shutil.ignore_patterns("*.zip"), dirs_exist_ok=True)
shutil.copy2(os.path.join(GAME, "BepInEx", "config", "BepInEx.cfg"), os.path.join(files, "BepInEx", "config"))
shutil.copy2(DLL, os.path.join(files, "BepInEx", "plugins"))
shutil.copy2(REACTOR, os.path.join(files, "BepInEx", "plugins"))
# Widget Ativar/Desativar (widget/, compile antes: dotnet build -c Release)
shutil.copy2(os.path.join(ROOT, "widget", "bin", "Release", "net48", "Turma do BLOX.exe"), files)

# Liga o mod no pacote.
ini = os.path.join(files, "doorstop_config.ini")
t = open(ini, encoding="utf-8").read()
open(ini, "w", encoding="utf-8").write(re.sub(r"(?m)^(\s*enabled\s*=\s*)(true|false)", r"\1true", t, count=1))

inst = os.path.join(ROOT, "instalador")
for f in os.listdir(inst):
    src = os.path.join(inst, f)
    if f.endswith(".ps1"):  # Windows PowerShell 5 precisa de BOM para ler UTF-8
        open(os.path.join(stage, f), "w", encoding="utf-8-sig").write(open(src, encoding="utf-8").read())
    else:
        shutil.copy2(src, stage)

out = os.path.join(dist, f"TurmaDoBLOX-v{version}.zip")
if os.path.exists(out): os.remove(out)
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for base, _, names in os.walk(stage):
        for n in names:
            full = os.path.join(base, n)
            z.write(full, os.path.relpath(full, dist))
print(out, round(os.path.getsize(out) / 1e6, 1), "MB")
