using System;
using HarmonyLib;
using TurmaDoBlox.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Configurações → botão "Turma do BLOX" exatamente embaixo de "Texto para daltônicos".
/// Ao clicar, ao lado dele (no lugar da coluna da direita) abrem dois botões menores: "Ativado ✓" e "Desativar".
/// "Desativar" pede confirmação, desliga o carregador de mods e fecha o jogo. Só aparece fora de partida.
/// A posição é recalculada a cada quadro a partir do botão de daltônicos, porque o menu reorganiza
/// os botões depois do Start (por isso a versão anterior aparecia em cima de "Áudio").
/// </summary>
[HarmonyPatch]
public static class SettingsButtonPatch
{
    private sealed class Ui
    {
        public ToggleButtonBehaviour Main = null!, On = null!, Off = null!;
        public bool Confirming;
    }

    private static Ui? _ui;

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Start)), HarmonyPostfix]
    public static void Create(OptionsMenuBehaviour __instance)
    {
        _ui = null;
        if (AmongUsClient.Instance != null && AmongUsClient.Instance.GameState != InnerNet.InnerNetClient.GameStates.NotJoined)
            return;
        var cb = __instance.ColorBlindButton;
        if (cb == null) return;

        var ui = new Ui
        {
            Main = MakeButton(cb, "TurmaDoBlox_Main", "Turma do BLOX", 1f),
            On = MakeButton(cb, "TurmaDoBlox_On", Loc.T("Ativado ✓", "Enabled ✓"), 0.48f),
            Off = MakeButton(cb, "TurmaDoBlox_Off", Loc.T("Desativar", "Disable"), 0.48f),
        };
        ui.On.gameObject.SetActive(false);
        ui.Off.gameObject.SetActive(false);

        void ShowChoices(bool show)
        {
            ui.On.gameObject.SetActive(show);
            ui.Off.gameObject.SetActive(show);
            ui.Confirming = false;
            ui.On.Text.text = Loc.T("Ativado ✓", "Enabled ✓");
            ui.Off.Text.text = Loc.T("Desativar", "Disable");
        }
        SetClick(ui.Main, () => ShowChoices(!ui.On.gameObject.activeSelf));
        SetClick(ui.On, () => ShowChoices(false)); // já está ativado: só fecha a escolha
        SetClick(ui.Off, () =>
        {
            // No celular quem liga/desliga os mods é o Starlight (abrir o Among Us direto = jogo normal).
            if (System.OperatingSystem.IsAndroid()) { ui.Off.Text.text = Loc.T("Pelo Starlight", "Use Starlight"); return; }
            if (!ui.Confirming)
            {
                ui.Confirming = true;
                ui.Off.Text.text = Loc.T("Confirmar?", "Confirm?");
                return;
            }
            ModSwitch.DisableAndQuit();
        });
        _ui = ui;
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update)), HarmonyPostfix]
    public static void Layout(OptionsMenuBehaviour __instance)
    {
        var ui = _ui;
        var cb = __instance.ColorBlindButton;
        var streamer = __instance.StreamerModeButton;
        var censor = __instance.CensorChatButton;
        if (ui == null || ui.Main == null || cb == null || streamer == null || censor == null) return;

        // Mostra só na aba onde o botão de daltônicos está visível (aba Geral).
        var visible = cb.gameObject.activeInHierarchy;
        ui.Main.gameObject.SetActive(visible);
        if (!visible) { ui.On.gameObject.SetActive(false); ui.Off.gameObject.SetActive(false); return; }

        var cbPos = cb.transform.position;
        var rowStep = censor.transform.position.y - cbPos.y;
        if (rowStep < 0.05f) rowStep = 0.45f;
        var y = cbPos.y - rowStep;
        ui.Main.transform.position = new Vector3(cbPos.x, y, cbPos.z);

        var rightX = streamer.transform.position.x;
        var quarter = Mathf.Abs(rightX - cbPos.x) * 0.25f;
        ui.On.transform.position = new Vector3(rightX - quarter, y, cbPos.z);
        ui.Off.transform.position = new Vector3(rightX + quarter, y, cbPos.z);
    }

    private static ToggleButtonBehaviour MakeButton(ToggleButtonBehaviour template, string name, string label, float widthScale)
    {
        var b = Object.Instantiate(template, template.transform.parent);
        b.name = name;
        foreach (var tr in b.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
        b.BaseText = 0;
        b.Text.text = label;
        b.Text.enableAutoSizing = true;
        b.Text.fontSizeMin = 1f;
        b.Text.fontSizeMax = template.Text.fontSize;
        b.Background.color = Color.white;

        if (widthScale < 1f)
        {
            // Encolhe só a moldura e a área de clique; o texto se ajusta pelo auto-size.
            var bg = b.Background.transform;
            bg.localScale = new Vector3(bg.localScale.x * widthScale, bg.localScale.y, bg.localScale.z);
            if (b.Rollover != null)
            {
                var ro = b.Rollover.transform;
                ro.localScale = new Vector3(ro.localScale.x * widthScale, ro.localScale.y, ro.localScale.z);
            }
            var col = b.GetComponent<BoxCollider2D>();
            if (col != null) col.size = new Vector2(col.size.x * widthScale, col.size.y);
            var rt = b.Text.rectTransform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x * widthScale, rt.sizeDelta.y);
        }
        return b;
    }

    private static void SetClick(ToggleButtonBehaviour b, Action onClick)
    {
        var pb = b.GetComponent<PassiveButton>();
        pb.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        pb.OnClick.AddListener((UnityEngine.Events.UnityAction)onClick);
    }
}
