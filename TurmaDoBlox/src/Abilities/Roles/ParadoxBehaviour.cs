using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;
using UnityEngine;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// PARADOX (tripulante, amarelo) — Portais.
/// Os dutos viraram portais (visual em PortalVisualPatches). Podem usar: impostores e o PARADOX. Os outros tripulantes, não.
/// - Permissão: liga a permissão de duto do jogo (RoleBehaviour.CanVent) só para o PARADOX, em todos os clientes;
///   o jogo valida o uso (inclusive no host) e leva sempre a um portal válido do mapa.
/// - Botão "Portal" (arte própria): acende perto de um portal; clicar entra/sai, como o botão de duto do jogo.
/// - Impostores: o botão de duto do jogo passa a mostrar a arte e o nome "Portal".
/// </summary>
public sealed class ParadoxBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Paradox;
    public const string PortalKey = "paradox.portal";

    private readonly BloxButton _portalButton;
    private static bool _ventButtonSkinned;

    public ParadoxBehaviour()
    {
        _portalButton = new BloxButton(PortalKey, "Portal", () => RoleIcons.GetButton("Portal"), () => 0.4f,
            LocalIsParadox, () => UsableVent() != null, () => UsableVent()?.Use());
    }

    public static bool LocalIsParadox()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Paradox;
    }

    /// <summary>Portal que dá para usar agora: o atual (para sair) ou o mais perto ao alcance.</summary>
    private static Vent? UsableVent()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null || me.Data == null || ShipStatus.Instance == null) return null;
        if (me.inVent && Vent.currentVent != null) return Vent.currentVent;
        Vent? best = null; var bestD = float.MaxValue;
        foreach (var v in ShipStatus.Instance.AllVents)
        {
            if (v == null) continue;
            var d = v.CanUse(me.Data, out var canUse, out _);
            if (canUse && d < bestD) { bestD = d; best = v; }
        }
        return best;
    }

    public override void Update(float deltaTime)
    {
        _portalButton.Update();
        var hud = HudManager.Instance;
        if (hud == null || hud.ImpostorVentButton == null) return;

        // Botão de duto do jogo vira "Portal" (arte e nome), para impostores.
        if (!_ventButtonSkinned)
        {
            var art = RoleIcons.GetButton("Portal");
            if (art != null) { hud.ImpostorVentButton.graphic.sprite = art; hud.ImpostorVentButton.OverrideText("Portal"); _ventButtonSkinned = true; }
        }
        // O PARADOX usa o botão próprio; esconde o do jogo para não aparecer dois.
        if (LocalIsParadox() && hud.ImpostorVentButton.gameObject.activeSelf) hud.ImpostorVentButton.gameObject.SetActive(false);
    }

    /// <summary>Chamado quando a função de um jogador é definida (rede ou Jogar Livre).</summary>
    public static void ApplyPortalPermission(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        if (info == null || info.Role == null) return;
        if (info.Role.IsImpostor) { info.Role.CanVent = true; return; }       // impostores: como no jogo
        info.Role.CanVent = PlayerStateManager.RoleOf(playerId) == RoleId.Paradox; // tripulantes: só o PARADOX
    }

    public override void OnMatchEnd()
    {
        _portalButton.Destroy();
        _ventButtonSkinned = false;
    }
}
