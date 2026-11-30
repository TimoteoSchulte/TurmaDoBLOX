using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>Borda colorida em volta da tela (ex.: roxa no Controle do PURPLE). Fica na HUD, acompanha a câmera.</summary>
public sealed class ScreenBorder
{
    private GameObject? _root;
    private readonly SpriteRenderer[] _sides = new SpriteRenderer[4];

    public void Show(Color color)
    {
        var hud = HudManager.Instance;
        var cam = Camera.main;
        if (hud == null || cam == null) return;
        if (_root == null)
        {
            _root = new GameObject("TB_Borda") { layer = hud.gameObject.layer };
            _root.transform.SetParent(hud.transform, false);
            for (var i = 0; i < 4; i++)
            {
                var go = new GameObject("Lado") { layer = _root.layer };
                go.transform.SetParent(_root.transform, false);
                _sides[i] = go.AddComponent<SpriteRenderer>();
                _sides[i].sprite = BloxPanel.WhiteSprite();
                _sides[i].sortingOrder = 400;
            }
        }
        // Tamanho da tela em unidades do mundo (câmera ortográfica).
        var h = cam.orthographicSize * 2f;
        var w = h * cam.aspect;
        const float t = 0.18f;
        Place(0, new Vector2(0, h / 2 - t / 2), new Vector2(w, t));
        Place(1, new Vector2(0, -h / 2 + t / 2), new Vector2(w, t));
        Place(2, new Vector2(-w / 2 + t / 2, 0), new Vector2(t, h));
        Place(3, new Vector2(w / 2 - t / 2, 0), new Vector2(t, h));
        foreach (var s in _sides) s.color = color;
        _root.transform.localPosition = new Vector3(0, 0, -1f); // z pequeno: nunca atrás da câmera
        _root.SetActive(true);
    }

    private void Place(int i, Vector2 pos, Vector2 size)
    {
        _sides[i].transform.localPosition = new Vector3(pos.x, pos.y, 0);
        _sides[i].transform.localScale = new Vector3(size.x, size.y, 1);
    }

    public void Hide() { if (_root != null) _root.SetActive(false); }
}
