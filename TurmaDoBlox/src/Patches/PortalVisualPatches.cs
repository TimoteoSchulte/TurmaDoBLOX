using System.Collections.Generic;
using HarmonyLib;
using TurmaDoBlox.Core;
using UnityEngine;

namespace TurmaDoBlox.Patches;

/// <summary>
/// Dutos viram portais: o desenho original do duto fica escondido e um portal (mesmo desenho do PARADOX) gira no lugar.
/// Quem pode usar: impostores e PARADOX (ver ParadoxBehaviour). Entrar/sair mostra o portal abrindo.
/// </summary>
[HarmonyPatch]
public static class PortalVisualPatches
{
    private static readonly List<Transform> _portals = new();
    private static readonly List<(SpriteRenderer sr, float born)> _flashes = new();
    private const float FlashSeconds = 0.6f;

    [HarmonyPatch(typeof(Vent), nameof(Vent.Start)), HarmonyPostfix]
    public static void ReplaceVentArt(Vent __instance)
    {
        if (!ModState.LocalEnabled || __instance.myRend == null) return;
        var sprite = RoleIcons.GetByName("Paradox");
        if (sprite == null) return;

        var portal = new GameObject("TB_Portal") { layer = __instance.gameObject.layer };
        portal.transform.SetParent(__instance.transform, false);
        portal.transform.localPosition = new Vector3(0, 0.05f, 0f);
        portal.transform.localScale = Vector3.one * 2.0f;
        var sr = portal.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        // Mesma camada, ordem e material do duto original: a sombra/visão do jogo cobre o portal igual cobre o mapa.
        sr.sortingLayerID = __instance.myRend.sortingLayerID;
        sr.sortingOrder = __instance.myRend.sortingOrder;
        sr.material = __instance.myRend.material;
        __instance.myRend.enabled = false; // a animação do duto continua mexendo neste, mas ele não aparece
        _portals.Add(portal.transform);
    }

    // Efeito de viagem: o portal "abre" (cresce e some) na entrada e na saída. Roda em todos os clientes.
    [HarmonyPatch(typeof(Vent), nameof(Vent.EnterVent)), HarmonyPostfix]
    public static void OnEnter(Vent __instance) => Flash(__instance);

    [HarmonyPatch(typeof(Vent), nameof(Vent.ExitVent)), HarmonyPostfix]
    public static void OnExit(Vent __instance) => Flash(__instance);

    private static void Flash(Vent vent)
    {
        if (!ModState.LocalEnabled || vent == null || vent.myRend == null) return;
        var sprite = RoleIcons.GetByName("Paradox");
        if (sprite == null) return;
        var go = new GameObject("TB_PortalFlash") { layer = vent.gameObject.layer };
        go.transform.SetParent(vent.transform, false);
        go.transform.localPosition = new Vector3(0, 0.05f, -0.0005f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = vent.myRend.sortingLayerID;
        sr.sortingOrder = vent.myRend.sortingOrder;
        sr.material = vent.myRend.material; // fora da visão, a sombra esconde
        _flashes.Add((sr, Time.time));
    }

    /// <summary>Giro lento do portal (chamado a cada quadro).</summary>
    public static void Animate()
    {
        for (var i = _portals.Count - 1; i >= 0; i--)
        {
            var t = _portals[i];
            if (t == null) { _portals.RemoveAt(i); continue; }
            t.Rotate(0, 0, -40f * Time.deltaTime);
        }
        for (var i = _flashes.Count - 1; i >= 0; i--)
        {
            var (sr, born) = _flashes[i];
            var k = (Time.time - born) / FlashSeconds;
            if (sr == null || k >= 1f) { if (sr != null) Object.Destroy(sr.gameObject); _flashes.RemoveAt(i); continue; }
            sr.transform.localScale = Vector3.one * (2f + 2.5f * k);
            sr.transform.Rotate(0, 0, -400f * Time.deltaTime);
            sr.color = new Color(1f, 1f, 1f, 1f - k);
        }
    }
}
