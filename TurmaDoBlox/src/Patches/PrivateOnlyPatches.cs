using HarmonyLib;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Com o mod ativo, só partidas privadas por código (salas públicas expulsam clientes com mod).
/// - Some o botão "Procurar partida".
/// - O host não consegue tornar o lobby público.
/// </summary>
[HarmonyPatch]
public static class PrivateOnlyPatches
{
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start)), HarmonyPostfix]
    public static void HideFindGame(MainMenuManager __instance)
    {
        if (__instance.findGameButton != null) __instance.findGameButton.gameObject.SetActive(false);
    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.OpenFindGame)), HarmonyPrefix]
    public static bool BlockFindGame() => false;

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.MakePublic)), HarmonyPrefix]
    public static bool BlockMakePublic() => false;

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start)), HarmonyPostfix]
    public static void HidePublicButton(GameStartManager __instance)
    {
        if (__instance.HostPublicButton != null) __instance.HostPublicButton.gameObject.SetActive(false);
    }
}
