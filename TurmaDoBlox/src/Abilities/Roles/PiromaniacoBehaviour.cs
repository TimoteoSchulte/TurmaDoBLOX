using System.Collections.Generic;
using System.Linq;
using Reactor.Networking.Attributes;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;
using UnityEngine;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// PIROMANÍACO (impostor, laranja).
/// 1) Eliminação incendiária: SÓ na animação de morte que a VÍTIMA vê (a tela cheia do Among Us),
///    aparece um lança-chamas soltando fogo em cima dela. Puramente visual: a eliminação em si continua
///    a do jogo (alcance, recarga, corpo, relatório). Ver PiromaniacoPatches.
/// 2) Incêndio falso: escolhe uma sala no mapa; a sala fica coberta de chamas falsas por um tempo.
///    Quem estiver dentro ou perto fica com a visão prejudicada. Não mata ninguém e acaba sozinho.
/// </summary>
public sealed class PiromaniacoBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Piromaniaco;
    public const string FireKey = "piromaniaco.incendio_falso";
    private const float NearDistance = 1.5f;

    private sealed class Fire
    {
        public SystemTypes Room;
        public byte Caster;
        public float Start, End;
        public GameObject Root = null!;
        public readonly List<(SpriteRenderer sr, float phase, float size)> Flames = new();
    }

    private static readonly List<Fire> Fires = new();
    private static bool _mapOpenedByPiro;
    private readonly BloxButton _button;

    public PiromaniacoBehaviour()
    {
        _button = new BloxButton(FireKey, () => Loc.T("Incêndio", "Fire"), () => RoleIcons.GetButton("Incendio"),
            () => BloxConfig.PiroRecargaIncendio.Value, LocalIsPiro, () => !GameQueries.InMeeting, OpenMap) { StartCooldownOnClick = false };
    }

    public static bool LocalIsPiro()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Piromaniaco;
    }

    public override void Update(float deltaTime)
    {
        _button.Update();
        if (_mapOpenedByPiro && RoomPicker.IsOpen && (!LocalIsPiro() || GameQueries.InMeeting)) CloseMap();
        UpdateFires();
        KillFlameFx.Tick();
    }

    // ---------- escolha da sala ----------
    private static void OpenMap()
    {
        _mapOpenedByPiro = true;
        RoomPicker.Show(Loc.T("INCÊNDIO FALSO: QUAL SALA?", "FAKE FIRE: WHICH ROOM?"),
            Loc.T("<size=85%>Amarelo = você. A sala escolhida pega fogo (de mentira) e atrapalha a visão de quem estiver perto.</size>", "<size=85%>Yellow = you. The chosen room catches (fake) fire and blurs the vision of anyone nearby.</size>"),
            new Color(0.85f, 0.42f, 0.05f), room =>
            {
                _mapOpenedByPiro = false;
                var me = PlayerControl.LocalPlayer;
                if (me == null || !LocalIsPiro()) return;
                RpcFireRequest(me, (byte)room);
                CooldownManager.Start(me.PlayerId, FireKey, Time.time, BloxConfig.PiroRecargaIncendio.Value);
                Toast.Show(Loc.T("Incêndio falso em", "Fake fire in") + $" <b>{MapQueries.RoomName(room)}</b>!");
            });
    }

    private static void CloseMap() { if (_mapOpenedByPiro) RoomPicker.Close(); _mapOpenedByPiro = false; }

    // ---------- RPCs ----------
    [MethodRpc((uint)BloxRpcId.PiroFireRequest)]
    public static void RpcFireRequest(PlayerControl sender, byte room)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || sender.Data == null || sender.Data.IsDead || GameQueries.InMeeting) return;
        if (PlayerStateManager.RoleOf(sender.PlayerId) != RoleId.Piromaniaco) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + FireKey, Time.time)) return;
        if (ShipStatus.Instance == null || !ShipStatus.Instance.AllRooms.Any(r => r != null && r.RoomId == (SystemTypes)room)) return;
        CooldownManager.Start(sender.PlayerId, "host." + FireKey, Time.time, BloxConfig.PiroRecargaIncendio.Value - 0.5f);
        RpcFire(PlayerControl.LocalPlayer, sender.PlayerId, room, BloxConfig.PiroDuracaoIncendio.Value);
    }

    [MethodRpc((uint)BloxRpcId.PiroFire)]
    public static void RpcFire(PlayerControl sender, byte caster, byte room, float seconds)
    {
        if (!BloxRpc.FromHost(sender) || GameQueries.InMeeting || ShipStatus.Instance == null) return;
        var r = ShipStatus.Instance.AllRooms.FirstOrDefault(x => x != null && x.RoomId == (SystemTypes)room && x.roomArea != null);
        if (r == null) return;
        foreach (var old in Fires.Where(f => f.Room == r.RoomId).ToList()) Remove(old); // mesma sala: recomeça
        var fire = new Fire { Room = r.RoomId, Caster = caster, Start = Time.time, End = Time.time + Mathf.Clamp(seconds, 1f, 120f) };
        fire.Root = new GameObject("TB_IncendioFalso");
        SpawnFlames(fire, r.roomArea);
        Fires.Add(fire);
    }

    // ---------- chamas ----------
    private static void SpawnFlames(Fire fire, Collider2D area)
    {
        var sprite = RoleIcons.GetByName("Fogo");
        if (sprite == null) return;
        var b = area.bounds;
        // Mesmo desenho em todos os clientes (semente = sala).
        var rng = new System.Random((int)fire.Room * 7919);
        const float step = 0.85f;
        for (var x = b.min.x + step / 2; x < b.max.x; x += step)
            for (var y = b.min.y + step / 2; y < b.max.y; y += step)
            {
                if (fire.Flames.Count >= 60) return;
                var p = new Vector2(x + (float)(rng.NextDouble() - 0.5) * 0.5f, y + (float)(rng.NextDouble() - 0.5) * 0.5f);
                if (!area.OverlapPoint(p) || Physics2D.OverlapCircle(p, 0.15f, Constants.ShipOnlyMask) != null) continue;
                var go = new GameObject("Chama");
                go.transform.SetParent(fire.Root.transform, false);
                go.transform.position = new Vector3(p.x, p.y, p.y / 1000f - 0.002f); // no chão, na frente do piso
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = new Color(1, 1, 1, 0);
                fire.Flames.Add((sr, (float)rng.NextDouble() * 6.28f, 1.6f + (float)rng.NextDouble() * 1.4f));
            }
    }

    private static void UpdateFires()
    {
        var now = Time.time;
        var me = PlayerControl.LocalPlayer;
        var near = false;
        foreach (var f in Fires.ToList())
        {
            if (now >= f.End || f.Root == null) { Remove(f); continue; }
            // Acende em 0,6 s e apaga no último 1 s.
            var a = Mathf.Clamp01((now - f.Start) / 0.6f) * Mathf.Clamp01(f.End - now);
            foreach (var (sr, phase, size) in f.Flames)
            {
                if (sr == null) continue;
                var s = size * (1f + 0.12f * Mathf.Sin(now * 9f + phase));
                sr.transform.localScale = new Vector3(s, s * (1f + 0.15f * Mathf.Sin(now * 13f + phase * 2f)), 1);
                sr.color = new Color(1, 1, 1, a * (0.8f + 0.2f * Mathf.Sin(now * 7f + phase)));
            }
            if (me != null && me.Data != null && !me.Data.IsDead && me.PlayerId != f.Caster && IsNear(f.Room, me.GetTruePosition())) near = true;
        }
        VisionEffects.SetFireNear(near);
    }

    private static bool IsNear(SystemTypes room, Vector2 pos)
    {
        var r = ShipStatus.Instance != null ? ShipStatus.Instance.AllRooms.FirstOrDefault(x => x != null && x.RoomId == room && x.roomArea != null) : null;
        if (r == null) return false;
        if (r.roomArea.OverlapPoint(pos)) return true;
        return Vector2.Distance(r.roomArea.ClosestPoint(pos), pos) <= NearDistance;
    }

    private static void Remove(Fire f)
    {
        if (f.Root != null) Object.Destroy(f.Root);
        Fires.Remove(f);
    }

    private static void ClearFires()
    {
        foreach (var f in Fires.ToList()) Remove(f);
        VisionEffects.SetFireNear(false);
    }

    public override void OnMeetingStart() { ClearFires(); CloseMap(); KillFlameFx.Stop(); }
    public override void OnRoleSwitch() => CloseMap();

    public override void OnMatchEnd()
    {
        ClearFires();
        CloseMap();
        KillFlameFx.Stop();
        _button.Destroy();
    }
}

/// <summary>
/// Lança-chamas desenhado por cima da animação de morte (tela cheia) que a vítima vê.
/// Fica preso à tela da animação do jogo e some sozinho; não mexe no boneco de ninguém.
/// </summary>
public static class KillFlameFx
{
    private const float Duration = 2.4f;
    private static GameObject? _root;
    private static SpriteRenderer? _thrower;
    private static readonly List<(SpriteRenderer sr, float delay)> _puffs = new();
    private static float _start, _lastShow;
    private static bool _mirror;

    public static void Show(KillOverlay overlay, bool victimOnLeft)
    {
        if (overlay == null || Time.time - _lastShow < 0.5f) return; // o jogo pode chamar mais de uma versão
        _lastShow = Time.time;
        Stop();
        var fire = RoleIcons.GetByName("Fogo");
        var gun = RoleIcons.GetByName("LancaChamas");
        if (fire == null || gun == null) return;
        _mirror = victimOnLeft;
        _root = new GameObject("TB_LancaChamas") { layer = overlay.gameObject.layer };
        _root.transform.SetParent(overlay.transform, false);
        _root.transform.localPosition = new Vector3(0, 0, -1f); // z pequeno, na frente da animação

        var g = new GameObject("Arma") { layer = _root.layer };
        g.transform.SetParent(_root.transform, false);
        _thrower = g.AddComponent<SpriteRenderer>();
        _thrower.sprite = gun;
        _thrower.sortingOrder = 1000;
        _thrower.flipX = _mirror;
        for (var i = 0; i < 9; i++)
        {
            var p = new GameObject("Fogo") { layer = _root.layer };
            p.transform.SetParent(_root.transform, false);
            var sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = fire;
            sr.sortingOrder = 1001 + i;
            sr.color = new Color(1, 1, 1, 0);
            _puffs.Add((sr, i * 0.07f));
        }
        _start = Time.time;
        Tick();
    }

    public static void Tick()
    {
        if (_root == null) return;
        var t = Time.time - _start;
        if (t >= Duration) { Stop(); return; }
        var dir = _mirror ? -1f : 1f;
        var fade = Mathf.Clamp01((Duration - t) / 0.4f);
        if (_thrower != null)
        {
            // Entra pelo lado do assassino e treme enquanto atira.
            var slide = Mathf.Clamp01(t / 0.25f);
            _thrower.transform.localPosition = new Vector3(dir * (-2.6f + 0.9f * slide), -0.35f + 0.03f * Mathf.Sin(t * 60f), 0);
            _thrower.transform.localScale = Vector3.one * 4.2f;
            _thrower.color = new Color(1, 1, 1, fade);
        }
        for (var i = 0; i < _puffs.Count; i++)
        {
            var (sr, delay) = _puffs[i];
            if (sr == null) continue;
            var k = t - 0.25f - delay;
            if (k < 0) { sr.color = new Color(1, 1, 1, 0); continue; }
            // Cada labareda sai do bico e voa até a vítima, crescendo; depois fica queimando em cima dela.
            var travel = Mathf.Clamp01(k / 0.35f);
            var x = Mathf.Lerp(-0.9f, 0.6f + i * 0.28f, travel);
            var y = -0.3f + 0.25f * Mathf.Sin(k * 14f + i);
            var s = Mathf.Lerp(1.2f, 3.6f + 0.4f * Mathf.Sin(Time.time * 12f + i), travel);
            sr.transform.localPosition = new Vector3(dir * x, y, -0.01f * i);
            sr.transform.localScale = new Vector3(s, s * 1.1f, 1);
            sr.color = new Color(1, 1, 1, fade * 0.95f);
        }
    }

    public static void Stop()
    {
        if (_root != null) Object.Destroy(_root);
        _root = null; _thrower = null;
        _puffs.Clear();
    }
}
