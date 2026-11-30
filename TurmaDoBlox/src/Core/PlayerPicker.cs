using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>
/// Tela de escolha de jogador no estilo da votação do Among Us: placas claras em 3 colunas,
/// boneco na cor do jogador à esquerda e o nome. Mortos não aparecem. Reutilizada por todas as funções.
/// </summary>
public static class PlayerPicker
{
    /// <summary>Uma opção: cor do boneco e texto da placa.</summary>
    public readonly record struct Option(byte Value, int ColorId, string Label);

    private static BloxPanel? _panel;
    private static List<Option> _options = new();
    private static Action<byte>? _onPick;
    private static string _title = "";
    private static int _page;
    private const int Cols = 3, Rows = 4, PerPage = Cols * Rows;

    public static bool IsOpen => _panel != null && _panel.IsOpen;
    public static void Close() => _panel?.Close();

    /// <summary>Jogadores vivos da partida (opcionalmente sem o próprio jogador).</summary>
    public static List<Option> AlivePlayers(bool includeSelf = false)
    {
        var me = PlayerControl.LocalPlayer;
        return GameData.Instance.AllPlayers.ToArray()
            .Where(p => p != null && !p.Disconnected && !p.IsDead && (includeSelf || me == null || p.PlayerId != me.PlayerId))
            .Select(p => new Option(p.PlayerId, p.DefaultOutfit.ColorId, p.PlayerName))
            .ToList();
    }

    /// <summary>Cores dos jogadores vivos (placa com o boneco daquela cor e o nome da cor).</summary>
    public static List<Option> AliveColors() =>
        GameData.Instance.AllPlayers.ToArray()
            .Where(p => p != null && !p.Disconnected && !p.IsDead)
            .Select(p => (byte)p.DefaultOutfit.ColorId).Distinct()
            .Select(c => new Option(c, c, c < Palette.PlayerColors.Length ? Palette.GetColorName(c) : "?"))
            .ToList();

    /// <summary>Cores de todos os jogadores da partida, inclusive mortos (PAINT: "[COR] matou [COR]").</summary>
    public static List<Option> AllColors() =>
        GameData.Instance.AllPlayers.ToArray()
            .Where(p => p != null && !p.Disconnected)
            .Select(p => (byte)p.DefaultOutfit.ColorId).Distinct()
            .Select(c => new Option(c, c, c < Palette.PlayerColors.Length ? Palette.GetColorName(c) : "?"))
            .ToList();

    public static void Show(string title, List<Option> options, Action<byte> onPick, Option? extra = null)
    {
        var hud = HudManager.Instance;
        if (hud == null) return;
        _panel ??= new BloxPanel(hud.transform, hud.TaskPanel.taskText, new Vector2(9.2f, 5.4f), "", new Vector3(0, 0, -6f));
        _options = extra is Option e ? new List<Option> { e }.Concat(options).ToList() : options;
        _onPick = onPick;
        _title = title;
        _page = 0;
        Fill();
        _panel.Open();
    }

    private static void Fill()
    {
        if (_panel == null) return;
        _panel.SetTitle(_title);
        _panel.ClearRows();
        var size = _panel.Size;
        var plateW = (size.x - 0.8f) / Cols - 0.12f;
        const float plateH = 0.8f;
        var top = size.y / 2 - 1.05f;
        var body = RoleIcons.GetByName("Tripulante");
        var detail = RoleIcons.GetByName("TripulanteDetalhe");

        if (_options.Count == 0) _panel.AddTextAt(Loc.T("<i>Ninguém para escolher.</i>", "<i>No one to pick.</i>"), new Vector2(0, 0.3f), new Vector2(size.x - 1f, 0.6f), 2f);
        var shown = _options.Skip(_page * PerPage).Take(PerPage).ToList();
        for (var i = 0; i < shown.Count; i++)
        {
            var o = shown[i];
            var col = i % Cols; var row = i / Cols;
            var x = -size.x / 2 + 0.4f + (plateW + 0.12f) * (col + 0.5f);
            var y = top - row * (plateH + 0.14f);
            var value = o.Value;
            // A placa inteira é o botão (como na votação).
            _panel.AddButtonAt("", new Vector2(x, y), new Vector2(plateW, plateH), new Color(0.93f, 0.95f, 0.98f), () => Pick(value));
            var color = o.ColorId >= 0 && o.ColorId < Palette.PlayerColors.Length ? (Color)Palette.PlayerColors[o.ColorId] : Color.white;
            var headPos = new Vector2(x - plateW / 2 + 0.42f, y - 0.02f);
            _panel.AddImage(body, color, headPos, 0.72f, 8);
            _panel.AddImage(detail, Color.white, headPos, 0.72f, 9);
            _panel.AddTextAt($"<color=#2B2B30><b>{o.Label}</b></color>", new Vector2(x + 0.35f, y), new Vector2(plateW - 0.95f, 0.5f), 2.0f);
        }

        var pages = Math.Max(1, (_options.Count + PerPage - 1) / PerPage);
        if (pages > 1)
            _panel.AddButtonAt(Loc.T("Página", "Page") + $" {_page + 1}/{pages}  ›", new Vector2(size.x / 2 - 1.4f, -size.y / 2 + 0.4f), new Vector2(2.0f, 0.34f),
                new Color(0.4f, 0.4f, 0.45f), () => { _page = (_page + 1) % pages; Fill(); });
    }

    private static void Pick(byte value)
    {
        var cb = _onPick;
        _panel?.Close();
        cb?.Invoke(value);
    }
}
