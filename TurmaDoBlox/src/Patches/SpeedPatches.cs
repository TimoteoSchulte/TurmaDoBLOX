using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;

namespace TurmaDoBlox.Patches;

/// <summary>Velocidade final do personagem (Speed × multiplicador da sala) + bônus das funções.</summary>
[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.TrueSpeed), MethodType.Getter)]
public static class SpeedPatches
{
    public static void Postfix(PlayerPhysics __instance, ref float __result)
    {
        var bonus = ShokeBehaviour.SpeedBonusFor(__instance);
        if (bonus > 0f) __result += __instance.Speed * bonus; // +0,5 no multiplicador da sala
    }
}

/// <summary>Congelado pelas vinhas do GREEN (dono e preso): não anda.</summary>
[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CanMove), MethodType.Getter)]
public static class FreezePatch
{
    public static void Postfix(PlayerControl __instance, ref bool __result)
    {
        if (__result && TurmaDoBlox.Core.ModState.Active && __instance.AmOwner && GreenBehaviour.IsFrozen(__instance.PlayerId))
            __result = false;
    }
}
