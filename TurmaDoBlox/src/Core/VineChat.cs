using HarmonyLib;
using TurmaDoBlox.Abilities.Roles;

namespace TurmaDoBlox.Core;

/// <summary>
/// Chat privado do GREEN com o preso, usando a janela de chat do próprio jogo.
/// Mensagens digitadas durante a sessão não vão para o chat normal: vão pelo RPC das vinhas.
/// Ao terminar, as bolhas são apagadas para não aparecerem na reunião.
/// </summary>
[HarmonyPatch]
public static class VineChat
{
    public static void Open()
    {
        var chat = HudManager.Instance?.Chat;
        if (chat == null) return;
        chat.SetVisible(true);
        if (!chat.IsOpenOrOpening) chat.Toggle();
    }

    public static void Close()
    {
        var chat = HudManager.Instance?.Chat;
        if (chat == null) return;
        chat.chatBubblePool?.ReclaimAll();
        if (chat.IsOpenOrOpening) chat.ForceClosed();
        var me = PlayerControl.LocalPlayer;
        // Vivo e fora de reunião: o chat volta a ficar escondido, como no jogo normal.
        if (me != null && me.Data != null && !me.Data.IsDead && !GameQueries.InMeeting) chat.SetVisible(false);
    }

    public static void Show(PlayerControl sender, string text, bool hideIdentity)
    {
        var chat = HudManager.Instance?.Chat;
        if (chat == null) return;
        chat.AddChat(sender, text, true);
        if (!hideIdentity) return;
        // Última bolha: troca nome e esconde o boneco do GREEN.
        var pool = chat.chatBubblePool;
        if (pool == null || pool.activeChildren == null || pool.activeChildren.Count == 0) return;
        var bubble = pool.activeChildren[pool.activeChildren.Count - 1].TryCast<ChatBubble>();
        if (bubble == null) return;
        bubble.NameText.text = GreenBehaviour.UnknownName;
        bubble.NameText.color = UnityEngine.Color.white;
        if (bubble.Player != null) bubble.Player.gameObject.SetActive(false);
        if (bubble.ColorBlindName != null) bubble.ColorBlindName.text = "";
    }

    /// <summary>Durante a sessão, texto digitado vira mensagem das vinhas (não vai para o chat normal).</summary>
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendFreeChat)), HarmonyPrefix]
    public static bool InterceptFreeChat(ChatController __instance)
    {
        if (!ModState.Active || GreenBehaviour.LocalSession() == null || GameQueries.InMeeting) return true;
        var text = __instance.freeChatField.Text;
        if (!string.IsNullOrWhiteSpace(text)) GreenBehaviour.RpcVineChat(PlayerControl.LocalPlayer, text);
        __instance.freeChatField.Clear();
        return false;
    }

    /// <summary>Chat rápido fica bloqueado durante a sessão (evita mandar mensagem para todos sem querer).</summary>
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendQuickChat)), HarmonyPrefix]
    public static bool BlockQuickChat() => !(ModState.Active && GreenBehaviour.LocalSession() != null && !GameQueries.InMeeting);
}
