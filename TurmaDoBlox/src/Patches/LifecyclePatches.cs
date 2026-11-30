using System.Linq;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TurmaDoBlox.Abilities;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;

namespace TurmaDoBlox.Patches;

/// <summary>Ganchos centrais: atualização por quadro, reuniões, fim de partida e envio de tarefas.</summary>
[HarmonyPatch]
public static class LifecyclePatches
{
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update)), HarmonyPostfix]
    public static void HudUpdate(HudManager __instance)
    {
        if (AmongUsClient.Instance == null) return;
        PortalVisualPatches.Animate();
        if (AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay) SetupFreePlayTest();
        // Partida em andamento = existe mapa e jogador. (No Jogar Livre o jogo não marca "partida começada".)
        if (!ModState.Active || ShipStatus.Instance == null || PlayerControl.LocalPlayer == null) return;
        Toast.Update();
        try
        {
            if (IntroCutscene.Instance != null) RoleNamePatches.ApplyIntro(IntroCutscene.Instance);
            RoleNamePatches.ApplyNameTag();
        }
        catch (System.Exception e) { LogOnce("NomeDaFuncao", e); }
        var dt = UnityEngine.Time.deltaTime;
        foreach (var b in AbilityRegistry.All)
        {
            try { b.Update(dt); }
            catch (System.Exception e) { LogOnce(b.Id.ToString(), e); }
        }
    }

    private static readonly System.Collections.Generic.HashSet<string> _logged = new();
    /// <summary>Registra o erro de uma função só uma vez (evita encher o log a cada quadro).</summary>
    private static void LogOnce(string key, System.Exception e)
    {
        if (_logged.Add(key + e.GetType().Name)) TurmaDoBloxPlugin.Logger.LogError($"Erro na função {key}: {e}");
    }

    /// <summary>
    /// Teste sozinho no "Jogar Livre": o jogador recebe a função escolhida em
    /// BepInEx/config (seção Teste, FuncaoNoJogarLivre). Não usa rede.
    /// </summary>
    private static void SetupFreePlayTest()
    {
        var me = PlayerControl.LocalPlayer;
        if (ModState.MatchEnabled || me == null || me.Data == null || me.Data.Tasks == null || me.Data.Tasks.Count == 0) return;
        ModState.MatchEnabled = true;
        PlayerStateManager.Reset();
        ShokeBehaviour.ResetTaskReductions();
        PlayerStateManager.Get(me.PlayerId).Role = Config.BloxConfig.FuncaoTeste.Value;
        ParadoxBehaviour.ApplyPortalPermission(me.PlayerId);
        FlameBehaviour.Archive.Clear();
        FlameBehaviour.AssignBlood(sendRpc: false);
        PaintBehaviour.HostSendTemplates(sendRpc: false);

        var ids = new byte[me.Data.Tasks.Count];
        for (var i = 0; i < ids.Length; i++) ids[i] = me.Data.Tasks[i].TypeId;
        me.Data.RpcSetTasks(ids); // passa pelo patch abaixo (SHOKE perde uma tarefa)
        TurmaDoBloxPlugin.Logger.LogInfo($"Jogar Livre: testando a função {Config.BloxConfig.FuncaoTeste.Value}.");
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start)), HarmonyPostfix]
    public static void MeetingStart(MeetingHud __instance)
    {
        if (!ModState.Active) return;
        PaintBehaviour.CacheSound(__instance);
        PlayerStateManager.ClearTemporary();
        AbilityRegistry.BroadcastMeetingStart();
    }

    /// <summary>Reunião acabou de vez (fim da tela de expulsão): apresenta pichações reportadas.</summary>
    [HarmonyPatch(typeof(ExileController), nameof(ExileController.ReEnableGameplay)), HarmonyPostfix]
    public static void AfterExile()
    {
        if (ModState.Active) PaintBehaviour.OnMeetingFinished();
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.OnDestroy)), HarmonyPostfix]
    public static void MeetingEnd()
    {
        if (ModState.Active) AbilityRegistry.BroadcastMeetingEnd();
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd)), HarmonyPostfix]
    public static void GameEnd()
    {
        AbilityRegistry.BroadcastMatchEnd();
        CooldownManager.Clear();
        PlayerStateManager.Reset();
        ModState.MatchEnabled = false;
    }

    /// <summary>Host: o SHOKE recebe uma tarefa a menos (o total da barra de tarefas acompanha).</summary>
    [HarmonyPatch(typeof(NetworkedPlayerInfo), nameof(NetworkedPlayerInfo.RpcSetTasks)), HarmonyPrefix]
    public static void SetTasks(NetworkedPlayerInfo __instance, ref Il2CppStructArray<byte> taskTypeIds)
    {
        if (!ModState.Active || !AmongUsClient.Instance.AmHost) return;
        var reduced = ShokeBehaviour.ReduceTasksIfShoke(__instance.PlayerId, taskTypeIds.ToArray());
        if (reduced != null) taskTypeIds = reduced;
    }
}
