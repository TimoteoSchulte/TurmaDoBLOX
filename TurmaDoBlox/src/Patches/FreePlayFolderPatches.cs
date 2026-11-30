using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Jogar Livre: notebook ganha a pasta "Turma do BLOX" com as 10 funções.
/// Tripulantes com arquivo azul, impostores com arquivo vermelho. Clicar troca sua função na hora.
/// </summary>
[HarmonyPatch]
public static class FreePlayFolderPatches
{
    public const string FolderName = "Turma do BLOX";
    private static TaskFolder? _folder;
    private static readonly List<(TaskAddButton btn, RoleId id)> _buttons = new();

    [HarmonyPatch(typeof(TaskAdderGame), nameof(TaskAdderGame.PopulateRoot)), HarmonyPostfix]
    public static void AddFolder(TaskAdderGame __instance)
    {
        if (__instance.Root == null) return;
        foreach (var f in __instance.Root.SubFolders) if (f != null && f.FolderName == FolderName) { _folder = f; return; }

        var folder = Object.Instantiate(__instance.RootFolderPrefab, __instance.transform);
        folder.gameObject.SetActive(false);
        folder.name = "TB_Folder";
        folder.FolderName = FolderName;
        folder.Parent = __instance;
        if (folder.Text != null) folder.Text.text = FolderName;
        __instance.Root.SubFolders.Add(folder);
        _folder = folder;
        PaintBlack(folder);
    }

    /// <summary>Pasta preta, para se destacar entre as pastas de tarefas. O jogo recolore pastas, então repetimos.</summary>
    [HarmonyPatch(typeof(TaskFolder), nameof(TaskFolder.SetFolderColor)), HarmonyPostfix]
    public static void KeepBlack(TaskFolder __instance) { if (__instance.FolderName == FolderName) PaintBlack(__instance); }

    [HarmonyPatch(typeof(TaskFolder), nameof(TaskFolder.Start)), HarmonyPostfix]
    public static void BlackOnStart(TaskFolder __instance) { if (__instance.FolderName == FolderName) PaintBlack(__instance); }

    private static void PaintBlack(TaskFolder f)
    {
        if (f.folderSpriteRenderer != null) f.folderSpriteRenderer.color = new Color(0.13f, 0.13f, 0.15f, 1f);
    }

    [HarmonyPatch(typeof(TaskAdderGame), nameof(TaskAdderGame.ShowFolder)), HarmonyPostfix]
    public static void FillFolder(TaskAdderGame __instance, TaskFolder taskFolder)
    {
        _buttons.Clear();
        if (_folder == null || taskFolder == null || taskFolder.FolderName != FolderName) return;

        float x = 0, y = 0, maxHeight = 0;
        foreach (var team in new[] { RoleTeam.Crewmate, RoleTeam.Impostor })
        {
            foreach (var r in RoleRegistry.ByTeam(team))
            {
                var b = Object.Instantiate(__instance.RoleButton, __instance.TaskParent);
                b.name = $"TB_Role_{r.Id}";
                b.enabled = false; // a lógica do botão do jogo espera uma função original
                foreach (var tr in b.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
                b.Text.text = r.Nome;
                if (b.FileImage != null) b.FileImage.color = team == RoleTeam.Crewmate ? Palette.CrewmateBlue : Palette.ImpostorRed;
                var id = r.Id;
                b.Button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                b.Button.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => BecomeRole(id)));
                __instance.AddFileAsChild(taskFolder, b, ref x, ref y, ref maxHeight);
                _buttons.Add((b, id));
            }
        }
        RefreshChecks();
    }

    private static void BecomeRole(RoleId id)
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null || AmongUsClient.Instance.NetworkMode != NetworkModes.FreePlay) return;
        var role = RoleRegistry.Get(id);

        // Time do jogo (para matar, sabotar e usar ventilação como impostor).
        me.RpcSetRole(role.Team == RoleTeam.Impostor ? RoleTypes.Impostor : RoleTypes.Crewmate, true);

        ModState.MatchEnabled = true;
        PlayerStateManager.Reset();
        PlayerStateManager.Get(me.PlayerId).Role = id;
        ParadoxBehaviour.ApplyPortalPermission(me.PlayerId);
        Abilities.AbilityRegistry.BroadcastRoleSwitch(); // limpa efeitos da função anterior, mantém o arquivo do FLAME
        if (FlameBehaviour.Blood.Count == 0) FlameBehaviour.AssignBlood(sendRpc: false); // sangue dos bonecos

        // SHOKE: uma tarefa a menos.
        ShokeBehaviour.ResetTaskReductions();
        if (id == RoleId.Shoke && me.Data.Tasks != null && me.Data.Tasks.Count > 0)
        {
            var ids = new byte[me.Data.Tasks.Count];
            for (var i = 0; i < ids.Length; i++) ids[i] = me.Data.Tasks[i].TypeId;
            me.Data.RpcSetTasks(ids);
        }
        RefreshChecks();
        TurmaDoBloxPlugin.Logger.LogInfo($"Jogar Livre: agora você é {role.Nome}.");
    }

    private static void RefreshChecks()
    {
        var me = PlayerControl.LocalPlayer;
        var current = me != null ? PlayerStateManager.RoleOf(me.PlayerId) : RoleId.None;
        foreach (var (btn, id) in _buttons)
            if (btn != null) btn.Text.text = (id == current ? "✓ " : "") + RoleRegistry.Get(id).Nome;
    }
}
