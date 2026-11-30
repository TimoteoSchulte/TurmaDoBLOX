using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using NVec = System.Numerics.Vector2;

namespace TurmaDoBlox.Core;

/// <summary>
/// Grade de onde dá para andar no mapa: dentro de alguma sala/corredor e sem parede.
/// Montada uma vez por partida (igual em todos os clientes, porque o mapa é o mesmo).
/// </summary>
public static class WalkGrid
{
    public const float Cell = 0.35f;
    private static bool[,]? _grid;
    private static Vector2 _origin;
    private static ShipStatus? _builtFor;

    public static bool Ready => _grid != null && _builtFor == ShipStatus.Instance;

    private static void Build()
    {
        var ship = ShipStatus.Instance;
        if (ship == null || ship.AllRooms == null) return;
        var rooms = ship.AllRooms.Where(r => r != null && r.roomArea != null).ToList();
        if (rooms.Count == 0) return;
        var b = rooms[0].roomArea.bounds;
        foreach (var r in rooms) b.Encapsulate(r.roomArea.bounds);
        _origin = b.min;
        int w = Mathf.CeilToInt(b.size.x / Cell) + 1, h = Mathf.CeilToInt(b.size.y / Cell) + 1;
        var g = new bool[w, h];
        for (var x = 0; x < w; x++)
            for (var y = 0; y < h; y++)
            {
                var p = ToWorld(x, y);
                var inside = false;
                foreach (var r in rooms) if (r.roomArea.OverlapPoint(p)) { inside = true; break; }
                g[x, y] = inside && Physics2D.OverlapCircle(p, 0.2f, Constants.ShipOnlyMask) == null;
            }
        _grid = g;
        _builtFor = ship;
        TurmaDoBloxPlugin.Logger.LogInfo($"Grade do mapa montada: {w}x{h}.");
    }

    private static Vector2 ToWorld(int x, int y) => _origin + new Vector2(x * Cell, y * Cell);
    private static (int x, int y) ToCell(Vector2 p) => (Mathf.RoundToInt((p.x - _origin.x) / Cell), Mathf.RoundToInt((p.y - _origin.y) / Cell));

    /// <summary>Caminho andando pelos corredores de <paramref name="from"/> até <paramref name="to"/>. Null se não achar.</summary>
    public static List<NVec>? Path(Vector2 from, Vector2 to)
    {
        if (!Ready) Build();
        if (_grid == null) return null;
        var s = GridPath.Nearest(_grid, ToCell(from));
        var e = GridPath.Nearest(_grid, ToCell(to));
        if (s == null || e == null) return null;
        var cells = GridPath.Find(_grid, s.Value, e.Value);
        if (cells == null) return null;
        var pts = new List<NVec> { new(from.x, from.y) };
        foreach (var (x, y) in cells) { var w = ToWorld(x, y); pts.Add(new NVec(w.x, w.y)); }
        return pts;
    }

    public static void Reset() { _grid = null; _builtFor = null; }
}
