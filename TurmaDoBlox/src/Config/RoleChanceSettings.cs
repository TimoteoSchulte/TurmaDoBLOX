using System.Collections.Generic;
using BepInEx.Configuration;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Config;

/// <summary>
/// Quantidade máxima de jogadores e chance (0–100%, passo de 10) de cada função do Turma do BLOX,
/// editadas pelo host em "Configurações T.B.". Salvas no arquivo de configuração do BepInEx.
/// Chance 0% ou quantidade 0 = função desligada. PROVISÓRIO: padrão 1 jogador, 100%.
/// </summary>
public static class RoleChanceSettings
{
    public const int Step = 10;
    public const int MaxPlayersPerRole = 15;
    private static readonly Dictionary<RoleId, ConfigEntry<int>> _chances = new();
    private static readonly Dictionary<RoleId, ConfigEntry<int>> _counts = new();

    public static void Bind(ConfigFile cfg)
    {
        foreach (var r in RoleRegistry.All)
        {
            _chances[r.Id] = cfg.Bind("Chances", r.Id.ToString(), 100, $"Chance da função {r.NomePtBr} (0 a 100).");
            _counts[r.Id] = cfg.Bind("Quantidades", r.Id.ToString(), 1, $"Máximo de jogadores com a função {r.NomePtBr}.");
        }
    }

    public static int Get(RoleId id) => _chances.TryGetValue(id, out var e) ? System.Math.Clamp(e.Value, 0, 100) : 100;
    public static int GetCount(RoleId id) => _counts.TryGetValue(id, out var e) ? System.Math.Clamp(e.Value, 0, MaxPlayersPerRole) : 1;

    public static int Change(RoleId id, int delta)
    {
        var v = System.Math.Clamp(Get(id) + delta, 0, 100);
        if (_chances.TryGetValue(id, out var e)) e.Value = v;
        return v;
    }

    public static int ChangeCount(RoleId id, int delta)
    {
        var v = System.Math.Clamp(GetCount(id) + delta, 0, MaxPlayersPerRole);
        if (_counts.TryGetValue(id, out var e)) e.Value = v;
        return v;
    }

    /// <summary>Chances viram pesos e quantidades viram limites do sorteio (o bônus de cor é aplicado por cima).</summary>
    public static void ApplyTo(AssignmentSettings s)
    {
        foreach (var r in RoleRegistry.All)
        {
            s.BaseWeights[r.Id] = Get(r.Id) / 100.0;
            s.MaxCounts[r.Id] = GetCount(r.Id);
        }
    }
}
