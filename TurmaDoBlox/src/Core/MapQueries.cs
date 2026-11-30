using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>Consultas de mapa: em que sala fica uma posição, nome da sala em pt-BR (tradução do próprio jogo).</summary>
public static class MapQueries
{
    public static SystemTypes? RoomAt(Vector2 pos)
    {
        var ship = ShipStatus.Instance;
        if (ship == null || ship.AllRooms == null) return null;
        foreach (var room in ship.AllRooms)
            if (room != null && room.roomArea != null && room.roomArea.OverlapPoint(pos)) return room.RoomId;
        return null;
    }

    public static string RoomName(SystemTypes? room)
    {
        if (room is not SystemTypes r) return Loc.T("Corredor", "Hallway");
        var tc = TranslationController.Instance;
        return tc != null ? tc.GetString(r) : r.ToString();
    }

    public static string RoomNameAt(Vector2 pos) => RoomName(RoomAt(pos));
}
