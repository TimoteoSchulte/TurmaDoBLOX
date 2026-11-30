using AmongUs.GameOptions;
using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Visão do jogador local:
/// - SENSEI enxerga normalmente durante o apagão (os outros continuam com visão reduzida);
/// - ZZZ do TED e incêndio falso do PIROMANÍACO reduzem o raio de visão enquanto durarem.
/// </summary>
[HarmonyPatch]
public static class VisionPatches
{
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius)), HarmonyPostfix]
    public static void LightRadius(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (!ModState.Active || player == null || player.IsDead) return;
        if (PlayerControl.LocalPlayer == null || player.PlayerId != PlayerControl.LocalPlayer.PlayerId) return;

        if (player.Role != null && !player.Role.IsImpostor && SenseiBehaviour.LocalIsSensei() && GameQueries.IsLightsSabotaged())
        {
            // Mesmo raio de um tripulante com as luzes funcionando.
            var crewMod = GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.CrewLightMod);
            __result = __instance.MaxLightRadius * crewMod;
        }
        __result *= VisionEffects.LightFactor();
    }
}
