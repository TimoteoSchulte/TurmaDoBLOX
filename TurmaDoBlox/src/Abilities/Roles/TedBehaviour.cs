using System.Linq;
using System.Text.RegularExpressions;
using Reactor.Networking.Attributes;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Networking;
using TurmaDoBlox.Roles;
using UnityEngine;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// TED (impostor, marrom) — o ursinho.
/// 1) Tarefas falsas: TED pode abrir e fazer as tarefas falsas de impostor (scanner, meteoros, escudos...).
///    Concluir uma tarefa só marca na tela dele: nada vai para a rede, então a barra de tarefas da tripulação
///    nunca anda (ver TedPatches). Uma das tarefas fica em VERMELHO na lista dele: é a "prova de inocência".
/// 2) Sono profundo (ZZZ): escolhe um jogador vivo, que fica com a visão prejudicada por exatamente 5 segundos.
///    O host valida e avisa todos; o efeito acaba sozinho. Não elimina nem imobiliza.
/// </summary>
public sealed class TedBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Ted;
    public const string ZzzKey = "ted.sono_profundo";
    /// <summary>Definido no design: exatamente 5 segundos.</summary>
    public const float ZzzDuration = 5f;

    /// <summary>Tarefas que aparecem para os outros (animação visível): a melhor "prova".</summary>
    private static readonly string[] VisualTasks = { "SubmitScan", "ClearAsteroids", "PrimeShields", "EmptyGarbage", "EmptyChute" };

    private static uint? _redTaskId;
    private static bool _pickerOpenedByTed;
    private readonly BloxButton _button;

    public TedBehaviour()
    {
        _button = new BloxButton(ZzzKey, "ZZZ", () => RoleIcons.GetButton("ZZZ"),
            () => BloxConfig.TedRecargaZzz.Value, LocalIsTed, () => !GameQueries.InMeeting, OpenPicker) { StartCooldownOnClick = false };
    }

    public static bool LocalIsTed()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Ted;
    }

    /// <summary>TED (vivo ou morto) — para as tarefas falsas continuarem só locais.</summary>
    public static bool LocalRoleIsTed()
    {
        var me = PlayerControl.LocalPlayer;
        return me != null && PlayerStateManager.RoleOf(me.PlayerId) == RoleId.Ted;
    }

    public override void Update(float deltaTime)
    {
        _button.Update();
        VisionEffects.Tick();
        if (_pickerOpenedByTed && PlayerPicker.IsOpen && (!LocalIsTed() || GameQueries.InMeeting)) { PlayerPicker.Close(); _pickerOpenedByTed = false; }
        if (LocalRoleIsTed()) ChooseRedTask();
    }

    // ---------- tarefa vermelha ----------
    private static void ChooseRedTask()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null || me.myTasks == null) return;
        var tasks = me.myTasks.ToArray().Where(t => t != null && t.TryCast<NormalPlayerTask>() != null).ToList();
        if (_redTaskId is uint id && tasks.Any(t => t.Id == id)) return;
        if (tasks.Count == 0) return;
        var visual = tasks.Where(t => VisualTasks.Contains(t.TaskType.ToString())).ToList();
        var pool = visual.Count > 0 ? visual : tasks;
        _redTaskId = pool[Random.Range(0, pool.Count)].Id;
    }

    private static readonly Regex ColorTags = new("</?color[^>]*>", RegexOptions.IgnoreCase);

    /// <summary>Pinta de vermelho a linha da tarefa escolhida no texto da lista de tarefas (só na tela do TED).</summary>
    public static string HighlightRedTask(string text)
    {
        var me = PlayerControl.LocalPlayer;
        if (_redTaskId is not uint id || me == null || me.myTasks == null) return text;
        var task = me.myTasks.ToArray().FirstOrDefault(t => t != null && t.Id == id);
        if (task == null) return text;
        var sb = new Il2CppSystem.Text.StringBuilder();
        task.AppendTaskText(sb);
        var line = sb.ToString().Trim();
        if (line.Length == 0 || !text.Contains(line)) return text;
        return text.Replace(line, "<color=#FF3B3B>" + ColorTags.Replace(line, "") + "</color>");
    }

    // ---------- ZZZ ----------
    private static void OpenPicker()
    {
        _pickerOpenedByTed = true;
        // No Jogar Livre você também aparece na lista, para testar o efeito sozinho.
        var freePlay = AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay;
        PlayerPicker.Show(Loc.T("SONO PROFUNDO: QUEM VAI DORMIR?", "DEEP SLEEP: WHO GOES TO SLEEP?"), PlayerPicker.AlivePlayers(includeSelf: freePlay), target =>
        {
            _pickerOpenedByTed = false;
            var me = PlayerControl.LocalPlayer;
            if (me == null || !LocalIsTed()) return;
            RpcZzzRequest(me, target);
            CooldownManager.Start(me.PlayerId, ZzzKey, Time.time, BloxConfig.TedRecargaZzz.Value);
            var t = GameData.Instance.GetPlayerById(target);
            Toast.Show(Loc.T($"Zzz... <b>{(t != null ? t.PlayerName : "?")}</b> está com muito sono por 5 segundos.", $"Zzz... <b>{(t != null ? t.PlayerName : "?")}</b> is very sleepy for 5 seconds."));
        });
    }

    [MethodRpc((uint)BloxRpcId.TedZzzRequest)]
    public static void RpcZzzRequest(PlayerControl sender, byte target)
    {
        if (!AmongUsClient.Instance.AmHost || sender == null || sender.Data == null || sender.Data.IsDead || GameQueries.InMeeting) return;
        if (PlayerStateManager.RoleOf(sender.PlayerId) != RoleId.Ted) return;
        var t = GameData.Instance.GetPlayerById(target);
        if (t == null || t.IsDead || t.Disconnected) return;
        if (!CooldownManager.IsReady(sender.PlayerId, "host." + ZzzKey, Time.time)) return;
        CooldownManager.Start(sender.PlayerId, "host." + ZzzKey, Time.time, BloxConfig.TedRecargaZzz.Value - 0.5f);
        RpcZzz(PlayerControl.LocalPlayer, target);
    }

    [MethodRpc((uint)BloxRpcId.TedZzz)]
    public static void RpcZzz(PlayerControl sender, byte target)
    {
        if (!BloxRpc.FromHost(sender) || GameQueries.InMeeting) return;
        var me = PlayerControl.LocalPlayer;
        if (me == null || me.PlayerId != target || me.Data == null || me.Data.IsDead) return;
        VisionEffects.StartSleep(ZzzDuration);
        Toast.Show(Loc.T("Zzz... você está com muito sono!", "Zzz... you are very sleepy!"), ZzzDuration);
    }

    public override void OnMeetingStart()
    {
        VisionEffects.Clear();
        if (_pickerOpenedByTed) PlayerPicker.Close();
        _pickerOpenedByTed = false;
    }

    public override void OnRoleSwitch()
    {
        _redTaskId = null;
        if (_pickerOpenedByTed) PlayerPicker.Close();
        _pickerOpenedByTed = false;
        VisionEffects.Clear();
    }

    public override void OnMatchEnd()
    {
        OnRoleSwitch();
        VisionEffects.Destroy();
        _button.Destroy();
    }
}
