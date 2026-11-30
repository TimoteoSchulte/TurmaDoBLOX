using System.Collections.Generic;
using System.Linq;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// FLAME (tripulante, laranja) — cientista forense.
/// 1) Arquivo de corpos: corpos que o FLAME encontra andando e todos os corpos de cada reunião entram na prancheta
///    (nome, cor, sala da morte). Na votação há uma prancheta privada no canto superior esquerdo.
/// 2) Coletar amostra / análise de DNA:
///    - Estação forense no canto inferior esquerdo da MedBay (todos veem; só o FLAME usa, quantas vezes quiser):
///      abre a janela de tarefa com os corpos e o botão "Investigar". O botão fica com cadeado até haver um corpo registrado.
///      A análise do sangue achado no corpo revela a COR do sangue de quem matou.
///    - "Coletar" perto de qualquer jogador, em qualquer lugar: DNA daquele jogador, comparado com as análises.
///    Cada jogador tem um DNA único (decisão do usuário): DNA igual ao do crime = foi ele. Não tem relação com a roupa.
/// Informação privada (local do FLAME); a cor de sangue de cada jogador vem do host.
/// </summary>
public sealed class FlameBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Flame;
    public const string CollectKey = "flame.coletar_amostra";
    public const string ConsoleKey = "flame.computador";
    private const float ConsoleRange = 1.3f;
    private const float AnalysisSeconds = 2.5f;

    public static readonly ForensicArchive Archive = new();
    public static readonly Dictionary<byte, byte> Blood = new();

    private readonly BloxButton _collectButton, _consoleButton;
    private static GameObject? _console;
    private static BloxPanel? _consolePanel;
    private static readonly Dictionary<byte, float> _analyzing = new(); // corpo → termina em

    public FlameBehaviour()
    {
        _collectButton = new BloxButton(CollectKey, () => Loc.T("Coletar", "Collect"), () => RoleIcons.GetButton("Coletar"),
            () => BloxConfig.FlameRecarga.Value, LocalIsFlame, () => FindPlayerToSample() != null, CollectFromPlayer);
        _consoleButton = new BloxButton(ConsoleKey, () => Loc.T("Analisar", "Analyze"), () => RoleIcons.GetButton("Analisar"), () => 0.5f,
            () => LocalIsFlame() && NearConsole(), () => true, OpenConsolePanel, slot: 2)
        { Locked = () => !HasSomethingToAnalyze() };
    }

    public static bool LocalIsFlame()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Flame;
    }

    public override void Update(float deltaTime)
    {
        EnsureConsole();
        _collectButton.Update();
        _consoleButton.Update();
        if (!LocalIsFlame()) { _consolePanel?.Close(); return; }

        DiscoverNearbyBodies();
        FinishAnalyses();
        if (_consolePanel != null && _consolePanel.IsOpen && (!NearConsole(ConsoleRange + 0.7f) || GameQueries.InMeeting)) _consolePanel.Close();
    }

    // ---------- registros (rodam em todos os clientes; só o FLAME vê) ----------
    public static void OnKill(PlayerControl killer, PlayerControl target)
    {
        if (target == null) return;
        var d = target.Data;
        Archive.RecordKill(target.PlayerId, d != null ? d.PlayerName : "?", d != null ? ColorHex(d.DefaultOutfit.ColorId) : "#FFFFFF",
            MapQueries.RoomNameAt(target.GetTruePosition()), killer != null ? killer.PlayerId : null);
    }

    public static void OnMeetingCalled() => Archive.OnMeeting();

    /// <summary>Host: sorteia e envia o sangue de todos. No Jogar Livre: só local.</summary>
    public static void AssignBlood(bool sendRpc)
    {
        Blood.Clear();
        var ids = GameData.Instance.AllPlayers.ToArray().Select(p => p.PlayerId).ToList();
        foreach (var (pid, c) in BloodPalette.AssignUnique(ids, new System.Random()))
        {
            if (sendRpc) Networking.BloxRpc.RpcSetBlood(PlayerControl.LocalPlayer, pid, c);
            else Blood[pid] = c;
        }
    }

    private static void DiscoverNearbyBodies()
    {
        var me = PlayerControl.LocalPlayer;
        var pos = me.GetTruePosition();
        foreach (var body in Object.FindObjectsOfType<DeadBody>())
        {
            if (body == null || Vector2.Distance(pos, body.TruePosition) > me.MaxReportDistance) continue;
            if (Archive.MarkFound(body.ParentId))
            {
                var name = GameData.Instance.GetPlayerById(body.ParentId)?.PlayerName ?? "?";
                Toast.Show(Loc.T($"Corpo de <b>{name}</b> registrado na prancheta. Analise o DNA no computador da MedBay.", $"<b>{name}</b>'s body was logged on the clipboard. Analyze the DNA at the MedBay computer."));
            }
        }
    }

    // ---------- computador da MedBay ----------
    private static SpriteRenderer? _consoleRenderer;

    /// <summary>Há corpo registrado na prancheta ainda sem análise? (senão o botão fica com cadeado)</summary>
    public static bool HasSomethingToAnalyze() => Archive.KnownBodies().Any(b => !Archive.IsAnalyzed(b.id));

    /// <summary>Estação forense: canto inferior esquerdo da MedBay. Visível para todos.</summary>
    private static void EnsureConsole()
    {
        if (ShipStatus.Instance == null) return;
        if (_console == null)
        {
            var med = ShipStatus.Instance.AllRooms.FirstOrDefault(r => r != null && r.RoomId == SystemTypes.MedBay);
            var sprite = RoleIcons.GetByName("Estacao");
            if (med == null || med.roomArea == null || sprite == null) return;
            var b = med.roomArea.bounds;
            var p = new Vector2(b.min.x + BloxConfig.FlameEstacaoX.Value, b.min.y + BloxConfig.FlameEstacaoY.Value);
            _console = new GameObject("TB_EstacaoForense");
            _console.transform.position = new Vector3(p.x, p.y, p.y / 1000f + 0.0008f);
            _console.transform.localScale = Vector3.one * 2.4f;
            _consoleRenderer = _console.AddComponent<SpriteRenderer>();
            _consoleRenderer.sprite = sprite;
            TurmaDoBloxPlugin.Logger.LogInfo($"Estação forense criada na MedBay em ({p.x:0.0}, {p.y:0.0}).");
        }
        // Contorno amarelo, como os consoles do jogo, quando o FLAME pode usar.
        if (_consoleRenderer != null)
        {
            var glow = LocalIsFlame() && NearConsole() && HasSomethingToAnalyze();
            var want = RoleIcons.GetByName(glow ? "EstacaoContorno" : "Estacao");
            if (want != null && _consoleRenderer.sprite != want) _consoleRenderer.sprite = want;
        }
    }

    private static bool NearConsole() => NearConsole(ConsoleRange);

    private static bool NearConsole(float range)
    {
        var me = PlayerControl.LocalPlayer;
        return _console != null && me != null && Vector2.Distance(me.GetTruePosition(), _console.transform.position) <= range;
    }

    private static void OpenConsolePanel()
    {
        var hud = HudManager.Instance;
        if (hud == null || hud.TaskPanel == null) return;
        if (_consolePanel == null)
        {
            _consolePanel = new BloxPanel(hud.transform, hud.TaskPanel.taskText, new Vector2(7.6f, 4.8f), Loc.T("ANÁLISE DE DNA", "DNA ANALYSIS"), new Vector3(0, 0, -5f));
            _consolePanel.UseArt(RoleIcons.GetByName("JanelaTarefa"));
        }
        _consolePanel.SetTitle(Loc.T("ANÁLISE DE DNA", "DNA ANALYSIS"));
        Fill(_consolePanel, interactive: true);
        _consolePanel.Open();
    }

    private static void StartAnalysis(byte victim)
    {
        if (Archive.IsAnalyzed(victim) || _analyzing.ContainsKey(victim)) return;
        _analyzing[victim] = Time.time + AnalysisSeconds;
        if (_consolePanel != null) Fill(_consolePanel, interactive: true);
    }

    private static void FinishAnalyses()
    {
        foreach (var (victim, end) in _analyzing.ToList())
        {
            if (Time.time < end) continue;
            _analyzing.Remove(victim);
            var killer = Archive.KillerOf(victim);
            if (killer is byte k && Blood.TryGetValue(k, out var color) && Archive.Analyze(victim, color))
                Toast.Show(Loc.T($"DNA analisado: sangue {ColorLabel(color)} encontrado no corpo.", $"DNA analyzed: {ColorLabel(color)} blood found on the body."));
            else
                Toast.Show(Loc.T("Amostra contaminada: não foi possível analisar.", "Contaminated sample: could not be analyzed."));
            if (_consolePanel != null && _consolePanel.IsOpen) Fill(_consolePanel, interactive: true);
        }
    }

    private static int _cardPage;

    /// <summary>
    /// Monta a prancheta em cartões: tripulante liso na cor da vítima, nome, "Local do crime" e DNA.
    /// Computador da MedBay: com botão "Investigar". Reunião: só leitura.
    /// </summary>
    public static void Fill(BloxPanel panel, bool interactive)
    {
        panel.ClearRows();
        var size = panel.Size;
        var bodies = Archive.KnownBodies();
        const int perPage = 3;
        var pages = System.Math.Max(1, (bodies.Count + perPage - 1) / perPage);
        if (_cardPage >= pages) _cardPage = 0;

        if (bodies.Count == 0)
        {
            panel.AddTextAt(Loc.T("<i>Nenhum corpo registrado ainda.</i>\n<size=80%>Encontre um corpo ou espere uma reunião.</size>", "<i>No bodies logged yet.</i>\n<size=80%>Find a body or wait for a meeting.</size>"),
                new Vector2(0, 0.4f), new Vector2(size.x - 1f, 1.2f), 2f);
        }
        var cardW = (size.x - 0.8f) / perPage;
        var cardH = 2.75f;
        var top = size.y / 2 - 0.75f;
        var bodySprite = RoleIcons.GetByName("Tripulante");
        var detail = RoleIcons.GetByName("TripulanteDetalhe");

        var shown = bodies.Skip(_cardPage * perPage).Take(perPage).ToList();
        for (var i = 0; i < shown.Count; i++)
        {
            var (id, name, hex, room) = shown[i];
            var cx = -size.x / 2 + 0.4f + cardW * (i + 0.5f);
            var cy = top - cardH / 2;
            panel.AddBox(new Vector2(cx, cy), new Vector2(cardW - 0.15f, cardH), new Color(0.13f, 0.22f, 0.24f, 0.95f));

            // Tripulante liso na cor da vítima (sem chapéu/roupa).
            var color = ColorOf(id);
            panel.AddImage(bodySprite, color, new Vector2(cx, cy + 0.65f), 1.05f, 7);
            panel.AddImage(detail, Color.white, new Vector2(cx, cy + 0.65f), 1.05f, 8);

            panel.AddTextAt($"<color={hex}><b>{name}</b></color>", new Vector2(cx, cy - 0.05f), new Vector2(cardW - 0.3f, 0.35f), 1.7f);
            panel.AddTextAt($"<size=75%>{Loc.T("Local do crime:", "Crime scene:")}</size>\n<b>{room}</b>", new Vector2(cx, cy - 0.5f), new Vector2(cardW - 0.3f, 0.55f), 1.5f);

            var dnaY = cy - 1.05f;
            if (Archive.AnalysisOf(id) is byte c)
                panel.AddTextAt($"DNA: {ColorLabel(c)}", new Vector2(cx, dnaY), new Vector2(cardW - 0.3f, 0.35f), 1.6f);
            else if (_analyzing.ContainsKey(id))
                panel.AddTextAt(Loc.T("<i>analisando DNA...</i>", "<i>analyzing DNA...</i>"), new Vector2(cx, dnaY), new Vector2(cardW - 0.3f, 0.35f), 1.5f);
            else if (interactive)
            {
                var v = id;
                panel.AddButtonAt(Loc.T("Investigar", "Investigate"), new Vector2(cx, dnaY), new Vector2(cardW - 0.5f, 0.36f), new Color(0.2f, 0.55f, 0.85f), () => StartAnalysis(v));
            }
            else
                panel.AddTextAt(Loc.T("<i>DNA não analisado</i>", "<i>DNA not analyzed</i>"), new Vector2(cx, dnaY), new Vector2(cardW - 0.3f, 0.35f), 1.4f);
        }

        if (pages > 1)
            panel.AddButtonAt(Loc.T("Página", "Page") + $" {_cardPage + 1}/{pages}  ›", new Vector2(size.x / 2 - 1.3f, top + 0.35f), new Vector2(1.9f, 0.32f),
                new Color(0.4f, 0.4f, 0.45f), () => { _cardPage = (_cardPage + 1) % pages; Fill(panel, interactive); });

        // Amostras de jogadores (coletadas com "Coletar", em qualquer lugar), em uma linha resumida.
        var samples = Archive.Samples.Where(s => !s.Suspeita).ToList();
        var line = samples.Count == 0 ? Loc.T("<i>Amostras: chegue perto de alguém e use Coletar.</i>", "<i>Samples: get close to someone and use Collect.</i>")
            : Loc.T("Amostras: ", "Samples: ") + string.Join("   ", samples.Take(4).Select(s => $"{s.Origem} {ColorLabel(s.BloodColor)} ({ShortMatch(s)})"));
        panel.AddTextAt(line, new Vector2(0, -size.y / 2 + 0.75f), new Vector2(size.x - 0.6f, 0.35f), 1.4f);
        panel.SetFooter(Loc.T("<size=80%>Cada pessoa tem um DNA único: igual ao do crime = foi ela.</size>", "<size=80%>Everyone has unique DNA: matches the crime = it was them.</size>"));
    }

    private static Color ColorOf(byte playerId)
    {
        var info = GameData.Instance.GetPlayerById(playerId);
        var c = info != null ? info.DefaultOutfit.ColorId : 0;
        return c >= 0 && c < Palette.PlayerColors.Length ? (Color)Palette.PlayerColors[c] : Color.white;
    }

    private static string ShortMatch(BloodSample s) => Archive.MatchesFor(s).Count > 0 ? Loc.T("<color=#FF5050><b>ASSASSINO</b></color>", "<color=#FF5050><b>KILLER</b></color>") : Loc.T("não bate", "no match");

    // ---------- Coletar (jogador na MedBay) ----------
    private static PlayerControl? FindPlayerToSample()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null) return null;
        var pos = me.GetTruePosition(); // coleta em qualquer lugar do mapa
        PlayerControl? best = null; var bestD = BloxConfig.FlameAlcance.Value;
        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (pc == null || pc == me || pc.Data == null || pc.Data.IsDead || pc.Data.Disconnected) continue;
            if (Archive.Samples.Any(s => !s.Suspeita && s.Origem == pc.Data.PlayerName)) continue;
            var d = Vector2.Distance(pos, pc.GetTruePosition());
            if (d <= bestD) { bestD = d; best = pc; }
        }
        return best;
    }

    private static void CollectFromPlayer()
    {
        var pc = FindPlayerToSample();
        if (pc == null || !Blood.TryGetValue(pc.PlayerId, out var color)) { Toast.Show(Loc.T("Não foi possível coletar.", "Could not collect.")); return; }
        var sample = new BloodSample(pc.Data.PlayerName, color, false, null);
        Archive.AddSample(sample);
        Toast.Show(Loc.T("Amostra de ", "Sample from ") + $"{pc.Data.PlayerName}: {ColorLabel(color)} — {MatchText(sample)}");
    }

    private static string MatchText(BloodSample s)
    {
        var m = Archive.MatchesFor(s);
        if (m.Count == 0) return Loc.T("não compatível", "no match");
        var names = m.Select(id => GameData.Instance.GetPlayerById(id)?.PlayerName ?? "?");
        return Loc.T("<color=#FF5050><b>MESMO DNA DO CRIME</b></color>", "<color=#FF5050><b>SAME DNA AS THE CRIME</b></color>") + $" ({string.Join(", ", names)})";
    }

    private static string ColorLabel(byte c)
    {
        var (_, hex) = BloodPalette.Colors[c % BloodPalette.Colors.Length];
        return $"<color={hex}>{BloodPalette.Name(c)}</color>";
    }

    public static string ColorHex(int colorId)
    {
        if (colorId < 0 || colorId >= Palette.PlayerColors.Length) return "#FFFFFF";
        Color32 c = Palette.PlayerColors[colorId];
        return $"#{c.r:X2}{c.g:X2}{c.b:X2}";
    }

    /// <summary>Troca de função no Jogar Livre: some com a interface, mas mantém o arquivo (corpos e amostras).</summary>
    public override void OnRoleSwitch()
    {
        _consolePanel?.Close();
        _analyzing.Clear();
    }

    public override void OnMatchEnd()
    {
        Archive.Clear();
        Blood.Clear();
        _analyzing.Clear();
        _collectButton.Destroy();
        _consoleButton.Destroy();
        _consolePanel?.Destroy(); _consolePanel = null;
        if (_console != null) Object.Destroy(_console);
        _console = null;
    }
}
