using System;
using System.Collections.Generic;
using System.Numerics;

namespace TurmaDoBlox.Core;

/// <summary>Uma pegada: posição, direção (graus), pé esquerdo/direito e quando nasceu.</summary>
public readonly record struct FootprintData(Vector2 Position, float AngleDeg, bool LeftFoot, float BornAt);

/// <summary>Limites das trilhas (PROVISÓRIOS; configuráveis pelo host depois).</summary>
public sealed class FootprintRules
{
    public float Spacing { get; set; } = 0.6f;       // distância entre pegadas (cada desenho tem os dois pés)
    public float Duration { get; set; } = 10f;       // segundos até sumir
    public float MaxDistance { get; set; } = 12f;    // comprimento máximo da trilha visível
    public float BreakDistance { get; set; } = 2.5f; // salto maior que isso (portal/teletransporte) não liga a trilha
}

/// <summary>
/// Trilha de uma fonte (um impostor real, ou uma trilha falsa do INJUSTICEIRO).
/// Lógica pura e testável: o mesmo código gera pegadas reais e falsas, então são indistinguíveis.
/// </summary>
public sealed class FootprintTrail
{
    private readonly FootprintRules _rules;
    private readonly LinkedList<FootprintData> _prints = new();
    private Vector2? _last;
    private bool _nextLeft;

    public FootprintTrail(FootprintRules rules) => _rules = rules;

    public IEnumerable<FootprintData> Prints => _prints;
    public int Count => _prints.Count;

    /// <summary>Informa a posição atual. Devolve as pegadas novas criadas (para desenhar).</summary>
    public List<FootprintData> Observe(Vector2 pos, float now)
    {
        var created = new List<FootprintData>();
        if (_last is not Vector2 last) { _last = pos; return created; }

        var delta = pos - last;
        var dist = delta.Length();
        if (dist > _rules.BreakDistance) { _last = pos; return created; } // entrou em portal / teleporte: trilha termina
        if (dist < _rules.Spacing) return created;

        var dir = delta / dist;
        var angle = MathF.Atan2(dir.Y, dir.X) * 180f / MathF.PI;
        var steps = (int)(dist / _rules.Spacing);
        for (var i = 1; i <= steps; i++)
        {
            var p = new FootprintData(last + dir * (_rules.Spacing * i), angle, _nextLeft, now);
            _nextLeft = !_nextLeft;
            _prints.AddLast(p);
            created.Add(p);
        }
        _last = last + dir * (_rules.Spacing * steps);
        Trim();
        return created;
    }

    /// <summary>Corta a trilha (ex.: entrou num portal). A próxima posição começa trilha nova.</summary>
    public void Break() => _last = null;

    /// <summary>Remove pegadas vencidas pelo tempo. Devolve quantas saíram.</summary>
    public int Expire(float now)
    {
        var removed = 0;
        while (_prints.First != null && now - _prints.First.Value.BornAt >= _rules.Duration) { _prints.RemoveFirst(); removed++; }
        return removed;
    }

    private void Trim()
    {
        var max = Math.Max(1, (int)(_rules.MaxDistance / _rules.Spacing));
        while (_prints.Count > max) _prints.RemoveFirst();
    }

    public void Clear() { _prints.Clear(); _last = null; }
}
