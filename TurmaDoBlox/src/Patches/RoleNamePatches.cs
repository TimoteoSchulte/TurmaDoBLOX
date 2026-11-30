using HarmonyLib;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;
using UnityEngine;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Nome da função do BLOX:
/// 1) na tela de revelação do começo da partida ("Você é" → nome da função, na cor dela, com a descrição);
/// 2) embaixo do seu nome, em cima do seu boneco (só você vê a sua).
/// </summary>
[HarmonyPatch]
public static class RoleNamePatches
{
    private static bool TryLocalRole(out RoleDefinition role)
    {
        role = null!;
        var me = PlayerControl.LocalPlayer;
        if (!ModState.Active || me == null) return false;
        return RoleRegistry.TryGet(PlayerStateManager.RoleOf(me.PlayerId), out role);
    }

    private static Color ColorOf(RoleDefinition r) =>
        ColorUtility.TryParseHtmlString(r.HexCorUi, out var c) ? c : Color.white;

    /// <summary>Quando a tela da função começa.</summary>
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.ShowRole)), HarmonyPostfix]
    public static void OnShowRole(IntroCutscene __instance) => ApplyIntro(__instance);

    /// <summary>Chamado a cada quadro enquanto a revelação está aberta (o jogo reescreve os textos durante a animação).</summary>
    public static void ApplyIntro(IntroCutscene intro)
    {
        if (intro == null || !TryLocalRole(out var r)) return;
        var color = ColorOf(r);
        if (intro.RoleText != null)
        {
            intro.RoleText.text = r.Nome;
            intro.RoleText.color = new Color(color.r, color.g, color.b, intro.RoleText.color.a); // mantém o esmaecer do jogo
        }
        if (intro.RoleBlurbText != null)
        {
            intro.RoleBlurbText.text = r.Descricao;
            intro.RoleBlurbText.color = new Color(color.r, color.g, color.b, intro.RoleBlurbText.color.a);
        }
        if (intro.YouAreText != null)
            intro.YouAreText.color = new Color(color.r, color.g, color.b, intro.YouAreText.color.a);
    }

    /// <summary>Nome da função embaixo do seu nome (o nome visível pode ser outro durante a Metamorfose do PURPLE).</summary>
    public static void ApplyNameTag()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null || me.cosmetics == null || me.cosmetics.nameText == null || me.Data == null) return;
        if (!TryLocalRole(out var r)) return;
        var outfit = me.CurrentOutfit;
        var name = outfit != null && !string.IsNullOrEmpty(outfit.PlayerName) ? outfit.PlayerName : me.Data.PlayerName;
        var text = $"{name}\n<size=65%><color={r.HexCorUi}>{r.Nome}</color></size>";
        if (me.cosmetics.nameText.text != text) me.cosmetics.nameText.text = text;
    }
}
