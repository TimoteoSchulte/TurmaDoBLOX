namespace TurmaDoBlox.Roles;

/// <summary>Identificadores estáveis das 10 funções. Os valores numéricos vão pela rede: não reordenar.</summary>
public enum RoleId : byte
{
    None = 0,
    // Tripulantes
    Shoke = 1,
    Sensei = 2,
    Flame = 3,
    Green = 4,
    Paint = 5,
    Paradox = 6,
    // Impostores
    Purple = 101,
    Injusticeiro = 102,
    Ted = 103,
    Piromaniaco = 104,
}

public enum RoleTeam : byte { Crewmate, Impostor }

/// <summary>IDs de cor do Among Us (Palette.PlayerColors). Só as usadas como cores representativas.</summary>
public enum AmongUsColor : byte
{
    Red = 0, Blue = 1, Green = 2, Pink = 3, Orange = 4, Yellow = 5,
    Black = 6, White = 7, Purple = 8, Brown = 9, Cyan = 10, Lime = 11,
}
