using System;
using System.Linq;
using HarmonyLib;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Depois que o jogo sorteia impostores/tripulantes (host), sorteamos as funções do BLOX.
/// Não usamos as funções vanilla (Cientista, Engenheiro etc.): a ideia é zerar suas chances nas opções da sala
/// — TODO(Fase 1b): forçar isso por patch nas RoleOptions quando o mod estiver ativo.
/// NÃO VERIFICADO: nome/assinatura de RoleManager.SelectRoles precisam ser confirmados na versão 2026.9.29.
/// </summary>
[HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
public static class RoleAssignmentPatch
{
    public static void Postfix()
    {
        if (!AmongUsClient.Instance.AmHost) return;

        var enabled = ModState.LocalEnabled;
        BloxRpc.RpcSetModEnabled(PlayerControl.LocalPlayer, enabled);
        if (!enabled) return;

        // Sem funções originais do Among Us (Cientista, Engenheiro, Metamorfo...): volta para tripulante/impostor comum.
        foreach (var info in GameData.Instance.AllPlayers.ToArray())
        {
            if (info.Disconnected || info.Object == null || info.Role == null) continue;
            if (!RoleDisplayPatches.IsVanillaSpecial(info.Role.Role)) continue;
            info.Object.RpcSetRole(info.Role.IsImpostor ? AmongUs.GameOptions.RoleTypes.Impostor : AmongUs.GameOptions.RoleTypes.Crewmate, true);
        }

        PlayerStateManager.Reset();
        var inputs = GameData.Instance.AllPlayers.ToArray()
            .Where(p => !p.Disconnected)
            .Select(p => new AssignmentInput(p.PlayerId,
                p.Role != null && p.Role.IsImpostor ? RoleTeam.Impostor : RoleTeam.Crewmate,
                (byte)p.DefaultOutfit.ColorId));

        var settings = new AssignmentSettings { ColorBonus = BloxConfig.BonusCor.Value };
        RoleChanceSettings.ApplyTo(settings);
        Abilities.Roles.ShokeBehaviour.ResetTaskReductions();
        Abilities.Roles.FlameBehaviour.Archive.Clear();
        Abilities.Roles.FlameBehaviour.AssignBlood(sendRpc: true);
        Abilities.Roles.PaintBehaviour.HostSendTemplates(sendRpc: true);
        foreach (var (playerId, role) in RoleAssigner.Assign(inputs, settings, new Random()))
            BloxRpc.RpcSetRole(PlayerControl.LocalPlayer, playerId, (byte)role);

        // Se o jogo já distribuiu as tarefas antes das funções, reenvia a lista do SHOKE
        // (o patch de RpcSetTasks tira uma tarefa, só uma vez). Se as tarefas vierem depois, o patch cuida sozinho.
        foreach (var info in GameData.Instance.AllPlayers.ToArray())
        {
            if (PlayerStateManager.RoleOf(info.PlayerId) != RoleId.Shoke || info.Tasks == null || info.Tasks.Count == 0) continue;
            var ids = new byte[info.Tasks.Count];
            for (var i = 0; i < ids.Length; i++) ids[i] = info.Tasks[i].TypeId;
            info.RpcSetTasks(ids);
        }
    }
}
