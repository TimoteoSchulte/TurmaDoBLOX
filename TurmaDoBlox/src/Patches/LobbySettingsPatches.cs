using System.Linq;
using HarmonyLib;
using TMPro;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Lobby (partida criada):
/// - Predefinições: card "Funções e mais" vira "Turma do BLOX: Funções" (ao lado de "Configurações padrão").
/// - Menu do host: botão "Configurações das Funções" vira "Configurações T.B." e mostra as chances das funções do BLOX.
/// - Painel de visualização (todos): aba de funções mostra as funções do BLOX e suas chances.
/// </summary>
[HarmonyPatch]
public static class LobbySettingsPatches
{
    public static string NomeFuncoes => Loc.T("Turma do BLOX: Funções", "Turma do BLOX: Roles");
    public static string BotaoConfig => Loc.T("Configurações T.B.", "T.B. Settings");

    // ---------- Predefinições ----------
    [HarmonyPatch(typeof(GamePresetsTab), nameof(GamePresetsTab.Start)), HarmonyPostfix]
    public static void PresetsStart(GamePresetsTab __instance) => RenamePresetCard(__instance);

    [HarmonyPatch(typeof(GamePresetsTab), nameof(GamePresetsTab.OnEnable)), HarmonyPostfix]
    public static void PresetsEnable(GamePresetsTab __instance) => RenamePresetCard(__instance);

    private static void RenamePresetCard(GamePresetsTab tab)
    {
        if (tab.AlternateRulesText != null)
        {
            foreach (var tr in tab.AlternateRulesText.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
            tab.AlternateRulesText.text = NomeFuncoes;
        }
        if (tab.SecondPresetButton != null) SetButtonText(tab.SecondPresetButton, NomeFuncoes);
    }

    // ---------- Botões / abas ----------
    [HarmonyPatch(typeof(LobbyViewSettingsPane), nameof(LobbyViewSettingsPane.Awake)), HarmonyPostfix]
    public static void RenameRolesTab(LobbyViewSettingsPane __instance) => SetButtonText(__instance.rolesTabButton, NomeFuncoes);

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Start)), HarmonyPostfix]
    public static void RenameRoleSettingsButton(GameSettingMenu __instance) => SetButtonText(__instance.RoleSettingsButton, BotaoConfig);

    // ---------- Configurações T.B. (host edita as chances) ----------
    /// <summary>
    /// O jogo monta a lista normalmente (posição, máscara de rolagem e visual corretos); depois escondemos as linhas
    /// das funções originais e clonamos a primeira linha para cada função do BLOX, na mesma grade.
    /// </summary>
    [HarmonyPatch(typeof(RolesSettingsMenu), nameof(RolesSettingsMenu.OpenChancesTab)), HarmonyPostfix]
    public static void DrawBloxChances(RolesSettingsMenu __instance)
    {
        try { RebuildChances(__instance); }
        catch (System.Exception e) { TurmaDoBloxPlugin.Logger.LogError($"Configurações T.B.: {e}"); }
    }

    private static void RebuildChances(RolesSettingsMenu menu)
    {
        if (menu.roleTabs != null)
            foreach (var tab in menu.roleTabs) if (tab != null) tab.gameObject.SetActive(false);
        if (menu.RoleChancesSettings == null) return;
        var root = menu.RoleChancesSettings.transform;

        // Remove o que nós criamos antes.
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name.StartsWith("TB_")) Object.Destroy(t.gameObject);

        var vanilla = root.GetComponentsInChildren<RoleOptionSetting>(true)
            .Where(r => r != null && !r.name.StartsWith("TB_"))
            .OrderByDescending(r => r.transform.localPosition.y).ToList();
        if (vanilla.Count == 0) { TurmaDoBloxPlugin.Logger.LogWarning("Configurações T.B.: o jogo não criou linhas de função."); return; }

        var template = vanilla[0];
        var rowParent = template.transform.parent;
        var x = template.transform.localPosition.x;
        var z = template.transform.localPosition.z;
        var step = vanilla.Count >= 2 ? template.transform.localPosition.y - vanilla[1].transform.localPosition.y : 0.43f;
        if (step < 0.1f) step = 0.43f;

        // Cabeçalhos "Funções de Tripulante" / "Funções de Impostor" do jogo, em ordem de cima para baixo.
        var headers = root.GetComponentsInChildren<CategoryHeaderEditRole>(true)
            .OrderByDescending(h => h.transform.localPosition.y).ToList();
        var headerStep = headers.Count > 0 ? headers[0].transform.localPosition.y - template.transform.localPosition.y : step;
        foreach (var h in headers.Skip(2)) h.gameObject.SetActive(false);

        var y = template.transform.localPosition.y;
        var teamIndex = 0;
        foreach (var team in new[] { RoleTeam.Crewmate, RoleTeam.Impostor })
        {
            if (teamIndex > 0)
            {
                y -= step * 1.5f; // espaço para o cabeçalho "Funções de Impostor" não cobrir a última linha
                if (headers.Count > teamIndex)
                {
                    var h = headers[teamIndex];
                    h.transform.localPosition = new Vector3(h.transform.localPosition.x, y + headerStep - step * 0.5f, h.transform.localPosition.z);
                    y -= headerStep - step * 0.5f;
                }
            }
            foreach (var r in RoleRegistry.ByTeam(team))
            {
                var row = Object.Instantiate(template, rowParent);
                row.name = $"TB_Row_{r.Id}";
                row.gameObject.SetActive(true);
                row.transform.localPosition = new Vector3(x, y, z);
                SetupRow(row, r);
                y -= step;
            }
            teamIndex++;
        }
        foreach (var v in vanilla) v.gameObject.SetActive(false);
        if (menu.scrollBar != null) menu.scrollBar.SetYBoundsMax(Mathf.Max(0f, -y));
    }

    private static void SetupRow(RoleOptionSetting row, RoleDefinition r)
    {
        foreach (var tr in row.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
        row.titleText.text = r.Nome;
        row.labelSprite.color = r.Team == RoleTeam.Crewmate ? Palette.CrewmateRoleBlue : Palette.ImpostorRoleRed;
        // Ícone cartunesco à esquerda do nome.
        var b = row.labelSprite.bounds;
        var local = row.transform.InverseTransformPoint(new Vector3(b.min.x + b.size.y * 0.55f, b.center.y, row.labelSprite.transform.position.z - 0.1f));
        RoleIcons.Attach(row.transform, r.Id, row.labelSprite, local, b.size.y * 0.85f);
        var tt = row.titleText.rectTransform;
        tt.localPosition += new Vector3(b.size.y * 0.6f, 0, 0);

        void Refresh()
        {
            row.countText.text = RoleChanceSettings.GetCount(r.Id).ToString();
            row.chanceText.text = $"{RoleChanceSettings.Get(r.Id)}%";
        }
        Refresh();
        SetClick(row.CountPlusBtn, () => { RoleChanceSettings.ChangeCount(r.Id, 1); Refresh(); });
        SetClick(row.CountMinusBtn, () => { RoleChanceSettings.ChangeCount(r.Id, -1); Refresh(); });
        SetClick(row.ChancePlusBtn, () => { RoleChanceSettings.Change(r.Id, RoleChanceSettings.Step); Refresh(); });
        SetClick(row.ChanceMinusBtn, () => { RoleChanceSettings.Change(r.Id, -RoleChanceSettings.Step); Refresh(); });
    }

    // ---------- Painel de visualização ----------
    [HarmonyPatch(typeof(LobbyViewSettingsPane), nameof(LobbyViewSettingsPane.DrawRolesTab)), HarmonyPrefix]
    public static bool DrawBloxRoles(LobbyViewSettingsPane __instance)
    {
        var y = LobbyViewSettingsPane.START_POS_Y;
        y = DrawTeam(__instance, Loc.T("Tripulantes", "Crewmates"), RoleTeam.Crewmate, y);
        y = DrawTeam(__instance, Loc.T("Impostores", "Impostors"), RoleTeam.Impostor, y);
        __instance.scrollBar.SetYBoundsMax(-y);
        return false;
    }

    private static float DrawTeam(LobbyViewSettingsPane pane, string title, RoleTeam team, float y)
    {
        var header = Object.Instantiate(pane.categoryHeaderOrigin, pane.settingsContainer);
        header.SetHeader(StringNames.ImpostorsCategory, LobbyViewSettingsPane.MASK_LAYER);
        header.Title.text = title;
        header.transform.localPosition = new Vector3(LobbyViewSettingsPane.HEADER_START_X, y, -2f);
        pane.settingsInfo.Add(header.gameObject);
        y -= LobbyViewSettingsPane.HEADER_SPACING_Y;

        var roles = RoleRegistry.ByTeam(team).ToList();
        for (var i = 0; i < roles.Count; i++)
        {
            var r = roles[i];
            var panel = Object.Instantiate(pane.infoPanelOrigin, pane.settingsContainer);
            var col = i % 2;
            panel.transform.localPosition = new Vector3(LobbyViewSettingsPane.START_POS_X + col * LobbyViewSettingsPane.SPACING_X, y, -2f);
            panel.SetInfo(StringNames.ImpostorsCategory, $"{RoleChanceSettings.GetCount(r.Id)}x - {RoleChanceSettings.Get(r.Id)}%", LobbyViewSettingsPane.MASK_LAYER);
            panel.titleText.text = $"<color={r.HexCorUi}>{r.Nome}</color>";
            var lb = panel.labelBackground.bounds;
            var lp = panel.transform.InverseTransformPoint(new Vector3(lb.min.x - lb.size.y * 0.55f, lb.center.y, panel.labelBackground.transform.position.z - 0.1f));
            RoleIcons.Attach(panel.transform, r.Id, panel.labelBackground, lp, lb.size.y * 0.9f);
            pane.settingsInfo.Add(panel.gameObject);
            if (col == 1 || i == roles.Count - 1) y -= LobbyViewSettingsPane.SPACING_Y;
        }
        return y;
    }

    // ---------- utilitários ----------
    private static void SetButtonText(Component? button, string text)
    {
        if (button == null) return;
        foreach (var tr in button.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
        foreach (var tmp in button.GetComponentsInChildren<TextMeshPro>(true)) tmp.text = text;
    }

    private static void SetClick(PassiveButton b, System.Action onClick)
    {
        b.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        b.OnClick.AddListener((UnityEngine.Events.UnityAction)onClick);
    }
}
