using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// SENSEI (tripulante, vermelho).
/// 1) Visão noturna: enxerga normalmente no apagão (patch em ShipStatus.CalculateLightRadius). Só ele.
/// 2) Rastros dos impostores: vê pegadas vermelhas de todos os impostores vivos, exceto o INJUSTICEIRO
///    (Passos silenciosos). Pegadas são iguais para todos os impostores (não identificam quem é),
///    somem com o tempo, têm comprimento máximo e terminam na entrada de um portal/ventilação.
///    São desenhadas só no cliente do SENSEI, a partir das posições que o jogo já sincroniza.
/// </summary>
public sealed class SenseiBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Sensei;

    private bool _drawing;

    public static bool LocalIsSensei()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Sensei;
    }

    public override void Update(float deltaTime)
    {
        if (!LocalIsSensei() || GameQueries.InMeeting)
        {
            if (_drawing) { FootprintSystem.Clear(); _drawing = false; }
            return;
        }
        _drawing = true;

        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (pc == null || pc.Data == null) continue;
            if (!LeavesFootprints(pc)) { FootprintSystem.Break(pc.PlayerId); continue; }
            FootprintSystem.Observe(pc.PlayerId, pc.GetTruePosition());
        }
        FootprintSystem.Tick();
    }

    /// <summary>Impostor vivo, fora de portal/ventilação, que não seja o INJUSTICEIRO.</summary>
    public static bool LeavesFootprints(PlayerControl pc)
    {
        var d = pc.Data;
        if (d.IsDead || d.Disconnected || pc.inVent) return false;
        // Modo treino (Jogar Livre): o SENSEI vê as próprias pegadas, só para testar o visual.
        if (pc.AmOwner && AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay) return true;
        if (d.Role == null || !d.Role.IsImpostor) return false;
        if (pc.inVent) return false;
        return PlayerStateManager.RoleOf(pc.PlayerId) != RoleId.Injusticeiro;
    }

    public override void OnMeetingStart() { FootprintSystem.Clear(); _drawing = false; }
    public override void OnMatchEnd() { FootprintSystem.Clear(); _drawing = false; }
}
