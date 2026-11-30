using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurmaDoBlox.Core;

/// <summary>
/// Janela simples no estilo do Among Us (fundo escuro com borda branca, título, linhas com botão, X para fechar).
/// Usada pela prancheta do FLAME e reaproveitável pelas outras funções (listas de jogadores, mapas...).
/// Fica a poucas unidades à frente do pai (z pequeno), para nunca ficar atrás da câmera.
/// </summary>
public sealed class BloxPanel
{
    private const int Order = 300;
    public GameObject Root { get; }
    private readonly TextMeshPro _template;
    private readonly TextMeshPro _title;
    private readonly TextMeshPro _footer;
    private readonly Vector2 _size;
    private readonly List<GameObject> _rows = new();
    private float _rowY;

    public bool IsOpen => Root != null && Root.activeSelf;

    public BloxPanel(Transform parent, TextMeshPro fontTemplate, Vector2 size, string title, Vector3 localPos)
    {
        _template = fontTemplate;
        _size = size;
        Root = new GameObject("TB_Panel") { layer = parent.gameObject.layer };
        Root.transform.SetParent(parent, false);
        Root.transform.localPosition = localPos;

        Rect(Root.transform, "Borda", Vector3.zero, size + new Vector2(0.12f, 0.12f), Color.white, Order);
        Rect(Root.transform, "Fundo", new Vector3(0, 0, -0.01f), size, new Color(0.08f, 0.08f, 0.1f, 0.97f), Order + 1);

        _title = Text(Root.transform, title, new Vector3(0, size.y / 2 - 0.35f, -0.02f), new Vector2(size.x - 1f, 0.5f), 2.6f, TextAlignmentOptions.Center);
        _footer = Text(Root.transform, "", new Vector3(0, -size.y / 2 + 0.35f, -0.02f), new Vector2(size.x - 0.4f, 0.5f), 1.5f, TextAlignmentOptions.Center);

        Button(Root.transform, "X", new Vector3(size.x / 2 - 0.35f, size.y / 2 - 0.35f, -0.03f), new Vector2(0.45f, 0.45f),
            new Color(0.75f, 0.15f, 0.15f), Close);
        ClearRows();
        Root.SetActive(false);
    }

    /// <summary>Troca o fundo liso por uma arte (ex.: janela de tarefa no estilo do jogo), esticada no tamanho da janela.</summary>
    public void UseArt(Sprite? art)
    {
        if (art == null || Root.transform.Find("TB_Art") != null) return;
        foreach (var n in new[] { "Borda", "Fundo" }) { var t = Root.transform.Find(n); if (t != null) t.gameObject.SetActive(false); }
        var go = new GameObject("TB_Art") { layer = Root.layer };
        go.transform.SetParent(Root.transform, false);
        go.transform.localPosition = new Vector3(0, 0, -0.005f);
        var b = art.bounds.size;
        go.transform.localScale = new Vector3((_size.x + 0.3f) / b.x, (_size.y + 0.3f) / b.y, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = art;
        sr.sortingOrder = Order + 1;
    }

    public void Open() => Root.SetActive(true);
    public void Close() { if (Root != null) Root.SetActive(false); }
    public void SetTitle(string t) => _title.text = t;
    public void SetFooter(string t) => _footer.text = t;

    public void ClearRows()
    {
        foreach (var r in _rows) if (r != null) Object.Destroy(r);
        _rows.Clear();
        _rowY = _size.y / 2 - 0.95f;
    }

    /// <summary>Cabeçalho de seção (texto em negrito, sem botão).</summary>
    public void AddHeader(string text)
    {
        var row = NewRow();
        Text(row.transform, $"<b>{text}</b>", new Vector3(0, 0, 0), new Vector2(_size.x - 0.6f, 0.4f), 1.9f, TextAlignmentOptions.Left);
        _rowY -= 0.45f;
    }

    /// <summary>Linha: texto à esquerda e, se houver, botão à direita.</summary>
    public void AddRow(string text, string? buttonLabel = null, Action? onClick = null, Color? buttonColor = null)
    {
        var row = NewRow();
        var textWidth = buttonLabel == null ? _size.x - 0.6f : _size.x - 2.4f;
        var t = Text(row.transform, text, new Vector3(-(_size.x - 0.6f - textWidth) / 2, 0, 0), new Vector2(textWidth, 0.42f), 1.6f, TextAlignmentOptions.Left);
        t.enableWordWrapping = false;
        if (buttonLabel != null && onClick != null)
            Button(row.transform, buttonLabel, new Vector3(_size.x / 2 - 1.0f, 0, -0.01f), new Vector2(1.6f, 0.36f),
                buttonColor ?? new Color(0.2f, 0.55f, 0.85f), onClick);
        _rowY -= 0.45f;
    }

    // ---------- peças soltas (cartões) — somem no ClearRows ----------
    /// <summary>Imagem dentro da janela (ex.: tripulante na cor da vítima). Posição local ao centro da janela.</summary>
    public void AddImage(Sprite? sprite, Color color, Vector2 pos, float height, int orderOffset = 6)
    {
        if (sprite == null) return;
        var go = new GameObject("TB_Img") { layer = Root.layer };
        go.transform.SetParent(Root.transform, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, -0.03f);
        go.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.color = color; sr.sortingOrder = Order + orderOffset;
        _rows.Add(go);
    }

    public void AddTextAt(string text, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var holder = new GameObject("TB_TextAt") { layer = Root.layer };
        holder.transform.SetParent(Root.transform, false);
        holder.transform.localPosition = new Vector3(pos.x, pos.y, -0.03f);
        Text(holder.transform, text, Vector3.zero, size, fontSize, align);
        _rows.Add(holder);
    }

    public void AddButtonAt(string label, Vector2 pos, Vector2 size, Color color, Action onClick)
    {
        var holder = new GameObject("TB_ButtonAt") { layer = Root.layer };
        holder.transform.SetParent(Root.transform, false);
        holder.transform.localPosition = new Vector3(pos.x, pos.y, -0.04f);
        Button(holder.transform, label, Vector3.zero, size, color, onClick);
        _rows.Add(holder);
    }

    /// <summary>Retângulo (fundo de cartão).</summary>
    public void AddBox(Vector2 pos, Vector2 size, Color color)
    {
        var holder = new GameObject("TB_Box") { layer = Root.layer };
        holder.transform.SetParent(Root.transform, false);
        holder.transform.localPosition = new Vector3(pos.x, pos.y, -0.02f);
        Rect(holder.transform, "Borda", Vector3.zero, size + new Vector2(0.06f, 0.06f), new Color(0, 0, 0, 0.9f), Order + 2);
        Rect(holder.transform, "Fundo", new Vector3(0, 0, -0.001f), size, color, Order + 3);
        _rows.Add(holder);
    }

    public Vector2 Size => _size;

    private GameObject NewRow()
    {
        var row = new GameObject("TB_Row") { layer = Root.layer };
        row.transform.SetParent(Root.transform, false);
        row.transform.localPosition = new Vector3(0, _rowY, -0.02f);
        _rows.Add(row);
        return row;
    }

    // ---------- peças ----------
    private TextMeshPro Text(Transform parent, string text, Vector3 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        var t = Object.Instantiate(_template, parent);
        t.name = "TB_Text";
        foreach (var tr in t.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tr);
        t.gameObject.layer = Root.layer;
        t.transform.localPosition = pos;
        t.transform.localScale = Vector3.one;
        t.transform.localRotation = Quaternion.identity;
        t.rectTransform.sizeDelta = size;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMax = fontSize;
        t.fontSizeMin = fontSize * 0.5f;
        t.color = Color.white;
        t.text = text;
        t.sortingOrder = Order + 5;
        return t;
    }

    private void Button(Transform parent, string label, Vector3 pos, Vector2 size, Color color, Action onClick)
    {
        var go = new GameObject("TB_Button") { layer = Root.layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        Rect(go.transform, "Borda", Vector3.zero, size + new Vector2(0.06f, 0.06f), Color.white, Order + 2);
        var bg = Rect(go.transform, "Fundo", new Vector3(0, 0, -0.005f), size, color, Order + 3);
        Text(go.transform, label, new Vector3(0, 0, -0.01f), size, 1.6f, TextAlignmentOptions.Center);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        var pb = go.AddComponent<PassiveButton>();
        pb.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        pb.OnClick.AddListener((UnityEngine.Events.UnityAction)onClick);
        pb.OnMouseOver = new UnityEngine.Events.UnityEvent();
        pb.OnMouseOut = new UnityEngine.Events.UnityEvent();
        pb.OnMouseOver.AddListener((UnityEngine.Events.UnityAction)(() => bg.color = color * 1.25f));
        pb.OnMouseOut.AddListener((UnityEngine.Events.UnityAction)(() => bg.color = color));
    }

    private SpriteRenderer Rect(Transform parent, string name, Vector3 pos, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name) { layer = Root.layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WhiteSprite();
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    private static Sprite? _white;
    public static Sprite WhiteSprite()
    {
        if (_white != null) return _white;
        var tex = new Texture2D(4, 4);
        var px = new Color[16];
        for (var i = 0; i < 16; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        tex.hideFlags |= HideFlags.HideAndDontSave;
        _white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        _white.hideFlags |= HideFlags.HideAndDontSave;
        return _white;
    }

    public void Destroy() { if (Root != null) Object.Destroy(Root); }
}
