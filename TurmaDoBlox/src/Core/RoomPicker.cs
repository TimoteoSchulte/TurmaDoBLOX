using System;
using System.Linq;
using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>
/// Mapa do The Skeld com um botão por sala (cada botão fica onde a sala está de verdade).
/// Usado pelos rastros falsos do INJUSTICEIRO e pelo incêndio falso do PIROMANÍACO.
/// </summary>
public static class RoomPicker
{
    private static BloxPanel? _panel;

    public static bool IsOpen => _panel != null && _panel.IsOpen;
    public static void Close() => _panel?.Close();

    public static void Show(string title, string footer, Color buttonColor, Action<SystemTypes> onPick)
    {
        var hud = HudManager.Instance;
        var ship = ShipStatus.Instance;
        if (hud == null || ship == null) return;
        _panel ??= new BloxPanel(hud.transform, hud.TaskPanel.taskText, new Vector2(8.4f, 5.0f), "", new Vector3(0, 0, -5f));
        _panel.UseArt(RoleIcons.GetByName("JanelaTarefa"));
        _panel.SetTitle(title);
        _panel.ClearRows();

        var rooms = ship.AllRooms.Where(r => r != null && r.roomArea != null && r.RoomId != SystemTypes.Hallway).ToList();
        if (rooms.Count == 0) return;
        var b = rooms[0].roomArea.bounds;
        foreach (var r in rooms) b.Encapsulate(r.roomArea.bounds);
        var area = new Vector2(_panel.Size.x - 1.2f, _panel.Size.y - 1.6f);
        Vector2 ToPanel(Vector2 w) => new(
            (w.x - b.center.x) / b.size.x * area.x,
            (w.y - b.center.y) / b.size.y * area.y - 0.2f);

        foreach (var room in rooms.GroupBy(r => r.RoomId).Select(g => g.First()))
        {
            var id = room.RoomId;
            _panel.AddButtonAt(MapQueries.RoomName(id), ToPanel(room.roomArea.bounds.center), new Vector2(1.35f, 0.32f),
                buttonColor, () => { _panel?.Close(); onPick(id); });
        }
        var me = PlayerControl.LocalPlayer;
        if (me != null) _panel.AddBox(ToPanel(me.GetTruePosition()), new Vector2(0.16f, 0.16f), new Color(1f, 0.85f, 0.1f));
        _panel.SetFooter(footer);
        _panel.Open();
    }

    public static void Destroy() { _panel?.Destroy(); _panel = null; }
}
