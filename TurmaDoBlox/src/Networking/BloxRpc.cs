using Reactor.Networking.Attributes;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Networking;

/// <summary>IDs de RPC do mod (Reactor isola por mod, então começam em 0).</summary>
public enum BloxRpcId : uint
{
    SetModEnabled = 0,
    SetRole = 1,
    RequestAbility = 2,
    SetBlood = 3,
    GreenPlaceTrapRequest = 4,
    GreenTrapPlaced = 5,
    GreenVineStart = 6,
    GreenReleaseRequest = 7,
    GreenVineEnd = 8,
    GreenChat = 9,
    GreenPhotoRequest = 10,
    GreenPhotoUsed = 11,
    PaintTemplates = 12,
    PaintRequest = 13,
    PaintPlaced = 14,
    GraffitiReportRequest = 15,
    GraffitiReported = 16,
    PurpleMorphRequest = 17,
    PurpleMorph = 18,
    PurpleControlRequest = 19,
    PurpleControlStart = 20,
    PurpleControlInput = 21,
    PurpleControlKillRequest = 22,
    PurpleControlEndRequest = 23,
    PurpleControlEnd = 24,
    InjFakeTrailRequest = 25,
    InjFakeTrail = 26,
    TedZzzRequest = 27,
    TedZzz = 28,
    PiroFireRequest = 29,
    PiroFire = 30,
}

/// <summary>
/// RPCs via Reactor [MethodRpc]: chamar o método localmente executa-o e o envia aos outros clientes.
/// Regra: só o HOST envia SetModEnabled/SetRole; clientes ignoram se o remetente não for o host.
/// NÃO VERIFICADO: depende do build compilar contra a versão do Reactor compatível com o jogo.
/// </summary>
public static class BloxRpc
{
    [MethodRpc((uint)BloxRpcId.SetModEnabled)]
    public static void RpcSetModEnabled(PlayerControl sender, bool enabled)
    {
        if (!IsFromHost(sender)) return;
        ModState.MatchEnabled = enabled;
    }

    [MethodRpc((uint)BloxRpcId.SetRole)]
    public static void RpcSetRole(PlayerControl sender, byte playerId, byte roleId)
    {
        if (!IsFromHost(sender)) return;
        var state = PlayerStateManager.Get(playerId);
        state.Role = (RoleId)roleId;
        Abilities.Roles.ParadoxBehaviour.ApplyPortalPermission(playerId);
        // TODO(Fase 2): AbilityRegistry.TryGet(...)?.OnRoleAssigned(state) + tela de revelação.
    }

    /// <summary>Host envia a cor de sangue de cada jogador (usada pelas amostras do FLAME).</summary>
    [MethodRpc((uint)BloxRpcId.SetBlood)]
    public static void RpcSetBlood(PlayerControl sender, byte playerId, byte bloodColor)
    {
        if (!IsFromHost(sender)) return;
        Abilities.Roles.FlameBehaviour.Blood[playerId] = bloodColor;
    }

    /// <summary>A mensagem veio do host? (os efeitos só valem se o host mandou)</summary>
    public static bool FromHost(PlayerControl sender) => IsFromHost(sender);

    private static bool IsFromHost(PlayerControl sender)
        => AmongUsClient.Instance != null && sender != null && sender.OwnerId == AmongUsClient.Instance.HostId;
}
