using System;
using System.Collections.Generic;
using System.Numerics;

namespace TurmaDoBlox.Core;

/// <summary>
/// Caminho em grade (busca em largura, 8 direções sem cortar quina de parede). Lógica pura e testável.
/// Usado pelos rastros falsos do INJUSTICEIRO: todos os clientes calculam o mesmo caminho (é determinístico).
/// </summary>
public static class GridPath
{
    private static readonly (int dx, int dy)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    public static List<(int x, int y)>? Find(bool[,] walkable, (int x, int y) start, (int x, int y) goal)
    {
        int w = walkable.GetLength(0), h = walkable.GetLength(1);
        bool In((int x, int y) p) => p.x >= 0 && p.y >= 0 && p.x < w && p.y < h;
        if (!In(start) || !In(goal) || !walkable[start.x, start.y] || !walkable[goal.x, goal.y]) return null;

        var prev = new (int x, int y)?[w, h];
        var seen = new bool[w, h];
        var q = new Queue<(int x, int y)>();
        q.Enqueue(start); seen[start.x, start.y] = true;
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            if (c == goal) break;
            foreach (var (dx, dy) in Dirs)
            {
                var n = (x: c.x + dx, y: c.y + dy);
                if (!In(n) || seen[n.x, n.y] || !walkable[n.x, n.y]) continue;
                if (dx != 0 && dy != 0 && (!walkable[c.x + dx, c.y] || !walkable[c.x, c.y + dy])) continue; // não corta quina
                seen[n.x, n.y] = true; prev[n.x, n.y] = c; q.Enqueue(n);
            }
        }
        if (!seen[goal.x, goal.y]) return null;
        var path = new List<(int x, int y)>();
        for (var p = ((int x, int y)?)goal; p != null; p = prev[p.Value.x, p.Value.y]) path.Add(p.Value);
        path.Reverse();
        return path;
    }

    /// <summary>Célula andável mais perto de uma célula (busca em anéis). Null se não houver nenhuma.</summary>
    public static (int x, int y)? Nearest(bool[,] walkable, (int x, int y) from, int maxRadius = 12)
    {
        int w = walkable.GetLength(0), h = walkable.GetLength(1);
        for (var r = 0; r <= maxRadius; r++)
            for (var dx = -r; dx <= r; dx++)
                for (var dy = -r; dy <= r; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = from.x + dx, y = from.y + dy;
                    if (x >= 0 && y >= 0 && x < w && y < h && walkable[x, y]) return (x, y);
                }
        return null;
    }
}

/// <summary>
/// Anda ao longo de uma lista de pontos com velocidade constante e para depois de um comprimento máximo.
/// O rastro falso usa a posição deste "andarilho" invisível como se fosse um jogador andando.
/// </summary>
public sealed class PathWalker
{
    private readonly List<Vector2> _pts;
    private readonly float _speed, _maxLength;
    private readonly float[] _cum;

    public PathWalker(List<Vector2> points, float speed, float maxLength)
    {
        _pts = points; _speed = speed; _maxLength = maxLength;
        _cum = new float[points.Count];
        for (var i = 1; i < points.Count; i++) _cum[i] = _cum[i - 1] + Vector2.Distance(points[i - 1], points[i]);
    }

    public float TotalLength => Math.Min(_cum.Length == 0 ? 0 : _cum[^1], _maxLength);
    public bool Finished(float elapsed) => elapsed * _speed >= TotalLength;

    public Vector2 PositionAt(float elapsed)
    {
        if (_pts.Count == 0) return Vector2.Zero;
        var d = Math.Clamp(elapsed * _speed, 0, TotalLength);
        for (var i = 1; i < _pts.Count; i++)
        {
            if (_cum[i] < d) continue;
            var seg = _cum[i] - _cum[i - 1];
            var t = seg <= 0 ? 0 : (d - _cum[i - 1]) / seg;
            return Vector2.Lerp(_pts[i - 1], _pts[i], t);
        }
        return _pts[^1];
    }
}
