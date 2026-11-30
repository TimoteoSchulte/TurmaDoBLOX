using System;
using System.Collections.Generic;
using System.Linq;

namespace TurmaDoBlox.Roles;

/// <summary>Configuração do sorteio. Valores padrão são PROVISÓRIOS (ver docs/ARQUITETURA.md).</summary>
public sealed class AssignmentSettings
{
    /// <summary>Bônus relativo quando a cor do jogador é a cor representativa da função. 0.20 = +20% de peso.</summary>
    public double ColorBonus { get; set; } = 0.20;

    /// <summary>Peso base por função (permite balancear a distribuição). Ausente = 1.0.</summary>
    public Dictionary<RoleId, double> BaseWeights { get; } = new();

    /// <summary>Limite de jogadores por função (como o "quantidade" do jogo). Ausente = DefaultMaxCount. 0 = desligada.</summary>
    public Dictionary<RoleId, int> MaxCounts { get; } = new();

    /// <summary>PROVISÓRIO: limite padrão = 1 jogador por função.</summary>
    public int DefaultMaxCount { get; set; } = 1;

    public int MaxCount(RoleId id) => MaxCounts.TryGetValue(id, out var c) ? Math.Max(0, c) : DefaultMaxCount;
}

/// <summary>Entrada do sorteio: o time (já decidido pelo sorteio de impostores do jogo) e a cor do jogador.</summary>
public readonly record struct AssignmentInput(byte PlayerId, RoleTeam Team, byte ColorId);

/// <summary>
/// Sorteio de funções. Lógica pura, sem Unity — roda só no host (autoritativo) e é testável isoladamente.
/// A cor dá um BÔNUS de probabilidade (peso × (1 + ColorBonus)), nunca uma garantia.
/// </summary>
public static class RoleAssigner
{
    public static Dictionary<byte, RoleId> Assign(IEnumerable<AssignmentInput> players, AssignmentSettings settings, Random rng)
    {
        var result = new Dictionary<byte, RoleId>();
        // Ordem aleatória para não favorecer quem tem PlayerId menor na escolha de funções únicas.
        var ordered = players.OrderBy(_ => rng.Next()).ToList();
        var used = new Dictionary<RoleId, int>();

        foreach (var p in ordered)
        {
            // 1) Funções ligadas (chance > 0 e quantidade > 0) que ainda têm vaga.
            // 2) Vagas esgotadas: repete entre as ligadas, pela chance (todo jogador precisa de uma função).
            // 3) Host desligou todas do time: vale qualquer função do time.
            var team = RoleRegistry.ByTeam(p.Team).ToList();
            var enabled = team.Where(r => Weight(r, p.ColorId, settings) > 0 && settings.MaxCount(r.Id) > 0).ToList();
            var pool = enabled.Where(r => Used(used, r.Id) < settings.MaxCount(r.Id)).ToList();
            if (pool.Count == 0) pool = enabled;
            if (pool.Count == 0) pool = team;

            var role = PickWeighted(pool, r => Weight(r, p.ColorId, settings), rng);
            used[role.Id] = Used(used, role.Id) + 1;
            result[p.PlayerId] = role.Id;
        }
        return result;
    }

    private static int Used(Dictionary<RoleId, int> used, RoleId id) => used.TryGetValue(id, out var n) ? n : 0;

    public static double Weight(RoleDefinition role, byte colorId, AssignmentSettings s)
    {
        var w = s.BaseWeights.TryGetValue(role.Id, out var bw) ? bw : 1.0;
        if ((byte)role.CorRepresentativa == colorId) w *= 1.0 + s.ColorBonus;
        return Math.Max(0, w);
    }

    private static RoleDefinition PickWeighted(List<RoleDefinition> pool, Func<RoleDefinition, double> weight, Random rng)
    {
        var total = pool.Sum(weight);
        if (total <= 0) return pool[rng.Next(pool.Count)];
        var roll = rng.NextDouble() * total;
        foreach (var r in pool)
        {
            roll -= weight(r);
            if (roll < 0) return r;
        }
        return pool[^1];
    }
}
