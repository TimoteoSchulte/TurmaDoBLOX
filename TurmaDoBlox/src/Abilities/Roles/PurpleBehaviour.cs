using System;
using System.Collections.Generic;
using System.Linq;
using Reactor.Networking.Attributes;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// PURPLE (impostor, roxo).
/// 1) Metamorfose: dentro de um portal, escolhe um jogador; passa a ter a aparência dele para todos
///    (mesma troca de aparência do Metamorfo do jogo). Volta ao normal por tempo ou na reunião.
/// 2) Controle: dentro de um portal, escolhe um jogador e controla o personagem dele. O PURPLE fica escondido no portal;
///    câmera e visão seguem o controlado; o movimento do PURPLE é enviado ao dono do personagem, que perde o controle.
///    Borda roxa nos dois. O PURPLE pode Matar usando o personagem controlado (host valida).
///    LIMITAÇÃO desta versão: usar as habilidades da função do controlado ainda não (andar e matar sim).
/// Autoridade: o HOST valida pedidos e transmite início/fim; tudo termina em reunião, morte ou desconexão.
/// </summary>
public sealed class PurpleBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Purple;
    public const string MorphKey = "purple.metamorfose";
    public const string ControlKey = "purple.controle";
    public const string ControlKillKey = "purple.controle_matar";

    // Estado vindo do host (todos os clientes).
    private static readonly Dictionary<byte, byte> Morphs = new();          // purple → alvo imitado
    private static readonly Dictionary<byte, byte> Controls = new();        // purple → controlado
    private static readonly Dictionary<byte, float> HostMorphEnds = new();  // só no host
    private static readonly Dictionary<byte, float> HostControlEnds = new();
    public static Vector2 ControlInput;                                     // direção recebida (no dono do controlado)
    private static Vector2 _lastSent;
    private static float _lastSentAt;

    private readonly BloxButton _morphButton, _controlButton, _endButton, _killButton;
    private static ScreenBorder? _border;
    private static bool _hudHidden;

    public PurpleBehaviour()
    {
        _morphButton = new BloxButton(MorphKey, () => Loc.T("Metamorfose", "Morph"), () => RoleIcons.GetButton("Metamorfose"),
            () => BloxConfig.PurpleRecargaMetamorfose.Value, () => LocalIsPurple() && LocalControlTarget() == null,
            () => PlayerControl.LocalPlayer.inVent, () => OpenPicker(true)) { StartCooldownOnClick = false };
        _controlButton = new BloxButton(ControlKey, () => Loc.T("Controle", "Control"), () => RoleIcons.GetButton("Controle"),
            () => BloxConfig.PurpleRecargaControle.Value, () => LocalIsPurple() && LocalControlTarget() == null,
            () => PlayerControl.LocalPlayer.inVent, () => OpenPicker(false), slot: 2) { StartCooldownOnClick = false };
        _endButton = new BloxButton("purple.encerrar", () => Loc.T("Encerrar", "Stop"), () => RoleIcons.GetButton("Controle"), () => 0.5f,
            () => LocalControlTarget() != null, () => true, () => RpcControlEndRequest(PlayerControl.LocalPlayer));
        _killButton = new BloxButton(ControlKillKey, () => Loc.T("Matar", "Kill"), () => HudManager.Instance?.KillButton?.graphic?.sprite, () => 1f,
            () => LocalControlTarget() != null, () => ControlKillTarget() != null,
            () => { if (ControlKillTarget() is PlayerControl v) RpcControlKillRequest(PlayerControl.LocalPlayer, v.PlayerId); }, slot: 2);
    }

    public static bool LocalIsPurple()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Purple;
    }

    /// <summary>Quem o PURPLE local está controlando (ou null).</summary>
    public static PlayerControl? LocalControlTarget()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && Controls.TryGetValue(me.PlayerId, out var t) ? PlayerById(t) : null;
    }

    /// <summary>Este computador move o personagem? (o próprio jogador, ou os bonecos do Jogar Livre, que são do host)</summary>
    public static bool OwnsLocally(PlayerControl pc) => pc.AmOwner || (pc.isDummy && AmongUsClient.Instance.AmHost);

    /// <summary>O personagem local está sendo controlado por um PURPLE?</summary>
    public static bool IsControlled(byte playerId) => Controls.ContainsValue(playerId);

    public static bool LocalIsControlling() => LocalControlTarget() != null;

    public override void Update(float deltaTime)
    {
        _morphButton.Update(); _controlButton.Update(); _endButton.Update(); _killButton.Update();
        if (_pickerOpenedByPurple && PlayerPicker.IsOpen && (!LocalIsPurple() || !PlayerControl.LocalPlayer.inVent || GameQueries.InMeeting))
        { PlayerPicker.Close(); _pickerOpenedByPurple = false; }

        ControllerTick();
        ControlledOwnerTick();
        if (AmongUsClient.Instance.AmHost) HostTick();
    }

    // ---------- lado do PURPLE que controla ----------
    private static void ControllerTick()
    {
        var target = LocalControlTarget();
        var me = PlayerControl.LocalPlayer;
        if (target == null || me == null) return;
        var hud = HudManager.Instance;
        // Câmera e visão acompanham o controlado.
        if (hud != null && hud.PlayerCam != null) hud.PlayerCam.SetTarget(target);
        if (me.lightSource != null) me.lightSource.transform.position = target.transform.position;
        // Envia a direção do joystick/teclado (só quando muda, ou a cada 0,15 s).
        var dir = hud != null && hud.joystick != null ? hud.joystick.DeltaL : Vector2.zero;
        if ((dir - _lastSent).sqrMagnitude > 0.01f || Time.time - _lastSentAt > 0.15f)
        {
            _lastSent = dir; _lastSentAt = Time.time;
            RpcControlInput(me, dir.x, dir.y);
        }
    }

    // ---------- lado do dono do personagem controlado ----------
    private static void ControlledOwnerTick()
    {
        foreach (var victimId in Controls.Values)
        {
            var pc = PlayerById(victimId);
            if (pc == null || !OwnsLocally(pc) || pc.MyPhysics == null) continue;
            pc.MyPhysics.SetNormalizedVelocity(ControlInput); // o patch de movimento troca a entrada local por esta
        }
        // Jogador controlado: sem botões enquanto durar.
        var me = PlayerControl.LocalPlayer;
        var controlled = me != null && IsControlled(me.PlayerId);
        var hud = HudManager.Instance;
        if (hud != null && controlled != _hudHidden)
        {
            hud.SetHudActive(!controlled);
            _hudHidden = controlled;
        }
        // Borda roxa: no PURPLE que controla e no controlado.
        var showBorder = controlled || LocalIsControlling();
        if (showBorder) (_border ??= new ScreenBorder()).Show(new Color(0.55f, 0.15f, 0.85f, 0.85f));
        else _border?.Hide();
    }

    private static PlayerControl? ControlKillTarget()
    {
        var target = LocalControlTarget();
        if (target == null) return null;
        var me = PlayerControl.LocalPlayer;
        var range = KillDistance();
        PlayerControl? best = null; var bestD = range;
        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (pc == null || pc == target || pc == me || pc.Data == null || pc.Data.IsDead || pc.Data.Disconnected || pc.inVent) continue;
            var d = Vector2.Distance(target.GetTruePosition(), pc.GetTruePosition());
            if (d <= bestD) { bestD = d; best = pc; }
        }
        return best;
    }

    private static float KillDistance()
    {
        var idx = GameOptionsManager.Instance.CurrentGameOptions.GetInt(AmongUs.GameOptions.Int32OptionNames.KillDistance);
        var dists = AmongUs.GameOptions.LegacyGameOptions.KillDistances;
        return idx >= 0 && idx < dists.Length ? dists[idx] : 1.0f;
    }

    // ---------- escolha do jogador (tela no estilo da votação; mortos não aparecem) ----------
    private static bool _pickerOpenedByPurple;

    private static void OpenPicker(bool morph)
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null) return;
        _pickerOpenedByPurple = true;
        PlayerPicker.Option? self = morph && Morphs.ContainsKey(me.PlayerId)
            ? new PlayerPicker.Option(me.PlayerId, me.Data.DefaultOutfit.ColorId, Loc.T("Minha aparência", "My own look")) : null;
        PlayerPicker.Show(morph ? Loc.T("METAMORFOSE: QUEM IMITAR?", "MORPH: WHO TO COPY?") : Loc.T("CONTROLE: QUEM CONTROLAR?", "CONTROL: WHO TO CONTROL?"), PlayerPicker.AlivePlayers(), id =>
        {
            _pickerOpenedByPurple = false;
            var p = PlayerControl.LocalPlayer;
            if (p == null || !p.inVent) return;
            if (morph) RpcMorphRequest(p, id); else RpcControlRequest(p, id);
            if (id != p.PlayerId)
                StartLocalCooldown(morph ? MorphKey : ControlKey, morph ? BloxConfig.PurpleRecargaMetamorfose.Value : BloxConfig.PurpleRecargaControle.Value);
        }, self);
    }

    private static void StartLocalCooldown(string key, float seconds)
    {
        var me = PlayerControl.LocalPlayer;
        if (me != null) CooldownManager.Start(me.PlayerId, key, Time.time, seconds);
    }

    // ================= HOST =================
    private static void HostTick()
    {
        foreach (var (purple, end) in HostMorphEnds.ToList())
        {
            if (Time.time < end) continue;
            HostMorphEnds.Remove(purple); // tira antes: se algo falhar, não repete a cada quadro
            RpcMorph(PlayerControl.LocalPlayer, purple, purple);
        }
        foreach (var (purple, victim) in Controls.ToList())
        {
            var p = GameData.Instance.GetPlayerById(purple);
            var v = GameData.Instance.GetPlayerById(victim);
            var gone = p == null || v == null || p.IsDead || v.IsDead || p.Disconnected || v.Disconnected;
            var timeout = HostControlEnds.TryGetValue(purple, out var end) && Time.time >= end;
            if (gone || timeout || GameQueries.InMeeting) RpcControlEnd(PlayerControl.LocalPlayer, purple);
        }
    }

    private static bool LivePurpleInPortal(PlayerControl sender) =>
        sender != null && sender.Data != null && !sender.Data.IsDead && sender.inVent && !GameQueries.InMeeting &&
        PlayerStateManager.RoleOf(sender.PlayerId) == RoleId.Purple;

    // ================= RPCs: Metamorfose =================
    [MethodRpc((uint)BloxRpcId.PurpleMorphRequest)]
    public static void RpcMorphRequest(PlayerControl sender, byte target)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null) return;
        if (target == sender.PlayerId) { RpcMorph(PlayerControl.LocalPlayer, sender.PlayerId, sender.PlayerId); return; } // voltar
        if (!LivePurpleInPortal(sender) || PlayerById(target) == null || Controls.ContainsKey(sender.PlayerId)) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + MorphKey, Time.time)) return;
        CooldownManager.Start(sender.PlayerId, "host." + MorphKey, Time.time, BloxConfig.PurpleRecargaMetamorfose.Value - 0.5f);
        RpcMorph(PlayerControl.LocalPlayer, sender.PlayerId, target);
    }

    [MethodRpc((uint)BloxRpcId.PurpleMorph)]
    public static void RpcMorph(PlayerControl sender, byte purple, byte target)
    {
        if (!BloxRpc.FromHost(sender)) return;
        var p = PlayerById(purple);
        var t = PlayerById(target);
        if (p == null || t == null) return;
        ApplyLook(p, t); // troca a roupa/cor/nome visível em todos os clientes
        if (purple == target)
        {
            Morphs.Remove(purple); HostMorphEnds.Remove(purple);
        }
        else
        {
            Morphs[purple] = target;
            if (AmongUsClient.Instance.AmHost) HostMorphEnds[purple] = Time.time + BloxConfig.PurpleDuracaoMetamorfose.Value;
            if (p.AmOwner) Toast.Show(Loc.T($"Metamorfose: agora você parece <b>{t.Data.PlayerName}</b>. Saia do portal.", $"Morph: you now look like <b>{t.Data.PlayerName}</b>. Leave the portal."));
        }
    }

    // ================= RPCs: Controle =================
    [MethodRpc((uint)BloxRpcId.PurpleControlRequest)]
    public static void RpcControlRequest(PlayerControl sender, byte target)
    {
        if (!AmongUsClient.Instance.AmHost || !LivePurpleInPortal(sender)) return;
        var t = PlayerById(target);
        if (t == null || t == sender || t.Data == null || t.Data.IsDead || t.inVent) return;
        if (Controls.ContainsKey(sender.PlayerId) || IsControlled(target) || Controls.ContainsKey(target)) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + ControlKey, Time.time)) return;
        CooldownManager.Start(sender.PlayerId, "host." + ControlKey, Time.time, BloxConfig.PurpleRecargaControle.Value - 0.5f);
        RpcControlStart(PlayerControl.LocalPlayer, sender.PlayerId, target);
    }

    [MethodRpc((uint)BloxRpcId.PurpleControlStart)]
    public static void RpcControlStart(PlayerControl sender, byte purple, byte target)
    {
        if (!BloxRpc.FromHost(sender)) return;
        Controls[purple] = target;
        ControlInput = Vector2.zero;
        if (AmongUsClient.Instance.AmHost) HostControlEnds[purple] = Time.time + BloxConfig.PurpleDuracaoControle.Value;
        var me = PlayerControl.LocalPlayer;
        if (me == null) return;
        if (me.PlayerId == purple) Toast.Show(Loc.T($"Controlando <b>{PlayerById(target)?.Data.PlayerName}</b>! Ande com o personagem dele.", $"Controlling <b>{PlayerById(target)?.Data.PlayerName}</b>! Walk with their character."));
        else if (me.PlayerId == target) Toast.Show(Loc.T("Alguém está controlando você!", "Someone is controlling you!"));
    }

    [MethodRpc((uint)BloxRpcId.PurpleControlInput)]
    public static void RpcControlInput(PlayerControl sender, float x, float y)
    {
        if (sender == null || !Controls.TryGetValue(sender.PlayerId, out var victim)) return;
        var pc = PlayerById(victim);
        if (pc == null || !OwnsLocally(pc)) return; // só o dono do personagem precisa da direção
        ControlInput = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    [MethodRpc((uint)BloxRpcId.PurpleControlKillRequest)]
    public static void RpcControlKillRequest(PlayerControl sender, byte victim)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || GameQueries.InMeeting) return;
        if (!Controls.TryGetValue(sender.PlayerId, out var puppetId)) return;
        var puppet = PlayerById(puppetId);
        var v = PlayerById(victim);
        if (puppet == null || v == null || v == sender || v.Data == null || v.Data.IsDead || v.inVent) return;
        if (Vector2.Distance(puppet.GetTruePosition(), v.GetTruePosition()) > KillDistance() + 0.3f) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + ControlKillKey, Time.time)) return;
        CooldownManager.Start(sender.PlayerId, "host." + ControlKillKey, Time.time, 1f);
        puppet.RpcMurderPlayer(v, true); // o corpo e a morte são do personagem controlado
    }

    [MethodRpc((uint)BloxRpcId.PurpleControlEndRequest)]
    public static void RpcControlEndRequest(PlayerControl sender)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || !Controls.ContainsKey(sender.PlayerId)) return;
        RpcControlEnd(PlayerControl.LocalPlayer, sender.PlayerId);
    }

    [MethodRpc((uint)BloxRpcId.PurpleControlEnd)]
    public static void RpcControlEnd(PlayerControl sender, byte purple)
    {
        if (!BloxRpc.FromHost(sender)) return;
        EndControlLocal(purple);
    }

    private static void EndControlLocal(byte purple)
    {
        if (!Controls.TryGetValue(purple, out var victim)) return;
        Controls.Remove(purple);
        HostControlEnds.Remove(purple);
        ControlInput = Vector2.zero;
        var me = PlayerControl.LocalPlayer;
        if (me == null) return;
        var v = PlayerById(victim);
        if (v != null && OwnsLocally(v) && v.MyPhysics != null) v.MyPhysics.SetNormalizedVelocity(Vector2.zero);
        if (me.PlayerId == purple)
        {
            var hud = HudManager.Instance;
            if (hud != null && hud.PlayerCam != null) hud.PlayerCam.SetTarget(me);
            if (me.lightSource != null) me.lightSource.transform.localPosition = Vector3.zero;
            Toast.Show(Loc.T("Controle terminou.", "Control ended."));
        }
        else if (me.PlayerId == victim) Toast.Show(Loc.T("Você recuperou o controle.", "You got your control back."));
    }

    /// <summary>
    /// Aparência de <paramref name="look"/> no personagem <paramref name="who"/> (ou a própria, se forem o mesmo).
    /// Usa a troca de roupa direta do jogo (a do Metamorfo original exige a função original e dava erro).
    /// </summary>
    private static void ApplyLook(PlayerControl who, PlayerControl look)
    {
        if (who == null || look == null || who.Data == null || look.Data == null) return;
        try
        {
            if (who == look) who.RawSetOutfit(who.Data.DefaultOutfit, PlayerOutfitType.Default);
            else who.RawSetOutfit(look.Data.DefaultOutfit, PlayerOutfitType.Shapeshifted);
        }
        catch (Exception e) { TurmaDoBloxPlugin.Logger.LogError($"Metamorfose: {e.Message}"); }
    }

    // ================= utilidades =================
    private static PlayerControl? PlayerById(byte id) =>
        PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(p => p != null && p.PlayerId == id);

    private static void ResetAll()
    {
        foreach (var p in Controls.Keys.ToList()) EndControlLocal(p);
        foreach (var (purple, _) in Morphs.ToList()) { var p = PlayerById(purple); if (p != null) ApplyLook(p, p); }
        Morphs.Clear(); Controls.Clear(); HostMorphEnds.Clear(); HostControlEnds.Clear();
        _border?.Hide();
        if (_hudHidden && HudManager.Instance != null) { HudManager.Instance.SetHudActive(true); _hudHidden = false; }
    }

    public override void OnMeetingStart() => ResetAll(); // reunião desfaz metamorfose e controle

    public override void OnRoleSwitch() { ResetAll(); if (_pickerOpenedByPurple) PlayerPicker.Close(); }

    public override void OnMatchEnd()
    {
        ResetAll();
        if (_pickerOpenedByPurple) PlayerPicker.Close();
        _morphButton.Destroy(); _controlButton.Destroy(); _endButton.Destroy(); _killButton.Destroy();
    }
}
