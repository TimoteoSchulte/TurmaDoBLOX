using System.Collections.Generic;
using System.Linq;
using Reactor.Networking.Attributes;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;
using UnityEngine;
using NVec = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// GREEN (tripulante, verde-escuro).
/// 1) Armadilha de vinhas (uma habilidade só): coloca uma armadilha invisível para os outros. Quem pisar fica preso;
///    GREEN e o preso ficam congelados e conversam num chat privado. O preso vê "???" no lugar do GREEN.
///    Termina com "Soltar", por tempo, em reunião, ou se um dos dois morrer/sair.
/// 2) Fotossíntese: durante a sabotagem de oxigênio, +10 s no cronômetro (2 usos por partida).
/// Autoridade: o HOST valida tudo (dono, vida, recarga, usos) e transmite o resultado.
/// </summary>
public sealed class GreenBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Green;
    public const string TrapKey = "green.armadilha_vinhas";
    public const string ReleaseKey = "green.soltar";
    public const string PhotoKey = "green.fotossintese";
    public const string UnknownName = "???";

    // Estado conhecido por todos os clientes (vindo do host).
    private static readonly Dictionary<byte, Vector2> Traps = new();          // dono → posição
    private static readonly Dictionary<byte, byte> Sessions = new();          // dono → preso
    private static readonly Dictionary<byte, float> SessionEndsAt = new();    // só no host
    private static readonly Dictionary<byte, GameObject> Visuals = new();     // vinhas desenhadas
    private static int _photoUsesLocal;

    private readonly BloxButton _trapButton, _releaseButton, _photoButton;

    public GreenBehaviour()
    {
        _trapButton = new BloxButton(TrapKey, () => Loc.T("Armadilha", "Trap"), () => RoleIcons.GetButton("Armadilha"),
            () => BloxConfig.GreenRecargaArmadilha.Value,
            () => LocalIsGreen() && !LocalOwnsSession(),
            () => !Traps.ContainsKey(PlayerControl.LocalPlayer.PlayerId),
            () => { var p = PlayerControl.LocalPlayer.GetTruePosition(); RpcPlaceTrapRequest(PlayerControl.LocalPlayer, p.x, p.y); });

        _releaseButton = new BloxButton(ReleaseKey, () => Loc.T("Soltar", "Release"), () => RoleIcons.GetButton("Soltar"), () => 1f,
            () => LocalIsGreen() && LocalOwnsSession(), () => true,
            () => RpcReleaseRequest(PlayerControl.LocalPlayer));

        _photoButton = new BloxButton(PhotoKey, () => Loc.T("Fotossíntese", "Photosynthesis") + $" ({BloxConfig.GreenUsosFotossintese.Value - _photoUsesLocal})",
            () => RoleIcons.GetButton("Fotossintese"), () => 1f,
            () => LocalIsGreen() && _photoUsesLocal < BloxConfig.GreenUsosFotossintese.Value,
            () => GameQueries.IsOxygenSabotaged() && !LocalFrozen(),
            () => RpcPhotoRequest(PlayerControl.LocalPlayer), slot: 2);
    }

    public static bool LocalIsGreen()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Green;
    }

    private static bool LocalOwnsSession() => PlayerControl.LocalPlayer != null && Sessions.ContainsKey(PlayerControl.LocalPlayer.PlayerId);

    /// <summary>O jogador local está congelado por vinhas (dono ou preso)?</summary>
    public static bool LocalFrozen()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && IsFrozen(me.PlayerId);
    }

    public static bool IsFrozen(byte id) => Sessions.ContainsKey(id) || Sessions.ContainsValue(id);

    /// <summary>Sessão de chat em que o jogador local participa: (dono, preso).</summary>
    public static (byte owner, byte victim)? LocalSession()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null) return null;
        foreach (var (o, v) in Sessions) if (o == me.PlayerId || v == me.PlayerId) return (o, v);
        return null;
    }

    public override void Update(float deltaTime)
    {
        _trapButton.Update();
        _releaseButton.Update();
        _photoButton.Update();
        if (AmongUsClient.Instance.AmHost) HostTick();
    }

    // ================= HOST =================
    private static void HostTick()
    {
        if (GameQueries.InMeeting) return;
        // Armadilhas: alguém pisou?
        foreach (var (owner, pos) in Traps.ToList())
        {
            if (Sessions.ContainsKey(owner)) continue;
            var candidates = PlayerControl.AllPlayerControls.ToArray()
                .Where(pc => pc != null && pc.Data != null && !pc.Data.Disconnected)
                .Select(pc => { var p = pc.GetTruePosition(); return new TrapCandidate(pc.PlayerId, new NVec(p.x, p.y), !pc.Data.IsDead, pc.inVent); });
            var victim = VineLogic.FindVictim(new NVec(pos.x, pos.y), BloxConfig.GreenRaio.Value, owner, candidates);
            if (victim is byte v && !IsFrozen(v)) RpcVineStart(PlayerControl.LocalPlayer, owner, v);
        }
        // Sessões: tempo esgotado, morte ou desconexão encerram.
        foreach (var (owner, victim) in Sessions.ToList())
        {
            var o = GameData.Instance.GetPlayerById(owner);
            var v = GameData.Instance.GetPlayerById(victim);
            var gone = o == null || v == null || o.IsDead || v.IsDead || o.Disconnected || v.Disconnected;
            var timeout = SessionEndsAt.TryGetValue(owner, out var end) && Time.time >= end;
            if (gone || timeout) RpcVineEnd(PlayerControl.LocalPlayer, owner);
        }
    }

    private static bool SenderIsLiveGreen(PlayerControl sender) =>
        sender != null && sender.Data != null && !sender.Data.IsDead && PlayerStateManager.RoleOf(sender.PlayerId) == RoleId.Green;

    // ================= RPCs =================
    [MethodRpc((uint)BloxRpcId.GreenPlaceTrapRequest)]
    public static void RpcPlaceTrapRequest(PlayerControl sender, float x, float y)
    {
        if (!AmongUsClient.Instance.AmHost || !SenderIsLiveGreen(sender) || GameQueries.InMeeting) return;
        if (Traps.ContainsKey(sender.PlayerId) || Sessions.ContainsKey(sender.PlayerId)) return;
        // Posição precisa estar perto do GREEN (evita armadilha à distância).
        if (Vector2.Distance(sender.GetTruePosition(), new Vector2(x, y)) > 1.5f) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + TrapKey, Time.time)) return;
        CooldownManager.Start(sender.PlayerId, "host." + TrapKey, Time.time, BloxConfig.GreenRecargaArmadilha.Value - 0.5f);
        RpcTrapPlaced(PlayerControl.LocalPlayer, sender.PlayerId, x, y);
    }

    [MethodRpc((uint)BloxRpcId.GreenTrapPlaced)]
    public static void RpcTrapPlaced(PlayerControl sender, byte owner, float x, float y)
    {
        if (!BloxRpc.FromHost(sender)) return;
        Traps[owner] = new Vector2(x, y);
        // Só o próprio GREEN enxerga a armadilha.
        if (PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.PlayerId == owner)
            ShowVines(owner, new Vector2(x, y), 0.35f);
    }

    [MethodRpc((uint)BloxRpcId.GreenVineStart)]
    public static void RpcVineStart(PlayerControl sender, byte owner, byte victim)
    {
        if (!BloxRpc.FromHost(sender)) return;
        Traps.Remove(owner);
        HideVines(owner);
        Sessions[owner] = victim;
        if (AmongUsClient.Instance.AmHost) SessionEndsAt[owner] = Time.time + BloxConfig.GreenDuracao.Value;

        // Vinhas nos pés do preso: todos veem.
        var vpc = PlayerById(victim);
        if (vpc != null) ShowVines(owner, vpc.GetTruePosition(), 0.9f);

        var me = PlayerControl.LocalPlayer;
        if (me == null) return;
        if (me.PlayerId == owner)
        {
            var name = GameData.Instance.GetPlayerById(victim)?.PlayerName ?? "?";
            Toast.Show(Loc.T($"Você prendeu <b>{name}</b> nas vinhas! Use o chat para interrogar.", $"You trapped <b>{name}</b> in the vines! Use the chat to question them."));
            VineChat.Open();
        }
        else if (me.PlayerId == victim)
        {
            Toast.Show(Loc.T("Vinhas prenderam seus pés! Alguém quer falar com você pelo chat.", "Vines trapped your feet! Someone wants to talk to you in the chat."));
            VineChat.Open();
        }
    }

    [MethodRpc((uint)BloxRpcId.GreenReleaseRequest)]
    public static void RpcReleaseRequest(PlayerControl sender)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || !Sessions.ContainsKey(sender.PlayerId)) return;
        RpcVineEnd(PlayerControl.LocalPlayer, sender.PlayerId);
    }

    [MethodRpc((uint)BloxRpcId.GreenVineEnd)]
    public static void RpcVineEnd(PlayerControl sender, byte owner)
    {
        if (!BloxRpc.FromHost(sender)) return;
        EndSessionLocal(owner);
    }

    /// <summary>Mensagem do chat das vinhas. Vai pela rede, mas só dono e preso mostram.</summary>
    [MethodRpc((uint)BloxRpcId.GreenChat)]
    public static void RpcVineChat(PlayerControl sender, string text)
    {
        if (sender == null || string.IsNullOrWhiteSpace(text)) return;
        if (!IsFrozen(sender.PlayerId)) return;
        var session = LocalSession();
        if (session is not (byte owner, byte victim)) return;
        if (sender.PlayerId != owner && sender.PlayerId != victim) return;
        if (text.Length > 100) text = text.Substring(0, 100);
        // Para o preso, o GREEN não tem nome nem rosto.
        var hide = PlayerControl.LocalPlayer.PlayerId == victim && sender.PlayerId == owner;
        VineChat.Show(sender, text, hide);
    }

    [MethodRpc((uint)BloxRpcId.GreenPhotoRequest)]
    public static void RpcPhotoRequest(PlayerControl sender)
    {
        if (!AmongUsClient.Instance.AmHost || !SenderIsLiveGreen(sender)) return;
        var life = GameQueries.LifeSupport();
        if (life == null) return;
        var state = PlayerStateManager.Get(sender.PlayerId);
        state.UsesSpent.TryGetValue(PhotoKey, out var spent);
        if (!VineLogic.TryPhotosynthesis(life.IsActive, spent, BloxConfig.GreenUsosFotossintese.Value,
                life.Countdown, BloxConfig.GreenBonusOxigenio.Value, out var newCountdown)) return;
        life.Countdown = newCountdown;
        life.IsDirty = true; // o jogo sincroniza o cronômetro com todos
        state.UsesSpent[PhotoKey] = spent + 1;
        RpcPhotoUsed(PlayerControl.LocalPlayer, sender.PlayerId, (byte)(spent + 1));
    }

    [MethodRpc((uint)BloxRpcId.GreenPhotoUsed)]
    public static void RpcPhotoUsed(PlayerControl sender, byte green, byte usesSpent)
    {
        if (!BloxRpc.FromHost(sender)) return;
        if (PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.PlayerId == green)
        {
            _photoUsesLocal = usesSpent;
            Toast.Show(Loc.T($"Fotossíntese! +{BloxConfig.GreenBonusOxigenio.Value:0} segundos de oxigênio.", $"Photosynthesis! +{BloxConfig.GreenBonusOxigenio.Value:0} seconds of oxygen."));
        }
    }

    // ================= utilidades =================
    private static void EndSessionLocal(byte owner)
    {
        var wasInSession = LocalSession() is (byte o, _) && o == owner;
        Sessions.Remove(owner);
        SessionEndsAt.Remove(owner);
        HideVines(owner);
        if (wasInSession) { VineChat.Close(); Toast.Show(Loc.T("As vinhas soltaram.", "The vines let go.")); }
    }

    private static PlayerControl? PlayerById(byte id) =>
        PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(p => p != null && p.PlayerId == id);

    private static void ShowVines(byte owner, Vector2 pos, float alpha)
    {
        HideVines(owner);
        var sprite = RoleIcons.GetByName("Vinhas");
        if (sprite == null) return;
        var go = new GameObject("TB_Vinhas");
        go.transform.position = new Vector3(pos.x, pos.y, pos.y / 1000f + 0.003f);
        go.transform.localScale = Vector3.one * 1.6f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(1, 1, 1, alpha);
        Visuals[owner] = go;
    }

    private static void HideVines(byte owner)
    {
        if (Visuals.TryGetValue(owner, out var go) && go != null) Object.Destroy(go);
        Visuals.Remove(owner);
    }

    private static void ResetAll()
    {
        foreach (var o in Sessions.Keys.ToList()) EndSessionLocal(o);
        foreach (var o in Visuals.Keys.ToList()) HideVines(o);
        Traps.Clear();
        Sessions.Clear();
        SessionEndsAt.Clear();
    }

    public override void OnMeetingStart() => ResetAll(); // reuniões encerram armadilhas e interrogatórios

    public override void OnMatchEnd()
    {
        ResetAll();
        _photoUsesLocal = 0;
        _trapButton.Destroy(); _releaseButton.Destroy(); _photoButton.Destroy();
    }
}
