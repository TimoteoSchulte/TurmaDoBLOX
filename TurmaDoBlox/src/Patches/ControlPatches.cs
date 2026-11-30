using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;
using UnityEngine;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Controle do PURPLE:
/// - No dono do personagem controlado, a direção de movimento vem do PURPLE (a entrada local é ignorada).
/// - O PURPLE que controla fica preso no portal (não troca de portal nem sai enquanto controla).
/// </summary>
[HarmonyPatch]
public static class ControlPatches
{
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.SetNormalizedVelocity)), HarmonyPrefix]
    public static void OverrideMovement(PlayerPhysics __instance, ref Vector2 direction)
    {
        if (!ModState.Active || __instance.myPlayer == null || !PurpleBehaviour.OwnsLocally(__instance.myPlayer)) return;
        if (PurpleBehaviour.IsControlled(__instance.myPlayer.PlayerId)) direction = PurpleBehaviour.ControlInput;
    }

    [HarmonyPatch(typeof(Vent), nameof(Vent.TryMoveToVent)), HarmonyPrefix]
    public static bool BlockVentMove() => !(ModState.Active && PurpleBehaviour.LocalIsControlling());

    [HarmonyPatch(typeof(Vent), nameof(Vent.Use)), HarmonyPrefix]
    public static bool BlockVentExit() => !(ModState.Active && PurpleBehaviour.LocalIsControlling());
}
