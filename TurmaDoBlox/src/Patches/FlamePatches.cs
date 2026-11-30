using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Core;
using UnityEngine;

namespace TurmaDoBlox.Patches;

/// <summary>FLAME: registra mortes/reuniões e mostra a prancheta privada na votação.</summary>
[HarmonyPatch]
public static class FlamePatches
{
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer)), HarmonyPostfix]
    public static void OnMurder(PlayerControl __instance, PlayerControl target)
    {
        if (ModState.Active) FlameBehaviour.OnKill(__instance, target);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting)), HarmonyPostfix]
    public static void OnMeeting()
    {
        if (ModState.Active) FlameBehaviour.OnMeetingCalled();
    }

    // ---------- prancheta na votação (sempre aparece para o FLAME) ----------
    private static BloxPanel? _panel;

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start)), HarmonyPostfix]
    public static void CreateClipboard(MeetingHud __instance)
    {
        _panel = null;
        if (!ModState.Active || !FlameBehaviour.LocalIsFlame()) return;
        try { Build(__instance); TurmaDoBloxPlugin.Logger.LogInfo("Prancheta do FLAME criada na votação."); }
        catch (System.Exception e) { TurmaDoBloxPlugin.Logger.LogError($"Prancheta do FLAME: {e}"); }
    }

    private static void Build(MeetingHud hud)
    {
        // Tudo no mesmo contêiner do título da votação (sempre visível, acompanha a animação da tela).
        var title = hud.TitleText;
        var container = title.transform.parent;
        var layer = title.gameObject.layer;
        var basePos = title.transform.localPosition;

        _panel = new BloxPanel(container, title, new Vector2(7.6f, 4.6f), Loc.T("PRANCHETA FORENSE", "FORENSIC CLIPBOARD"),
            new Vector3(basePos.x, basePos.y - 2.3f, basePos.z - 3f));
        _panel.UseArt(RoleIcons.GetByName("JanelaTarefa"));

        // Botão da prancheta, à esquerda do título.
        var btn = new GameObject("TB_Prancheta") { layer = layer };
        btn.transform.SetParent(container, false);
        btn.transform.localPosition = new Vector3(basePos.x - 3.9f, basePos.y, basePos.z - 2f);
        btn.transform.localScale = Vector3.one * 1.8f;
        var sr = btn.AddComponent<SpriteRenderer>();
        sr.sprite = RoleIcons.GetByName("Prancheta");
        sr.sortingOrder = 250;
        var col = btn.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.35f, 0.35f);
        var pb = btn.AddComponent<PassiveButton>();
        pb.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        pb.OnClick.AddListener((UnityEngine.Events.UnityAction)Toggle);
        pb.OnMouseOver = new UnityEngine.Events.UnityEvent();
        pb.OnMouseOut = new UnityEngine.Events.UnityEvent();
    }

    private static void Toggle()
    {
        if (_panel == null) return;
        if (_panel.IsOpen) { _panel.Close(); return; }
        FlameBehaviour.Fill(_panel, interactive: false);
        _panel.Open();
    }
}
