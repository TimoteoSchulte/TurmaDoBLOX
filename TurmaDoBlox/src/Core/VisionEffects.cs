using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>
/// Visão prejudicada do jogador local: sono do TED (ZZZ) e fumaça do incêndio falso do PIROMANÍACO.
/// Reduz o raio de luz (VisionPatches) e cobre a tela com uma camada escura/alaranjada.
/// Nunca imobiliza nem elimina ninguém.
/// </summary>
public static class VisionEffects
{
    public const float SleepLightFactor = 0.25f;
    public const float FireLightFactor = 0.45f;

    private static float _sleepUntil;
    private static bool _fireNear;
    private static GameObject? _root;
    private static SpriteRenderer? _tint;
    private static SpriteRenderer? _zzz;
    private static readonly SpriteRenderer?[] _flames = new SpriteRenderer?[7];

    public static bool Sleeping => Time.time < _sleepUntil;
    public static float SleepRemaining => Mathf.Max(0, _sleepUntil - Time.time);
    public static bool FireNear => _fireNear;

    public static void StartSleep(float seconds) => _sleepUntil = Time.time + seconds;
    public static void SetFireNear(bool near) => _fireNear = near;

    /// <summary>Quanto sobra do raio de visão (1 = normal).</summary>
    public static float LightFactor()
    {
        var f = 1f;
        if (Sleeping) f = Mathf.Min(f, SleepLightFactor);
        if (_fireNear) f = Mathf.Min(f, FireLightFactor);
        return f;
    }

    public static void Clear()
    {
        _sleepUntil = 0;
        _fireNear = false;
        if (_root != null) _root.SetActive(false);
    }

    public static void Destroy()
    {
        Clear();
        if (_root != null) Object.Destroy(_root);
        _root = null; _tint = null; _zzz = null;
        for (var i = 0; i < _flames.Length; i++) _flames[i] = null;
    }

    /// <summary>Uma vez por quadro: desenha a camada por cima da tela.</summary>
    public static void Tick()
    {
        var sleeping = Sleeping;
        if (!sleeping && !_fireNear) { if (_root != null) _root.SetActive(false); return; }
        var hud = HudManager.Instance;
        var cam = Camera.main;
        if (hud == null || cam == null) return;
        if (_root == null) Build(hud);
        if (_root == null || _tint == null) return;
        _root.SetActive(true);

        var h = cam.orthographicSize * 2f;
        var w = h * cam.aspect;
        _tint.transform.localScale = new Vector3(w + 0.5f, h + 0.5f, 1);
        var t = Time.time;
        if (sleeping)
        {
            // Pisca devagar, como olhos pesados, e clareia no último segundo.
            var a = 0.62f + 0.12f * Mathf.Sin(t * 2.4f);
            if (SleepRemaining < 1f) a *= SleepRemaining;
            _tint.color = new Color(0.05f, 0.04f, 0.15f, a);
        }
        else _tint.color = new Color(0.55f, 0.18f, 0.02f, 0.38f + 0.06f * Mathf.Sin(t * 9f));

        if (_zzz != null)
        {
            _zzz.gameObject.SetActive(sleeping);
            _zzz.transform.localPosition = new Vector3(0, h * 0.22f + 0.12f * Mathf.Sin(t * 2f), -0.1f);
        }
        for (var i = 0; i < _flames.Length; i++)
        {
            var f = _flames[i];
            if (f == null) continue;
            f.gameObject.SetActive(_fireNear && !sleeping);
            var x = -w / 2 + w * (i + 0.5f) / _flames.Length;
            var s = 3.2f + 0.5f * Mathf.Sin(t * 8f + i * 1.7f);
            f.transform.localPosition = new Vector3(x, -h / 2 + 0.35f, -0.1f);
            f.transform.localScale = new Vector3(s, s * (1.05f + 0.1f * Mathf.Sin(t * 11f + i)), 1);
        }
    }

    private static void Build(HudManager hud)
    {
        _root = new GameObject("TB_VisaoPrejudicada") { layer = hud.gameObject.layer };
        _root.transform.SetParent(hud.transform, false);
        _root.transform.localPosition = new Vector3(0, 0, -0.9f); // z pequeno: nunca atrás da câmera

        var tint = new GameObject("Camada") { layer = _root.layer };
        tint.transform.SetParent(_root.transform, false);
        _tint = tint.AddComponent<SpriteRenderer>();
        _tint.sprite = BloxPanel.WhiteSprite();
        _tint.sortingOrder = 350;

        var zzz = RoleIcons.GetByName("Sono");
        if (zzz != null)
        {
            var go = new GameObject("Zzz") { layer = _root.layer };
            go.transform.SetParent(_root.transform, false);
            go.transform.localScale = Vector3.one * 4f;
            _zzz = go.AddComponent<SpriteRenderer>();
            _zzz.sprite = zzz;
            _zzz.sortingOrder = 352;
        }
        var fire = RoleIcons.GetByName("Fogo");
        if (fire != null)
            for (var i = 0; i < _flames.Length; i++)
            {
                var go = new GameObject("Chama") { layer = _root.layer };
                go.transform.SetParent(_root.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = fire;
                sr.color = new Color(1, 1, 1, 0.85f);
                sr.sortingOrder = 351;
                _flames[i] = sr;
            }
    }
}
