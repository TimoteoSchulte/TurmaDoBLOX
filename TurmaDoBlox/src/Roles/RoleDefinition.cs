using System.Collections.Generic;

namespace TurmaDoBlox.Roles;

/// <summary>Descrição de uma habilidade (só dados; a implementação fica em Abilities/).</summary>
public sealed record AbilityDefinition(
    string Key,          // chave técnica, ex.: "shoke.velocidade_eletrica"
    string NomePtBr,     // texto exibido no jogo
    string DescricaoPtBr,
    bool IsPassive,
    int? MaxUsesPerMatch = null);

/// <summary>Definição de dados de uma função. Sem lógica de jogo — mantém registro separado das habilidades.</summary>
public sealed record RoleDefinition(
    RoleId Id,
    string NomePtBr,
    RoleTeam Team,
    AmongUsColor CorRepresentativa,
    string HexCorUi,
    string DescricaoCurtaPtBr,
    IReadOnlyList<AbilityDefinition> Habilidades,
    string? HexFundoTabela = null,
    string? NomeEn = null,
    string? DescricaoCurtaEn = null)
{
    /// <summary>Nome no idioma do jogador.</summary>
    public string Nome => Lang.English && NomeEn != null ? NomeEn : NomePtBr;
    /// <summary>Descrição curta no idioma do jogador.</summary>
    public string Descricao => Lang.English && DescricaoCurtaEn != null ? DescricaoCurtaEn : DescricaoCurtaPtBr;
}
