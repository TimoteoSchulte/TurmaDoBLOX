# Turma do BLOX — Ambiente e arquitetura (Fase 1)

## Ambiente encontrado (2026-11-29)
| Item | Situação |
|---|---|
| Among Us | **Versão Xbox / PC Game Pass 2026.9.29**, em `C:\XboxGames\Among Us\Content` (Unity IL2CPP: `GameAssembly.dll`) |
| BepInEx | **Não instalado** |
| Reactor | **Não instalado** |
| .NET SDK | **Nenhum** (só o runtime 6.0.16) — não dá para compilar ainda |
| Git / Node | Instalados (não usados neste mod) |

## Framework escolhido
**BepInEx 6 (IL2CPP) + Reactor + Harmony, em C# (.NET 6).** É o padrão dos mods de Among Us (Town of Us, etc.).
Reactor fornece RPCs customizados e um handshake que identifica clientes com o mod.

## Teste real (2026-11-29)
- BepInEx be.793 + **Reactor 2.5.1 carregaram sem erro** no PC Game Pass 2026.9.29 (log: "Among Us 2026.9.29 Windows 10"). Logo de mod aparece no menu.
- Salas públicas oficiais **expulsam** o cliente com Reactor ("Server is not modded, falling back to HAAS"). Esperado.
- Consequência: com o BepInEx carregado, **mesmo com as funções do BLOX desativadas** o jogador é expulso de salas públicas. Para jogar online normal é preciso o jogo abrir **sem** BepInEx (`doorstop_config.ini` → `enabled = false`) e reiniciar.

## Plataformas exigidas (decisão do usuário, 2026-11-29)
1. **PC Game Pass (app Xbox no Windows)** — obrigatório. É a instalação deste computador.
2. **Android** — obrigatório. Caminho a investigar: launcher **Nebula** (roda mods BepInEx IL2CPP no Android via runtime ARM64). DLL de Windows não roda direto; pode exigir build/ajustes próprios. Ainda não verificado.
3. **iPhone** — talvez, mais para frente.
Consequência para o código: evitar APIs só de Windows, manter UI compatível com toque desde o início.

## Limitações
- **PC Game Pass:** a pasta `C:\XboxGames\Among Us\Content` é acessível e o BepInEx vai nela, ao lado de `Among Us.exe`. Alguns mods publicam guia para a versão Microsoft Store; falta testar aqui.
- **Versão do jogo:** Reactor e as `AmongUs.GameLibs` precisam ter release compatível com 2026.9.29. Ainda não verificado — as versões no `.csproj` são provisórias.
- **Multiplayer:** todos os jogadores precisam do mod (mesma versão). Clientes sem mod **não** são compatíveis. Servidores oficiais podem rejeitar RPCs customizados; o recomendado é sala em servidor modificado (ex.: Impostor) ou região customizada.
- **Celular:** BepInEx padrão não roda em Android/iOS. Android tem launchers de terceiros (Nebula) com compatibilidade limitada; iOS não tem caminho conhecido. Ver "Plataformas exigidas".
- **Liga/desliga (definido pelo usuário em 2026-11-29):**
  - Fica em **Configurações → botão "Turma do BLOX" lá embaixo → Ativar / Desativar**.
  - **Só pode ser trocado fora de partida** (menu/lobby). Durante a partida o botão não aparece.
  - **Desativado:** Among Us normal, incluindo partidas online públicas.
  - **Ativado:** sem partidas públicas online; **só partidas privadas por código**, para jogar com os amigos.
  - Não precisa desinstalar nada.
  - **Implementação:** `Patches/SettingsButtonPatch.cs` (botão), `Core/ModSwitch.cs` (desliga o carregador em `doorstop_config.ini` e fecha o jogo), `Patches/PrivateOnlyPatches.cs` (esconde "Procurar partida" e bloqueia lobby público). Reativar: `atalhos/Ativar Turma do BLOX.bat` (o jogo original não tem o botão).

## Arquitetura
```
src/
  TurmaDoBloxPlugin.cs      inicialização (BepInEx + Harmony)
  Core/ModState.cs          liga/desliga do mod
  Core/PlayerStateManager.cs  estado central por jogador
  Roles/                    dados: RoleId, RoleDefinition, RoleRegistry (10 funções), RoleAssigner (sorteio)
  Abilities/                CooldownManager central, RoleBehaviour (base), AbilityRegistry
  Networking/BloxRpc.cs     RPCs Reactor; host é autoritativo
  Patches/                  patches Harmony no jogo
  Config/BloxConfig.cs      configurações (provisórias)
```
Fluxo de habilidade: cliente pede → host valida (`RoleBehaviour.CanUse`) → host transmite o efeito → todos aplicam.

## Decisões provisórias (precisam da sua confirmação)
1. **Bônus de cor de 20%** = peso relativo ×1,2 para a função da sua cor (não +20 pontos percentuais).
2. **Cores repetidas:** Roxo (SHOKE/PURPLE), Vermelho (SENSEI/INJUSTICEIRO), Laranja (FLAME/PIROMANÍACO) — o bônus vale dentro do time sorteado.
3. **Funções repetidas:** cada função sai uma vez por time enquanto houver livres; depois pode repetir (ex.: 7+ tripulantes).
4. Nenhum cooldown/duração foi definido ainda.
