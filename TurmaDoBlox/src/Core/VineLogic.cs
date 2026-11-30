using System.Collections.Generic;
using System.Numerics;

namespace TurmaDoBlox.Core;

/// <summary>Jogador visto pelo host ao checar a armadilha.</summary>
public readonly record struct TrapCandidate(byte PlayerId, Vector2 Position, bool Alive, bool InVent);

/// <summary>Regras do GREEN (lógica pura e testável; o host usa isto para decidir).</summary>
public static class VineLogic
{
    /// <summary>Quem pisou na armadilha: o vivo mais perto dentro do raio, que não seja o dono nem esteja em portal.</summary>
    public static byte? FindVictim(Vector2 trapPos, float radius, byte ownerId, IEnumerable<TrapCandidate> players)
    {
        byte? best = null;
        var bestD = radius;
        foreach (var p in players)
        {
            if (p.PlayerId == ownerId || !p.Alive || p.InVent) continue;
            var d = Vector2.Distance(trapPos, p.Position);
            if (d <= bestD) { bestD = d; best = p.PlayerId; }
        }
        return best;
    }

    /// <summary>Fotossíntese: só com oxigênio sabotado e usos restantes. Devolve o novo tempo do cronômetro.</summary>
    public static bool TryPhotosynthesis(bool oxygenSabotaged, int usesSpent, int maxUses, float countdown, float bonus, out float newCountdown)
    {
        newCountdown = countdown;
        if (!oxygenSabotaged || usesSpent >= maxUses) return false;
        newCountdown = countdown + bonus;
        return true;
    }
}
