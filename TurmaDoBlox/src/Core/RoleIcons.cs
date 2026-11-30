using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TurmaDoBlox.Roles;
using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>Ícones das funções (Assets/Icons/*.png, embutidos na DLL). Carregados uma vez e reutilizados.</summary>
public static class RoleIcons
{
    private static readonly Dictionary<string, Sprite?> _cache = new();

    public static Sprite? Get(RoleId id) => GetByName(id.ToString());

    /// <summary>Qualquer ícone de Assets/Icons pelo nome do arquivo (sem .png), ex.: "Prancheta".</summary>
    public static Sprite? GetByName(string name)
    {
        if (_cache.TryGetValue(name, out var s) && s != null) return s;
        s = Load($"TurmaDoBlox.Assets.Icons.{name}.png");
        _cache[name] = s;
        return s;
    }

    private static readonly Dictionary<string, Sprite?> _buttons = new();

    /// <summary>Arte de botão de habilidade (Assets/Buttons), no tamanho dos botões do jogo.</summary>
    public static Sprite? GetButton(string name)
    {
        if (_buttons.TryGetValue(name, out var s) && s != null) return s;
        s = Load($"TurmaDoBlox.Assets.Buttons.{name}.png", 1.15f);
        _buttons[name] = s;
        return s;
    }

    private static Sprite? Load(string resource) => Load(resource, 0.35f);

    /// <summary>Ícone com uma largura no mundo escolhida (sem cache), ex.: o logo do criador.</summary>
    public static Sprite? GetSized(string name, float worldWidth) => Load($"TurmaDoBlox.Assets.Icons.{name}.png", worldWidth);

    private static Sprite? Load(string resource, float worldWidth)
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
            if (stream == null) { TurmaDoBloxPlugin.Logger.LogWarning($"Ícone não encontrado: {resource}"); return null; }
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            var tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            ImageConversion.LoadImage(tex, ms.ToArray(), false);
            tex.hideFlags |= HideFlags.HideAndDontSave;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / worldWidth);
            sprite.hideFlags |= HideFlags.HideAndDontSave;
            return sprite;
        }
        catch (Exception e)
        {
            TurmaDoBloxPlugin.Logger.LogError($"Falha ao carregar ícone {resource}: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Coloca o ícone à esquerda de um rótulo (dentro de listas com rolagem: respeita a máscara).
    /// </summary>
    public static SpriteRenderer? Attach(Transform parent, RoleId id, SpriteRenderer? reference, Vector3 localPos, float size = 0.35f)
    {
        var sprite = Get(id);
        if (sprite == null) return null;
        var go = new GameObject($"TB_Icon_{id}");
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * (size / 0.35f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (reference != null)
        {
            sr.sortingLayerID = reference.sortingLayerID;
            sr.sortingOrder = reference.sortingOrder + 2;
            sr.maskInteraction = reference.maskInteraction;
            sr.material = reference.material;
        }
        return sr;
    }
}
