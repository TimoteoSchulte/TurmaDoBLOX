using System.Collections.Generic;
using System.Linq;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Abilities.Roles;

/// <summary>
/// SHOKE (tripulante, roxo).
/// 1) Velocidade elétrica: mais rápido enquanto as luzes estiverem sabotadas; volta ao normal quando consertam.
///    O movimento do próprio jogador é sincronizado pelo jogo, então mudar a velocidade local já vale para todos.
/// 2) Facilidade nas tarefas: o host envia a lista de tarefas do SHOKE com uma a menos (a barra de tarefas da
///    tripulação conta o total certo, porque o total vem da lista enviada pelo host).
/// </summary>
public sealed class ShokeBehaviour : RoleBehaviour
{
    public override RoleId Id => RoleId.Shoke;

    private static readonly HashSet<byte> _tasksReduced = new();

    // ---------- Velocidade elétrica ----------
    /// <summary>
    /// Bônus somado ao multiplicador de velocidade da sala (ex.: sala 1,75x → SHOKE 2,25x no apagão).
    /// Aplicado no patch de PlayerPhysics.TrueSpeed (velocidade final que o jogo usa para mover).
    /// Só no dono do personagem: o movimento dele já é sincronizado pelo jogo para todos.
    /// </summary>
    public static float SpeedBonusFor(PlayerPhysics physics)
    {
        if (!ModState.Active || physics == null) return 0f;
        var pc = physics.myPlayer;
        if (pc == null || pc.Data == null || pc.Data.IsDead || !pc.AmOwner) return 0f;
        if (PlayerStateManager.RoleOf(pc.PlayerId) != RoleId.Shoke) return 0f;
        if (!GameQueries.IsLightsSabotaged()) return 0f;
        return BloxConfig.ShokeBonusVelocidade.Value;
    }

    // ---------- Facilidade nas tarefas (só no host) ----------
    public static void ResetTaskReductions() => _tasksReduced.Clear();

    /// <summary>Recebe a lista que o host vai enviar e tira uma tarefa, uma única vez por partida.</summary>
    public static byte[]? ReduceTasksIfShoke(byte playerId, byte[] taskTypeIds)
    {
        if (PlayerStateManager.RoleOf(playerId) != RoleId.Shoke) return null;
        if (_tasksReduced.Contains(playerId) || taskTypeIds.Length <= 1) return null;
        _tasksReduced.Add(playerId);
        return ReduceByOne(taskTypeIds);
    }

    /// <summary>Remove a última tarefa da lista. Puro, para teste.</summary>
    public static byte[] ReduceByOne(byte[] ids) => ids.Length <= 1 ? ids : ids.Take(ids.Length - 1).ToArray();
}
