using AmongUs.GameOptions;
using HarmonyLib;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Mostra a função do jogador no topo da lista de tarefas (provisório, até a tela de revelação da Fase 5).
/// </summary>
[HarmonyPatch]
public static class RoleDisplayPatches
{
    [HarmonyPatch(typeof(TaskPanelBehaviour), nameof(TaskPanelBehaviour.SetTaskText)), HarmonyPrefix]
    public static void PrependRole(ref string str)
    {
        if (!ModState.Active || PlayerControl.LocalPlayer == null) return;
        var id = PlayerStateManager.RoleOf(PlayerControl.LocalPlayer.PlayerId);
        if (!RoleRegistry.TryGet(id, out var r)) return;
        if (id == RoleId.Ted)
        {
            str = Abilities.Roles.TedBehaviour.HighlightRedTask(str);
            str = $"<color={r.HexCorUi}>{r.Nome}</color>\n<size=80%>{r.Descricao}</size>\n<size=70%>{Loc.T("<color=#FF3B3B>Tarefa vermelha</color> = sua prova de inocência.", "<color=#FF3B3B>Red task</color> = your proof of innocence.")}</size>\n\n{str}";
            return;
        }
        str = $"<color={r.HexCorUi}>{r.Nome}</color>\n<size=80%>{r.Descricao}</size>\n\n{str}";
    }

    public static bool IsVanillaSpecial(RoleTypes t) => t != RoleTypes.Crewmate && t != RoleTypes.Impostor;
}
