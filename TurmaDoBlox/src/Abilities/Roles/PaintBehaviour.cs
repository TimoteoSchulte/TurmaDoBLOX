using System.Collections.Generic;
using System.Linq;
using Reactor.Networking.Attributes;
using TMPro;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// PAINT (tripulante, verde-limão) — uma habilidade só: Pichação.
/// - Perto de uma parede, "Pichar" abre o editor: escolhe um modelo e preenche as lacunas por listas
///   (cores, jogadores, salas). Não existe texto livre. O HOST valida e monta a frase com os modelos dele.
/// - A pichação fica na parede para todos. Outro jogador (não o autor) pode reportá-la: começa uma reunião normal,
///   sem mostrar a pichação na discussão. Quando a reunião termina, ela aparece por ~2 s com ícone de som.
/// - Um botão pequeno no canto reabre as pichações reportadas.
/// </summary>
public sealed class PaintBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Paint;
    public const string PaintKey = "paint.pichacao";
    public const string ReportKey = "paint.reportar";
    private const float ReportRange = 1.6f;
    private const float PresentationSeconds = 2.2f;

    private sealed class Graffiti
    {
        public int Id; public Vector2 Pos; public byte Author; public bool Reported; public GameObject? Go;
        public string Template = ""; public byte[] Values = new byte[3];
        /// <summary>Frase no idioma de quem está vendo (cada cliente monta a sua).</summary>
        public string Text
        {
            get
            {
                var slots = GraffitiLogic.Slots(Template);
                var vals = Values;
                return GraffitiLogic.Sanitize(GraffitiLogic.Render(GraffitiLogic.Localize(Template),
                    slots.Select((s, i) => Label(s, vals[i])).ToList()));
            }
        }
    }

    private static readonly Dictionary<int, Graffiti> Graffitis = new();
    private static readonly List<int> PresentQueue = new();
    private static readonly List<int> History = new();
    private static List<string> _templates = GraffitiLogic.ParseTemplates(GraffitiLogic.DefaultTemplates);
    private static int _nextId = 1; // só o host usa

    private readonly BloxButton _paintButton, _reportButton, _historyButton;
    private static BloxPanel? _editor, _historyPanel, _presentation;
    private static float _presentationHideAt;
    private static AudioClip? _sound;

    // estado do editor
    private static int _template = -1;
    private static readonly List<byte> _values = new();
    private static int _page;
    private static Vector2 _wallPos;

    public PaintBehaviour()
    {
        _paintButton = new BloxButton(PaintKey, () => Loc.T("Pichar", "Spray"), () => RoleIcons.GetButton("Pichar"),
            () => BloxConfig.PaintRecarga.Value, LocalIsPaint,
            () => FindWall() != null && (_editor == null || !_editor.IsOpen), OpenEditor) { StartCooldownOnClick = false };
        _reportButton = new BloxButton(ReportKey, () => Loc.T("Reportar", "Report"), () => RoleIcons.GetButton("Reportar"), () => 1f,
            () => NearReportable() != null, () => true,
            () => { if (NearReportable() is Graffiti g) RpcReportRequest(PlayerControl.LocalPlayer, g.Id); }, slot: 3);
        _historyButton = new BloxButton("paint.historico", () => Loc.T("Pichações", "Graffiti"), () => RoleIcons.GetButton("Historico"), () => 0.3f,
            () => History.Count > 0, () => true, OpenHistory, slot: 4);
    }

    public static bool LocalIsPaint()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Paint;
    }

    public override void Update(float deltaTime)
    {
        _paintButton.Update();
        _reportButton.Update();
        _historyButton.Update();
        if (_presentation != null && _presentation.IsOpen && Time.time >= _presentationHideAt) _presentation.Close();
        if (_editor != null && _editor.IsOpen && (!LocalIsPaint() || GameQueries.InMeeting)) _editor.Close();
    }

    // ================= parede =================
    /// <summary>Procura uma parede perto (para cima, esquerda, direita). Devolve onde a pichação fica.</summary>
    public static Vector2? FindWall()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null) return null;
        var pos = me.GetTruePosition();
        foreach (var dir in new[] { Vector2.up, Vector2.left, Vector2.right })
        {
            var hit = Physics2D.Raycast(pos, dir, 1.4f, Constants.ShipOnlyMask);
            if (hit.collider == null) continue;
            return dir == Vector2.up ? hit.point + new Vector2(0, 0.45f) : hit.point - dir * 0.25f + new Vector2(0, 0.35f);
        }
        return null;
    }

    // ================= editor =================
    private static void OpenEditor()
    {
        var hud = HudManager.Instance;
        if (hud == null || FindWall() is not Vector2 wall) return;
        _wallPos = wall;
        _editor ??= new BloxPanel(hud.transform, hud.TaskPanel.taskText, new Vector2(7.6f, 4.9f), Loc.T("PICHAÇÃO", "GRAFFITI"), new Vector3(0, 0, -5f));
        _template = -1; _values.Clear(); _page = 0;
        Refresh();
        _editor.Open();
    }

    private static void Refresh()
    {
        if (_editor == null) return;
        _editor.ClearRows();
        if (_template < 0)
        {
            _editor.SetTitle(Loc.T("PICHAÇÃO", "GRAFFITI"));
            _editor.AddHeader(Loc.T("Escolha um modelo", "Pick a template"));
            for (var i = 0; i < _templates.Count && i < 7; i++)
            {
                var idx = i;
                _editor.AddRow(Pretty(_templates[i]), Loc.T("Escolher", "Pick"), () => { _template = idx; _values.Clear(); _page = 0; Refresh(); });
            }
            _editor.SetFooter(Loc.T("Só modelos prontos. Preencha as lacunas escolhendo das listas.", "Preset templates only. Fill in the blanks by picking from the lists."));
            return;
        }

        var slots = GraffitiLogic.Slots(_templates[_template]);
        _editor.SetFooter($"<b>{Preview()}</b>");
        if (_values.Count < slots.Count)
        {
            var slot = slots[_values.Count];
            // Jogador e cor: tela de escolha no estilo da votação (mortos não aparecem).
            if (slot != GraffitiSlot.Local)
            {
                _editor.Close();
                var opts = slot == GraffitiSlot.Jogador ? PlayerPicker.AlivePlayers(includeSelf: true) : PlayerPicker.AllColors();
                PlayerPicker.Show(slot == GraffitiSlot.Jogador ? Loc.T("ESCOLHA O JOGADOR", "PICK THE PLAYER") : Loc.T("ESCOLHA A COR", "PICK THE COLOR"), opts, v =>
                {
                    _values.Add(v); _page = 0;
                    _editor?.Open(); Refresh();
                });
                return;
            }
            _editor.AddHeader(slot switch { GraffitiSlot.Cor => Loc.T("Escolha a COR", "Pick the COLOR"), GraffitiSlot.Jogador => Loc.T("Escolha o JOGADOR", "Pick the PLAYER"), _ => Loc.T("Escolha o LOCAL", "Pick the PLACE") });
            var options = Options(slot);
            const int perPage = 6;
            foreach (var (value, label) in options.Skip(_page * perPage).Take(perPage))
                _editor.AddRow(label, Loc.T("Escolher", "Pick"), () => { _values.Add(value); _page = 0; Refresh(); });
            if (options.Count > perPage)
                _editor.AddRow(Loc.T("Página", "Page") + $" {_page + 1}/{(options.Count + perPage - 1) / perPage}", Loc.T("Próxima", "Next"),
                    () => { _page = (_page + 1) % ((options.Count + perPage - 1) / perPage); Refresh(); }, new Color(0.4f, 0.4f, 0.45f));
            return;
        }

        _editor.AddHeader(Loc.T("Pronto para pichar:", "Ready to spray:"));
        _editor.AddRow($"<color=#50EF39><b>{Preview()}</b></color>");
        _editor.AddRow("", Loc.T("Pichar!", "Spray!"), Confirm, new Color(0.2f, 0.7f, 0.25f));
        _editor.AddRow("", Loc.T("Recomeçar", "Start over"), () => { _template = -1; _values.Clear(); Refresh(); }, new Color(0.45f, 0.45f, 0.5f));
    }

    private static string Pretty(string t) => GraffitiLogic.Localize(t)
        .Replace("[COR]", $"<color=#FFD24A>{GraffitiLogic.SlotName(GraffitiSlot.Cor)}</color>")
        .Replace("[JOGADOR]", $"<color=#7FD4FF>{GraffitiLogic.SlotName(GraffitiSlot.Jogador)}</color>")
        .Replace("[LOCAL]", $"<color=#FF9DE0>{GraffitiLogic.SlotName(GraffitiSlot.Local)}</color>");

    private static string Preview()
    {
        var slots = GraffitiLogic.Slots(_templates[_template]);
        var labels = _values.Select((v, i) => Label(slots[i], v)).ToList();
        while (labels.Count < slots.Count) labels.Add("___");
        return GraffitiLogic.Render(GraffitiLogic.Localize(_templates[_template]), labels);
    }

    private static void Confirm()
    {
        if (_template < 0 || FindWall() is not Vector2 wall) { _editor?.Close(); return; }
        var v = _values.Concat(new byte[] { 0, 0, 0 }).ToArray();
        RpcPaintRequest(PlayerControl.LocalPlayer, wall.x, wall.y, (byte)_template, v[0], v[1], v[2]);
        _paintButton_StartCooldown();
        _editor?.Close();
    }

    private static void _paintButton_StartCooldown()
    {
        var me = PlayerControl.LocalPlayer;
        if (me != null) CooldownManager.Start(me.PlayerId, PaintKey, Time.time, BloxConfig.PaintRecarga.Value);
    }

    // ================= listas (sem texto livre) =================
    private static List<(byte value, string label)> Options(GraffitiSlot slot)
    {
        var players = GameData.Instance.AllPlayers.ToArray().Where(p => p != null && !p.Disconnected).ToList();
        return slot switch
        {
            GraffitiSlot.Cor => players.Select(p => (byte)p.DefaultOutfit.ColorId).Distinct()
                .Select(c => (c, $"<color={FlameBehaviour.ColorHex(c)}>{ColorName(c)}</color>")).ToList(),
            GraffitiSlot.Jogador => players.Select(p => (p.PlayerId, p.PlayerName)).ToList(),
            _ => Rooms().Select(r => ((byte)r, MapQueries.RoomName(r))).ToList(),
        };
    }

    private static List<SystemTypes> Rooms() =>
        ShipStatus.Instance == null ? new List<SystemTypes>() :
        ShipStatus.Instance.AllRooms.Where(r => r != null && r.RoomId != SystemTypes.Hallway).Select(r => r.RoomId).Distinct().ToList();

    private static string Label(GraffitiSlot slot, byte v) => slot switch
    {
        GraffitiSlot.Cor => ColorName(v),
        GraffitiSlot.Jogador => GameData.Instance.GetPlayerById(v)?.PlayerName ?? "?",
        _ => MapQueries.RoomName((SystemTypes)v),
    };

    private static string ColorName(int colorId) =>
        colorId >= 0 && colorId < Palette.PlayerColors.Length ? Palette.GetColorName(colorId) : "?";

    /// <summary>Host: confere se cada valor escolhido existe (cor válida, jogador na partida, sala do mapa).</summary>
    private static bool ValidValue(GraffitiSlot slot, byte v) => slot switch
    {
        GraffitiSlot.Cor => v < Palette.PlayerColors.Length,
        GraffitiSlot.Jogador => GameData.Instance.GetPlayerById(v) != null,
        _ => Rooms().Contains((SystemTypes)v),
    };

    // ================= reportar / apresentar =================
    private static Graffiti? NearReportable()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null || me.Data == null || me.Data.IsDead || GameQueries.InMeeting) return null;
        var pos = me.GetTruePosition();
        var test = AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay; // modo treino: o autor pode reportar
        return Graffitis.Values.FirstOrDefault(g => !g.Reported && (test || g.Author != me.PlayerId) && Vector2.Distance(pos, g.Pos) <= ReportRange);
    }

    /// <summary>Depois que a reunião termina (fim da expulsão): mostra as pichações reportadas.</summary>
    public static void OnMeetingFinished()
    {
        if (PresentQueue.Count == 0) return;
        var id = PresentQueue[0];
        PresentQueue.Clear();
        Present(id);
    }

    public static void CacheSound(MeetingHud hud)
    {
        if (_sound == null && hud != null) _sound = hud.VoteLockinSound;
    }

    private static void Present(int id)
    {
        if (!Graffitis.TryGetValue(id, out var g)) return;
        var hud = HudManager.Instance;
        if (hud == null) return;
        _presentation ??= new BloxPanel(hud.transform, hud.TaskPanel.taskText, new Vector2(7.0f, 3.2f), Loc.T("PICHAÇÃO REPORTADA", "REPORTED GRAFFITI"), new Vector3(0, 0.3f, -6f));
        _presentation.ClearRows();
        _presentation.AddRow("");
        _presentation.AddRow($"<size=150%><color=#50EF39><b>{g.Text}</b></color></size>");
        _presentation.SetFooter("");
        AttachSoundIcon(_presentation);
        _presentation.Open();
        _presentationHideAt = Time.time + PresentationSeconds;
        if (_sound != null && SoundManager.Instance != null) SoundManager.Instance.PlaySound(_sound, false, 1f, null);
    }

    private static void AttachSoundIcon(BloxPanel p)
    {
        var sprite = RoleIcons.GetByName("Som");
        if (sprite == null || p.Root.transform.Find("TB_Som") != null) return;
        var go = new GameObject("TB_Som") { layer = p.Root.layer };
        go.transform.SetParent(p.Root.transform, false);
        go.transform.localPosition = new Vector3(-2.9f, 1.15f, -0.05f);
        go.transform.localScale = Vector3.one * 1.8f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 310;
    }

    private static void OpenHistory()
    {
        var hud = HudManager.Instance;
        if (hud == null) return;
        _historyPanel ??= new BloxPanel(hud.transform, hud.TaskPanel.taskText, new Vector2(7.6f, 4.6f), Loc.T("PICHAÇÕES REPORTADAS", "REPORTED GRAFFITI"), new Vector3(0, 0, -5f));
        _historyPanel.ClearRows();
        foreach (var id in History.AsEnumerable().Reverse().Take(7))
        {
            if (!Graffitis.TryGetValue(id, out var g)) continue;
            var gid = id;
            _historyPanel.AddRow($"<color=#50EF39>{g.Text}</color>", Loc.T("Ver", "View"), () => { _historyPanel.Close(); Present(gid); });
        }
        _historyPanel.Open();
    }

    // ================= RPCs =================
    /// <summary>Host envia a lista de modelos (já filtrada) para todos usarem a mesma.</summary>
    [MethodRpc((uint)BloxRpcId.PaintTemplates)]
    public static void RpcTemplates(PlayerControl sender, string joined)
    {
        if (!BloxRpc.FromHost(sender)) return;
        _templates = GraffitiLogic.ParseTemplates(joined);
    }

    public static void HostSendTemplates(bool sendRpc)
    {
        var list = GraffitiLogic.ParseTemplates(BloxConfig.PaintModelos.Value);
        if (sendRpc) RpcTemplates(PlayerControl.LocalPlayer, string.Join("|", list));
        else _templates = list;
    }

    [MethodRpc((uint)BloxRpcId.PaintRequest)]
    public static void RpcPaintRequest(PlayerControl sender, float x, float y, byte template, byte v1, byte v2, byte v3)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || sender.Data == null || sender.Data.IsDead) return;
        if (PlayerStateManager.RoleOf(sender.PlayerId) != RoleId.Paint || GameQueries.InMeeting) return;
        if (Vector2.Distance(sender.GetTruePosition(), new Vector2(x, y)) > 2.2f) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + PaintKey, Time.time)) return;
        if (template >= _templates.Count) return;
        var t = _templates[template];
        var slots = GraffitiLogic.Slots(t);
        var raw = new[] { v1, v2, v3 };
        for (var i = 0; i < slots.Count; i++) if (!ValidValue(slots[i], raw[i])) return;
        CooldownManager.Start(sender.PlayerId, "host." + PaintKey, Time.time, BloxConfig.PaintRecarga.Value - 0.5f);
        // Manda o modelo e os valores (não a frase pronta): cada jogador monta no próprio idioma.
        RpcPlaced(PlayerControl.LocalPlayer, _nextId++, x, y, template, v1, v2, v3, sender.PlayerId);
    }

    [MethodRpc((uint)BloxRpcId.PaintPlaced)]
    public static void RpcPlaced(PlayerControl sender, int id, float x, float y, byte template, byte v1, byte v2, byte v3, byte author)
    {
        if (!BloxRpc.FromHost(sender) || template >= _templates.Count) return;
        var g = new Graffiti { Id = id, Pos = new Vector2(x, y), Template = _templates[template], Values = new[] { v1, v2, v3 }, Author = author };
        g.Go = SpawnVisual(g);
        Graffitis[id] = g;
        if (PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.PlayerId == author) Toast.Show(Loc.T("Pichação feita!", "Graffiti done!"));
    }

    [MethodRpc((uint)BloxRpcId.GraffitiReportRequest)]
    public static void RpcReportRequest(PlayerControl sender, int id)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || sender.Data == null || sender.Data.IsDead || GameQueries.InMeeting) return;
        var test = AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay;
        if (!Graffitis.TryGetValue(id, out var g) || g.Reported || (!test && g.Author == sender.PlayerId)) return;
        if (Vector2.Distance(sender.GetTruePosition(), g.Pos) > ReportRange + 0.6f) return;
        RpcReported(PlayerControl.LocalPlayer, id);
        // Reunião normal (a pichação NÃO aparece na discussão).
        sender.ReportDeadBody(null);
    }

    [MethodRpc((uint)BloxRpcId.GraffitiReported)]
    public static void RpcReported(PlayerControl sender, int id)
    {
        if (!BloxRpc.FromHost(sender) || !Graffitis.TryGetValue(id, out var g)) return;
        g.Reported = true;
        if (!History.Contains(id)) History.Add(id);
        PresentQueue.Add(id);
    }

    // ================= visual na parede =================
    private static GameObject? SpawnVisual(Graffiti g)
    {
        var hud = HudManager.Instance;
        var go = new GameObject("TB_Pichacao");
        go.transform.position = new Vector3(g.Pos.x, g.Pos.y, g.Pos.y / 1000f - 0.002f);
        go.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-7f, 7f));

        var splat = RoleIcons.GetByName("Pichacao");
        if (splat != null)
        {
            var s = new GameObject("Mancha");
            s.transform.SetParent(go.transform, false);
            s.transform.localScale = new Vector3(3.6f, 2.2f, 1f);
            s.AddComponent<SpriteRenderer>().sprite = splat;
        }
        if (hud != null && hud.TaskPanel != null)
        {
            var t = Object.Instantiate(hud.TaskPanel.taskText, go.transform);
            t.name = "Texto";
            foreach (var tr in t.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
            t.gameObject.layer = 0; // mundo: a visão/sombra do jogo esconde quando fora de vista
            t.transform.localPosition = new Vector3(0, 0, -0.001f);
            t.transform.localScale = Vector3.one;
            t.rectTransform.sizeDelta = new Vector2(2.6f, 0.9f);
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 0.6f; t.fontSizeMax = 2.0f;
            t.color = new Color32(0x50, 0xEF, 0x39, 0xFF);
            t.outlineColor = new Color32(0, 0, 0, 255);
            t.outlineWidth = 0.25f;
            t.fontStyle = FontStyles.Bold | FontStyles.Italic;
            t.text = g.Text;
        }
        return go;
    }

    public override void OnRoleSwitch() => _editor?.Close();

    public override void OnMatchEnd()
    {
        foreach (var g in Graffitis.Values) if (g.Go != null) Object.Destroy(g.Go);
        Graffitis.Clear(); PresentQueue.Clear(); History.Clear();
        _nextId = 1;
        _editor?.Destroy(); _editor = null;
        _historyPanel?.Destroy(); _historyPanel = null;
        _presentation?.Destroy(); _presentation = null;
        _paintButton.Destroy(); _reportButton.Destroy(); _historyButton.Destroy();
    }
}
