namespace TurmaDoBlox.Core;

/// <summary>
/// Liga/desliga o mod. Quando desligado, todos os patches retornam cedo e a partida é Among Us normal.
/// O valor efetivo da partida é o do HOST (sincronizado ao iniciar); a opção local só vale no lobby do próprio host.
/// </summary>
public static class ModState
{
    /// <summary>Preferência local (config). O host a usa ao criar a sala.</summary>
    public static bool LocalEnabled { get; set; } = true;

    /// <summary>Valor ativo na partida atual, recebido do host via RPC.</summary>
    public static bool MatchEnabled { get; set; }

    public static bool Active => MatchEnabled;
}
