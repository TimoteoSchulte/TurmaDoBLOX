using System;

namespace TurmaDoBlox.Roles;

/// <summary>
/// Idioma dos textos do mod (lógica pura, testável). No jogo, <see cref="Provider"/> lê o idioma escolhido
/// no Among Us: português (Brasil/Portugal) = português; qualquer outro = inglês.
/// </summary>
public static class Lang
{
    /// <summary>Diz se o jogador está em inglês. Sem provedor (testes): português.</summary>
    public static Func<bool>? Provider { get; set; }

    public static bool English => Provider != null && Provider();

    /// <summary>Escolhe o texto do idioma atual.</summary>
    public static string T(string pt, string en) => English ? en : pt;
}
