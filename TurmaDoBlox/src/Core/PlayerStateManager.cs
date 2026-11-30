using System.Collections.Generic;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Core;

/// <summary>Estado por jogador que o mod precisa além do vanilla. Mutado só por RPCs vindos do host.</summary>
public sealed class BloxPlayerState
{
    public byte PlayerId { get; init; }
    public RoleId Role { get; set; } = RoleId.None;
    public bool IsDead { get; set; }
    public bool IsDisconnected { get; set; }
    /// <summary>Usos já gastos por habilidade (chave = AbilityDefinition.Key).</summary>
    public Dictionary<string, int> UsesSpent { get; } = new();
    /// <summary>Flags temporárias (ex.: "preso_vinhas", "controlado_por:7"). Limpas em reuniões/fim de partida.</summary>
    public HashSet<string> TempFlags { get; } = new();
}

/// <summary>Estado centralizado de todos os jogadores na partida atual.</summary>
public static class PlayerStateManager
{
    private static readonly Dictionary<byte, BloxPlayerState> _states = new();

    public static BloxPlayerState Get(byte playerId)
    {
        if (!_states.TryGetValue(playerId, out var s))
            _states[playerId] = s = new BloxPlayerState { PlayerId = playerId };
        return s;
    }

    public static IEnumerable<BloxPlayerState> All => _states.Values;
    public static RoleId RoleOf(byte playerId) => _states.TryGetValue(playerId, out var s) ? s.Role : RoleId.None;

    public static void ClearTemporary()
    {
        foreach (var s in _states.Values) s.TempFlags.Clear();
    }

    public static void Reset() => _states.Clear();
}
