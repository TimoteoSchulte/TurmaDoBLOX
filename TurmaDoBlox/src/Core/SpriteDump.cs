using System.IO;
using BepInEx;
using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>
/// Ferramenta de estudo de arte: salva (uma vez) as imagens dos botões originais do jogo em BepInEx/TB_Referencias,
/// para desenharmos os botões das funções exatamente no mesmo estilo. Não muda nada no jogo.
/// </summary>
public static class SpriteDump
{
    private static bool _done;

    public static void DumpHudButtons(HudManager hud)
    {
        if (_done || hud == null) return;
        _done = true;
        var dir = Path.Combine(Paths.BepInExRootPath, "TB_Referencias");
        if (Directory.Exists(dir) && Directory.GetFiles(dir, "*.png").Length >= 5) return;
        Directory.CreateDirectory(dir);
        Save(hud.KillButton?.graphic?.sprite, dir, "Matar");
        Save(hud.UseButton?.graphic?.sprite, dir, "Usar");
        Save(hud.ReportButton?.graphic?.sprite, dir, "Notificar");
        Save(hud.ImpostorVentButton?.graphic?.sprite, dir, "Duto");
        Save(hud.SabotageButton?.graphic?.sprite, dir, "Sabotar");
        Save(hud.AbilityButton?.graphic?.sprite, dir, "Habilidade");
        TurmaDoBloxPlugin.Logger.LogInfo($"Referências de arte salvas em {dir}");
    }

    private static void Save(Sprite? sprite, string dir, string name)
    {
        if (sprite == null) return;
        try
        {
            var tex = sprite.texture;
            var r = sprite.textureRect;
            // A textura do jogo não é legível direto: copia para uma RenderTexture e lê o recorte do sprite.
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var outTex = new Texture2D((int)r.width, (int)r.height, TextureFormat.ARGB32, false);
            outTex.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0);
            outTex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), ImageConversion.EncodeToPNG(outTex));
            Object.Destroy(outTex);
        }
        catch (System.Exception e)
        {
            TurmaDoBloxPlugin.Logger.LogWarning($"Não foi possível salvar a referência {name}: {e.Message}");
        }
    }
}
