using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Patches;

/// <summary>
/// PIROMANÍACO: quando a animação de morte (tela cheia) aparece e o assassino é o PIROMANÍACO,
/// desenha o lança-chamas por cima. Essa animação só aparece para quem morreu, então só a vítima vê.
/// Nada muda na eliminação em si.
/// </summary>
[HarmonyPatch]
public static class PiromaniacoKillOverlayPatch
{
    // As versões de ShowKillAnimation que recebem o assassino (o jogo tem mais de uma).
    public static IEnumerable<MethodBase> TargetMethods() =>
        AccessTools.GetDeclaredMethods(typeof(KillOverlay))
            .Where(m => m.Name == nameof(KillOverlay.ShowKillAnimation) && m.GetParameters().Any(p => p.Name == "killer"));

    public static void Postfix(KillOverlay __instance, object[] __args)
    {
        if (!ModState.Active || __args == null) return;
        var killer = __args.OfType<NetworkedPlayerInfo>().FirstOrDefault();
        if (killer == null || PlayerStateManager.RoleOf(killer.PlayerId) != RoleId.Piromaniaco) return;
        var anim = __args.OfType<OverlayKillAnimation>().FirstOrDefault();
        var victimOnLeft = false;
        try { if (anim != null) victimOnLeft = anim.LeftFacingVictim; } catch { /* só muda o lado do desenho */ }
        KillFlameFx.Show(__instance, victimOnLeft);
    }
}

[HarmonyPatch]
public static class PiromaniacoFreePlayPatch
{
    /// <summary>
    /// Jogar Livre: os bonecos não têm tela, então ninguém veria a animação. Só para testar,
    /// quem mata (o PIROMANÍACO) vê a animação da vítima com o lança-chamas.
    /// </summary>
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer)), HarmonyPostfix]
    public static void ShowForTester(PlayerControl __instance, PlayerControl target)
    {
        if (!ModState.Active || AmongUsClient.Instance.NetworkMode != NetworkModes.FreePlay) return;
        if (__instance == null || target == null || !__instance.AmOwner || target.AmOwner || target.Data == null || !target.Data.IsDead) return;
        if (PlayerStateManager.RoleOf(__instance.PlayerId) != RoleId.Piromaniaco) return;
        var hud = HudManager.Instance;
        if (hud != null && hud.KillOverlay != null) hud.KillOverlay.ShowKillAnimation(__instance.Data, target.Data);
    }
}
