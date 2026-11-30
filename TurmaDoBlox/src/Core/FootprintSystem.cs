using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using NVec = System.Numerics.Vector2;

namespace TurmaDoBlox.Core;

/// <summary>
/// Desenha as pegadas vermelhas (só no cliente do SENSEI). Fontes: impostores reais (id = PlayerId)
/// e, depois, trilhas falsas do INJUSTICEIRO (ids a partir de 1000) — mesmo visual, mesmos limites.
/// </summary>
public static class FootprintSystem
{
    public static readonly FootprintRules Rules = new();
    private static readonly Dictionary<int, FootprintTrail> _trails = new();
    private static readonly Dictionary<int, LinkedList<(FootprintData data, SpriteRenderer sr)>> _visuals = new();
    private static Sprite? _sprite;

    public static void Observe(int sourceId, Vector2 pos)
    {
        if (!_trails.TryGetValue(sourceId, out var trail)) _trails[sourceId] = trail = new FootprintTrail(Rules);
        foreach (var p in trail.Observe(new NVec(pos.x, pos.y), Time.time)) Spawn(sourceId, p);
        SyncTrim(sourceId, trail);
    }

    public static void Break(int sourceId)
    {
        if (_trails.TryGetValue(sourceId, out var t)) t.Break();
    }

    /// <summary>Chamar uma vez por quadro: some com as pegadas vencidas e faz o desbotamento.</summary>
    public static void Tick()
    {
        var now = Time.time;
        foreach (var (id, trail) in _trails)
        {
            trail.Expire(now);
            SyncTrim(id, trail);
            if (!_visuals.TryGetValue(id, out var list)) continue;
            foreach (var (data, sr) in list)
            {
                if (sr == null) continue;
                var age = (now - data.BornAt) / Rules.Duration;
                var c = sr.color; c.a = Mathf.Clamp01(1f - age * age) * 0.85f; sr.color = c;
            }
        }
    }

    public static void Clear()
    {
        foreach (var list in _visuals.Values)
            foreach (var (_, sr) in list) if (sr != null) Object.Destroy(sr.gameObject);
        _visuals.Clear();
        _trails.Clear();
    }

    // Mantém os objetos visuais iguais à trilha lógica (que já cortou por tempo e por distância máxima).
    private static void SyncTrim(int id, FootprintTrail trail)
    {
        if (!_visuals.TryGetValue(id, out var list)) return;
        while (list.Count > trail.Count)
        {
            var sr = list.First!.Value.sr;
            if (sr != null) Object.Destroy(sr.gameObject);
            list.RemoveFirst();
        }
    }

    private static void Spawn(int id, FootprintData p)
    {
        var sprite = _sprite ??= RoleIcons.GetByName("Injusticeiro"); // mesmo desenho do ícone do INJUSTICEIRO
        if (sprite == null) return;
        var go = new GameObject("TB_Footprint");
        // Pé esquerdo/direito levemente deslocados para os lados da direção.
        var rad = p.AngleDeg * Mathf.Deg2Rad;
        var side = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)) * (p.LeftFoot ? 0.04f : -0.04f);
        var pos = new Vector2(p.Position.X, p.Position.Y) + side;
        // No chão: logo atrás dos jogadores da mesma altura e à frente do piso do mapa.
        go.transform.position = new Vector3(pos.x, pos.y, pos.y / 1000f + 0.001f);
        go.transform.rotation = Quaternion.Euler(0, 0, p.AngleDeg - 90f);
        go.transform.localScale = Vector3.one * 1.1f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(1f, 1f, 1f, 0.9f); // o desenho já é vermelho
        sr.flipX = p.LeftFoot;
        if (!_visuals.TryGetValue(id, out var list)) _visuals[id] = list = new();
        list.AddLast((p, sr));
    }

    public static int ActivePrintCount => _visuals.Values.Sum(l => l.Count);
}
