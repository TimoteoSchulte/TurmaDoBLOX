using HarmonyLib;
using TMPro;
using TurmaDoBlox.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Logo do criador do mod:
/// 1) na tela de abertura (a da logo da Innersloth), embaixo dela, aparecendo devagar;
/// 2) no topo da aba Créditos, com o texto "Turma do BLOX".
/// Aparece com o mod instalado, ativado ou não nas configurações (é só visual).
/// </summary>
[HarmonyPatch]
public static class LogoPatches
{
    public const string LogoName = "LogoCriador";
    private static SpriteRenderer? _splashLogo;
    private static float _splashStart;

    // ---------- tela de abertura ----------
    [HarmonyPatch(typeof(SplashManager), nameof(SplashManager.Start)), HarmonyPostfix]
    public static void SplashStart() => CreateSplashLogo();

    [HarmonyPatch(typeof(SplashManager), nameof(SplashManager.Update)), HarmonyPostfix]
    public static void SplashUpdate()
    {
        if (_splashLogo == null) { CreateSplashLogo(); return; }
        // Aparece em 1 s, meio segundo depois da tela abrir.
        var a = Mathf.Clamp01((Time.time - _splashStart - 0.5f) / 1f);
        _splashLogo.color = new Color(1, 1, 1, a);
    }

    private static void CreateSplashLogo()
    {
        try
        {
            var cam = Camera.main;
            if (cam == null) return;
            var h = cam.orthographicSize * 2f;
            var sprite = RoleIcons.GetSized(LogoName, 1f);
            if (sprite == null) return;
            var go = new GameObject("TB_LogoCriador");
            var camPos = cam.transform.position;
            // Embaixo da logo da Innersloth (que fica no meio da tela).
            go.transform.position = new Vector3(camPos.x, camPos.y - h * 0.33f, 0f);
            var size = h * 0.22f; // altura do logo
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            go.transform.localScale = Vector3.one * (size / sprite.bounds.size.y);
            sr.sortingOrder = 500;
            sr.color = new Color(1, 1, 1, 0);
            _splashLogo = sr;
            _splashStart = Time.time;
            TurmaDoBloxPlugin.Logger.LogInfo("Logo do criador colocado na tela de abertura.");
        }
        catch (System.Exception e) { TurmaDoBloxPlugin.Logger.LogError($"Logo na abertura: {e}"); _splashLogo = null; }
    }

    // ---------- aba Créditos ----------
    [HarmonyPatch(typeof(CreditsController), nameof(CreditsController.LoadCredits)), HarmonyPostfix]
    public static void CreditsLoaded(CreditsController __instance)
    {
        try { AddCreditsLogo(__instance); }
        catch (System.Exception e) { TurmaDoBloxPlugin.Logger.LogError($"Logo nos créditos: {e}"); }
    }

    private static void AddCreditsLogo(CreditsController credits)
    {
        if (credits.creditMainPanel == null) return;
        var panel = credits.creditMainPanel.transform;
        var old = panel.Find("TB_CreditosBlox");
        if (old != null) Object.Destroy(old.gameObject);

        var tex = RoleIcons.GetSized(LogoName, 1f);
        if (tex == null) return;
        var block = new GameObject("TB_CreditosBlox", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>()) { layer = panel.gameObject.layer };
        var rt = block.GetComponent<RectTransform>();
        rt.SetParent(panel, false);
        rt.SetAsFirstSibling();
        const float logoH = 260f, textH = 70f;
        rt.sizeDelta = new Vector2(600f, logoH + textH + 40f);
        var le = block.AddComponent<LayoutElement>();
        le.preferredHeight = logoH + textH + 40f;
        le.minHeight = le.preferredHeight;

        var img = new GameObject("Logo", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>()) { layer = block.layer };
        var irt = img.GetComponent<RectTransform>();
        irt.SetParent(rt, false);
        var aspect = tex.rect.width / tex.rect.height;
        irt.sizeDelta = new Vector2(logoH * aspect, logoH);
        irt.anchoredPosition = new Vector2(0, textH / 2f + 10f);
        var image = img.AddComponent<Image>();
        image.sprite = tex;
        image.preserveAspect = true;

        var txt = new GameObject("Texto", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>()) { layer = block.layer };
        var trt = txt.GetComponent<RectTransform>();
        trt.SetParent(rt, false);
        trt.sizeDelta = new Vector2(600f, textH);
        trt.anchoredPosition = new Vector2(0, -logoH / 2f - 5f);
        var tmp = txt.AddComponent<TextMeshProUGUI>();
        var template = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (template != null && template != tmp) { tmp.font = template.font; tmp.fontSharedMaterial = template.fontSharedMaterial; }
        tmp.text = "<b>T. Schulte</b>\n<size=70%>" + Loc.T("criador do mod", "mod creator") + "</size>";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 34f;
        tmp.color = new Color(0.78f, 0.55f, 1f);

        TurmaDoBloxPlugin.Logger.LogInfo($"Logo do criador colocado nos créditos (painel: {panel.name}, itens: {panel.childCount}).");
    }
}
