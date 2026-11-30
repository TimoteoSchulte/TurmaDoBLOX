using System.Collections.Generic;
using System.Linq;
using Reactor.Networking.Attributes;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;
using UnityEngine;
using NVec = System.Numerics.Vector2;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// INJUSTICEIRO (impostor, vermelho) — rival do SENSEI.
/// 1) Passos silenciosos: não deixa pegadas (SenseiBehaviour.LeavesFootprints o exclui).
/// 2) Rastros falsos: abre um mapa do The Skeld e escolhe um destino. A partir de onde ele está, um "andarilho"
///    invisível caminha pelos corredores até lá, na velocidade de um jogador, e alimenta o MESMO sistema de pegadas
///    do SENSEI (mesmo desenho, espaçamento, tempo e comprimento). O SENSEI não consegue diferenciar.
///    Todos os clientes calculam o mesmo caminho (determinístico); só o SENSEI desenha.
/// </summary>
public sealed class InjusticeiroBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Injusticeiro;
    public const string FakeKey = "injusticeiro.rastros_falsos";
    private const int SourceBase = 1000;

    private sealed class FakeTrail { public int Source; public PathWalker Walker = null!; public float Start; }
    private static readonly List<FakeTrail> Trails = new();
    private static int _nextId = 1; // só o host

    private readonly BloxButton _button;

    public InjusticeiroBehaviour()
    {
        _button = new BloxButton(FakeKey, () => Loc.T("Rastros", "Trails"), () => RoleIcons.GetButton("RastrosFalsos"),
            () => BloxConfig.InjRecarga.Value, LocalIsInjusticeiro, () => !GameQueries.InMeeting, OpenMap) { StartCooldownOnClick = false };
    }

    public static bool LocalIsInjusticeiro()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Injusticeiro;
    }

    public override void Update(float deltaTime)
    {
        _button.Update();
        if (_mapOpenedByInj && RoomPicker.IsOpen && (!LocalIsInjusticeiro() || GameQueries.InMeeting)) { RoomPicker.Close(); _mapOpenedByInj = false; }

        // Andarilhos invisíveis: só o SENSEI desenha as pegadas.
        var draw = SenseiBehaviour.LocalIsSensei() && !GameQueries.InMeeting;
        for (var i = Trails.Count - 1; i >= 0; i--)
        {
            var t = Trails[i];
            var elapsed = Time.time - t.Start;
            if (draw)
            {
                var p = t.Walker.PositionAt(elapsed);
                FootprintSystem.Observe(t.Source, new Vector2(p.X, p.Y));
            }
            if (t.Walker.Finished(elapsed)) Trails.RemoveAt(i); // a trilha some sozinha com o tempo, igual às reais
        }
    }

    // ---------- mapa ----------
    private static bool _mapOpenedByInj;

    private static void OpenMap()
    {
        _mapOpenedByInj = true;
        RoomPicker.Show(Loc.T("RASTROS FALSOS: PARA ONDE?", "FAKE TRAILS: WHERE TO?"),
            Loc.T("<size=85%>Amarelo = você. As pegadas falsas saem daqui e andam pelos corredores.</size>", "<size=85%>Yellow = you. The fake footprints start here and walk through the halls.</size>"),
            new Color(0.62f, 0.1f, 0.1f), room => { _mapOpenedByInj = false; Choose(room); });
    }

    private static void Choose(SystemTypes room)
    {
        RpcFakeTrailRequest(PlayerControl.LocalPlayer, (byte)room);
        var me = PlayerControl.LocalPlayer;
        if (me != null) CooldownManager.Start(me.PlayerId, FakeKey, Time.time, BloxConfig.InjRecarga.Value);
        Toast.Show(Loc.T("Rastros falsos indo para", "Fake trails heading to") + $" <b>{MapQueries.RoomName(room)}</b>.");
    }

    // ---------- RPCs ----------
    [MethodRpc((uint)BloxRpcId.InjFakeTrailRequest)]
    public static void RpcFakeTrailRequest(PlayerControl sender, byte room)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || sender.Data == null || sender.Data.IsDead || GameQueries.InMeeting) return;
        if (PlayerStateManager.RoleOf(sender.PlayerId) != RoleId.Injusticeiro) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + FakeKey, Time.time)) return;
        if (ShipStatus.Instance == null || !ShipStatus.Instance.AllRooms.Any(r => r != null && r.RoomId == (SystemTypes)room)) return;
        CooldownManager.Start(sender.PlayerId, "host." + FakeKey, Time.time, BloxConfig.InjRecarga.Value - 0.5f);
        var start = sender.GetTruePosition(); // posição no host (autoridade)
        RpcFakeTrail(PlayerControl.LocalPlayer, _nextId++, start.x, start.y, room);
    }

    [MethodRpc((uint)BloxRpcId.InjFakeTrail)]
    public static void RpcFakeTrail(PlayerControl sender, int id, float x, float y, byte room)
    {
        if (!BloxRpc.FromHost(sender) || ShipStatus.Instance == null) return;
        var target = ShipStatus.Instance.AllRooms.FirstOrDefault(r => r != null && r.RoomId == (SystemTypes)room);
        if (target == null || target.roomArea == null) return;
        var path = WalkGrid.Path(new Vector2(x, y), target.roomArea.bounds.center);
        if (path == null || path.Count < 2) return;
        var speed = 2.5f * GameOptionsManager.Instance.CurrentGameOptions.GetFloat(AmongUs.GameOptions.FloatOptionNames.PlayerSpeedMod);
        Trails.Add(new FakeTrail
        {
            Source = SourceBase + id,
            Walker = new PathWalker(path, speed, BloxConfig.InjDistanciaMax.Value),
            Start = Time.time,
        });
    }

    public override void OnMeetingStart() { Trails.Clear(); CloseMap(); }
    public override void OnRoleSwitch() => CloseMap();
    private static void CloseMap() { if (_mapOpenedByInj) RoomPicker.Close(); _mapOpenedByInj = false; }

    public override void OnMatchEnd()
    {
        Trails.Clear();
        _nextId = 1;
        WalkGrid.Reset();
        CloseMap();
        _button.Destroy();
    }
}
