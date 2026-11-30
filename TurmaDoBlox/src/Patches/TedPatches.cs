using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;

namespace TurmaDoBlox.Patches;

/// <summary>
/// TED: pode abrir os painéis das tarefas falsas (impostores normalmente não podem).
/// Concluir uma tarefa fica só na tela dele (sem RPC): a barra de tarefas da tripulação nunca anda.
/// </summary>
[HarmonyPatch]
public static class TedPatches
{
    private static bool LocalTedImpostor(PlayerControl? pc) =>
        ModState.Active && pc != null && pc.AmOwner && pc.Data != null && pc.Data.Role != null && pc.Data.Role.IsImpostor
        && TedBehaviour.LocalRoleIsTed();

    /// <summary>Função de impostor do jogo recusa painéis de tarefa; para o TED, aceita.</summary>
    [HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.CanUse)), HarmonyPostfix]
    public static void ImpostorCanUse(ImpostorRole __instance, IUsable usable, ref bool __result)
    {
        if (__result || usable == null || !LocalTedImpostor(__instance.Player)) return;
        if (usable.TryCast<Console>() != null) __result = true;
    }

    /// <summary>O painel em si também confere "permite impostor": liberamos só durante a checagem do TED.</summary>
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse)), HarmonyPrefix]
    public static void ConsoleCanUsePrefix(Console __instance, NetworkedPlayerInfo pc, out bool __state)
    {
        __state = __instance.AllowImpostor;
        if (pc != null && LocalTedImpostor(pc.Object)) __instance.AllowImpostor = true;
    }

    [HarmonyPatch(typeof(Console), nameof(Console.CanUse)), HarmonyPostfix]
    public static void ConsoleCanUsePostfix(Console __instance, bool __state) => __instance.AllowImpostor = __state;

    [HarmonyPatch(typeof(Console), nameof(Console.Use)), HarmonyPrefix]
    public static void ConsoleUsePrefix(Console __instance, out bool __state)
    {
        __state = __instance.AllowImpostor;
        if (LocalTedImpostor(PlayerControl.LocalPlayer)) __instance.AllowImpostor = true;
    }

    [HarmonyPatch(typeof(Console), nameof(Console.Use)), HarmonyPostfix]
    public static void ConsoleUsePostfix(Console __instance, bool __state) => __instance.AllowImpostor = __state;

    /// <summary>Tarefa falsa do TED concluída: marca só localmente, nada vai para o host/servidor.</summary>
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcCompleteTask)), HarmonyPrefix]
    public static bool CompleteTaskLocally(PlayerControl __instance, uint idx)
    {
        if (!LocalTedImpostor(__instance)) return true;
        __instance.CompleteTask(idx);
        return false;
    }
}
