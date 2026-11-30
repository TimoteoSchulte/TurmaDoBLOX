namespace TurmaDoBlox.Core;

/// <summary>Consultas de estado do jogo usadas por várias funções.</summary>
public static class GameQueries
{
    public static bool IsLightsSabotaged()
    {
        var ship = ShipStatus.Instance;
        if (ship == null || !ship.Systems.ContainsKey(SystemTypes.Electrical)) return false;
        var sw = ship.Systems[SystemTypes.Electrical].TryCast<SwitchSystem>();
        return sw != null && sw.IsActive;
    }

    public static bool InMeeting => MeetingHud.Instance != null;

    public static LifeSuppSystemType? LifeSupport()
    {
        var ship = ShipStatus.Instance;
        if (ship == null || !ship.Systems.ContainsKey(SystemTypes.LifeSupp)) return null;
        return ship.Systems[SystemTypes.LifeSupp].TryCast<LifeSuppSystemType>();
    }

    public static bool IsOxygenSabotaged()
    {
        var life = LifeSupport();
        return life != null && life.IsActive;
    }
}
