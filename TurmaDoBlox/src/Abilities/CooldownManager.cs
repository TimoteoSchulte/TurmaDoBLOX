using System.Collections.Generic;

namespace TurmaDoBlox.Abilities;

/// <summary>
/// Sistema central de recarga. O tempo é passado de fora (Time.time no jogo) para manter a classe testável.
/// O host guarda a fonte da verdade; o cliente usa a mesma classe só para desenhar o botão.
/// </summary>
public static class CooldownManager
{
    private static readonly Dictionary<(byte player, string ability), float> _readyAt = new();

    public static bool IsReady(byte player, string ability, float now)
        => !_readyAt.TryGetValue((player, ability), out var t) || now >= t;

    public static float Remaining(byte player, string ability, float now)
        => _readyAt.TryGetValue((player, ability), out var t) && t > now ? t - now : 0f;

    public static void Start(byte player, string ability, float now, float seconds)
        => _readyAt[(player, ability)] = now + seconds;

    /// <summary>Após reunião, recargas recomeçam (comportamento do vanilla para o botão de matar).</summary>
    public static void ResetAll(float now, System.Func<string, float> cooldownFor)
    {
        foreach (var key in new List<(byte, string)>(_readyAt.Keys))
            _readyAt[key] = now + cooldownFor(key.Item2);
    }

    public static void Clear() => _readyAt.Clear();
}
