using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Abilities;

/// <summary>
/// Base para o comportamento de cada função (um módulo por função em Abilities/Roles/, a partir da Fase 2).
/// Fluxo de uma habilidade ativa:
///   cliente clica → RequestUse (RPC p/ host) → host valida (CanUse) → host envia RPC de efeito a todos → OnEffect.
/// Ganchos de ciclo de vida garantem limpeza em reuniões, mortes, desconexões e fim de partida.
/// </summary>
public abstract class RoleBehaviour
{
    public abstract RoleId Id { get; }
    public RoleDefinition Definition => RoleRegistry.Get(Id);

    /// <summary>Validação no host. Base: vivo, não em reunião, recarga pronta, usos restantes.</summary>
    public virtual bool CanUse(BloxPlayerState user, AbilityDefinition ability, float now, bool inMeeting)
    {
        if (user.IsDead || user.IsDisconnected || inMeeting) return false;
        if (!CooldownManager.IsReady(user.PlayerId, ability.Key, now)) return false;
        if (ability.MaxUsesPerMatch is int max && user.UsesSpent.TryGetValue(ability.Key, out var spent) && spent >= max) return false;
        return true;
    }

    public virtual void OnRoleAssigned(BloxPlayerState self) { }
    public virtual void OnMeetingStart() { }
    public virtual void OnMeetingEnd() { }
    public virtual void OnPlayerDeath(byte playerId) { }
    public virtual void OnPlayerDisconnect(byte playerId) { }
    public virtual void OnMatchEnd() { }
    /// <summary>Troca de função no Jogar Livre: limpa efeitos da função anterior sem apagar dados da partida.</summary>
    public virtual void OnRoleSwitch() => OnMatchEnd();
    public virtual void Update(float deltaTime) { }
}
