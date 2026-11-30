using System.Collections.Generic;
using TurmaDoBlox.Roles;

namespace TurmaDoBlox.Abilities;

/// <summary>Liga RoleId → implementação. Vazio na Fase 1; cada função se registra quando for implementada.</summary>
public static class AbilityRegistry
{
    private static readonly Dictionary<RoleId, RoleBehaviour> _behaviours = new();

    public static void Register(RoleBehaviour b) => _behaviours[b.Id] = b;
    public static bool TryGet(RoleId id, out RoleBehaviour b) => _behaviours.TryGetValue(id, out b!);
    public static IEnumerable<RoleBehaviour> All => _behaviours.Values;

    public static void BroadcastMeetingStart() { foreach (var b in _behaviours.Values) b.OnMeetingStart(); }
    public static void BroadcastMeetingEnd() { foreach (var b in _behaviours.Values) b.OnMeetingEnd(); }
    public static void BroadcastRoleSwitch() { foreach (var b in _behaviours.Values) b.OnRoleSwitch(); }
    public static void BroadcastMatchEnd() { foreach (var b in _behaviours.Values) b.OnMatchEnd(); }
}
