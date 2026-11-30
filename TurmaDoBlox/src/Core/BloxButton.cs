using System;
using TurmaDoBlox.Abilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Core;

/// <summary>
/// Botão de habilidade no estilo do Among Us (clone do botão de habilidade do jogo, controlado por nós).
/// Recarga vem do CooldownManager central. Reutilizado por todas as funções.
/// </summary>
public sealed class BloxButton
{
    private readonly string _abilityKey;
    private readonly Func<string> _label;
    private readonly Func<Sprite?> _icon;
    private readonly Func<float> _cooldown;
    private readonly Func<bool> _visible;
    private readonly Func<bool> _canUse;
    private readonly Action _onClick;
    private readonly int _slot;
    private ActionButton? _button;
    private string? _lastLabel;

    /// <summary>Se falso, a recarga só começa quando a função chamar StartCooldown (ex.: depois de confirmar um editor).</summary>
    public bool StartCooldownOnClick { get; set; } = true;

    /// <summary>Quando verdadeiro, o botão fica desligado e mostra um cadeado.</summary>
    public Func<bool>? Locked { get; set; }
    private GameObject? _lock;

    public void StartCooldown()
    {
        var me = PlayerControl.LocalPlayer;
        if (me != null) CooldownManager.Start(me.PlayerId, _abilityKey, Time.time, _cooldown());
    }

    /// <param name="slot">Posição a partir do botão de habilidade do jogo (1 = à esquerda dele, 2 = mais à esquerda...).</param>
    public BloxButton(string abilityKey, string label, Func<Sprite?> icon, Func<float> cooldownSeconds,
        Func<bool> visible, Func<bool> canUse, Action onClick, int slot = 1)
        : this(abilityKey, () => label, icon, cooldownSeconds, visible, canUse, onClick, slot) { }

    /// <summary>Versão com texto que muda (ex.: "Fotossíntese (2)").</summary>
    public BloxButton(string abilityKey, Func<string> label, Func<Sprite?> icon, Func<float> cooldownSeconds,
        Func<bool> visible, Func<bool> canUse, Action onClick, int slot = 1)
    {
        _abilityKey = abilityKey; _label = label; _icon = icon; _cooldown = cooldownSeconds;
        _visible = visible; _canUse = canUse; _onClick = onClick; _slot = slot;
    }

    public void Update()
    {
        var hud = HudManager.Instance;
        if (hud == null || hud.AbilityButton == null) return;
        var me = PlayerControl.LocalPlayer;
        var show = me != null && _visible() && !GameQueries.InMeeting;
        if (_button == null)
        {
            if (!show) return;
            Create(hud);
        }
        if (_button == null) return;

        _button.gameObject.SetActive(show);
        if (!show) return;

        var label = _label();
        if (label != _lastLabel) { _button.OverrideText(label); _lastLabel = label; }
        var t = Time.time;
        var remaining = CooldownManager.Remaining(me!.PlayerId, _abilityKey, t);
        _button.SetCoolDown(remaining, Mathf.Max(0.01f, _cooldown()));
        var locked = Locked != null && Locked();
        if (_lock != null) _lock.SetActive(locked);
        if (!locked && remaining <= 0f && _canUse()) _button.SetEnabled(); else _button.SetDisabled();
    }

    private void Create(HudManager hud)
    {
        var template = hud.AbilityButton;
        var b = Object.Instantiate(template, template.transform.parent);
        b.name = $"TB_Button_{_abilityKey}";
        b.enabled = false; // desliga a lógica própria do botão do jogo; quem controla somos nós
        b.transform.localPosition = template.transform.localPosition + new Vector3(-1.1f * _slot, 0, 0);
        var icon = _icon();
        if (icon != null) b.graphic.sprite = icon;
        _lastLabel = _label();
        b.OverrideText(_lastLabel);
        b.SetInfiniteUses();

        var lockSprite = RoleIcons.GetByName("Cadeado");
        if (lockSprite != null)
        {
            _lock = new GameObject("TB_Cadeado") { layer = b.gameObject.layer };
            _lock.transform.SetParent(b.transform, false);
            _lock.transform.localPosition = new Vector3(0.25f, 0.2f, -0.1f);
            _lock.transform.localScale = Vector3.one * 1.3f;
            var lr = _lock.AddComponent<SpriteRenderer>();
            lr.sprite = lockSprite;
            lr.sortingOrder = b.graphic.sortingOrder + 5;
            _lock.SetActive(false);
        }

        var pb = b.GetComponent<PassiveButton>();
        pb.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        pb.OnClick.AddListener((UnityEngine.Events.UnityAction)Click);
        _button = b;
    }

    private void Click()
    {
        var me = PlayerControl.LocalPlayer;
        if (me == null || GameQueries.InMeeting || !_visible()) return;
        if (Locked != null && Locked()) return;
        if (!CooldownManager.IsReady(me.PlayerId, _abilityKey, Time.time) || !_canUse()) return;
        if (StartCooldownOnClick) CooldownManager.Start(me.PlayerId, _abilityKey, Time.time, _cooldown()); // evita ativação dupla
        _onClick();
    }

    public void Destroy()
    {
        if (_button != null) Object.Destroy(_button.gameObject);
        _button = null;
    }
}
