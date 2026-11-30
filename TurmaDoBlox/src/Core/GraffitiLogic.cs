using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TurmaDoBlox.Core;

/// <summary>Tipos de lacuna que um modelo de pichação pode ter.</summary>
public enum GraffitiSlot : byte { Cor, Jogador, Local }

/// <summary>
/// Modelos de pichação do PAINT (lógica pura e testável).
/// Só existem modelos pré-definidos; as lacunas são preenchidas escolhendo de listas. Não há texto livre.
/// Os modelos vêm da configuração do host e passam por um filtro (sem tags, tamanho limitado, só lacunas conhecidas).
/// </summary>
public static class GraffitiLogic
{
    public const string DefaultTemplates =
        "[COR] matou [COR]|[JOGADOR] é inocente|[JOGADOR] é suspeito|[COR] matou um tripulante|[JOGADOR] estava em [LOCAL]";

    /// <summary>Os mesmos modelos padrão em inglês (mesma ordem e mesmas lacunas).</summary>
    public const string DefaultTemplatesEn =
        "[COR] killed [COR]|[JOGADOR] is innocent|[JOGADOR] is suspicious|[COR] killed a crewmate|[JOGADOR] was in [LOCAL]";

    /// <summary>Modelo no idioma do jogador: os padrões têm versão em inglês; modelos personalizados ficam como estão.</summary>
    public static string Localize(string template)
    {
        if (!TurmaDoBlox.Roles.Lang.English) return template;
        var i = Array.IndexOf(DefaultTemplates.Split('|'), template);
        return i >= 0 ? DefaultTemplatesEn.Split('|')[i] : template;
    }

    /// <summary>Nome da lacuna para mostrar no editor.</summary>
    public static string SlotName(GraffitiSlot s) => s switch
    {
        GraffitiSlot.Cor => TurmaDoBlox.Roles.Lang.T("[COR]", "[COLOR]"),
        GraffitiSlot.Jogador => TurmaDoBlox.Roles.Lang.T("[JOGADOR]", "[PLAYER]"),
        _ => TurmaDoBlox.Roles.Lang.T("[LOCAL]", "[PLACE]"),
    };

    public const int MaxTemplateLength = 60;
    public const int MaxSlots = 3;
    private static readonly Regex Token = new(@"\[(COR|JOGADOR|LOCAL)\]");
    private static readonly Regex AnyBracket = new(@"\[[^\]]*\]");

    /// <summary>Lê os modelos ("a|b|c") e descarta os inválidos. Se nada sobrar, usa os padrões.</summary>
    public static List<string> ParseTemplates(string? config)
    {
        var list = (config ?? "").Split('|')
            .Select(Sanitize)
            .Where(IsValid)
            .Distinct()
            .ToList();
        return list.Count > 0 ? list : DefaultTemplates.Split('|').ToList();
    }

    /// <summary>Tira caracteres que poderiam virar formatação/injeção (tags &lt;&gt;, quebras de linha) e espaços extras.</summary>
    public static string Sanitize(string s)
    {
        s = (s ?? "").Replace("<", "").Replace(">", "").Replace("\n", " ").Replace("\r", " ").Replace("\t", " ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    public static bool IsValid(string template)
    {
        if (string.IsNullOrWhiteSpace(template) || template.Length > MaxTemplateLength) return false;
        // Todo [..] precisa ser uma lacuna conhecida.
        foreach (Match m in AnyBracket.Matches(template)) if (!Token.IsMatch(m.Value)) return false;
        var slots = Slots(template).Count;
        return slots >= 1 && slots <= MaxSlots;
    }

    public static List<GraffitiSlot> Slots(string template) =>
        Token.Matches(template).Cast<Match>().Select(m => m.Groups[1].Value switch
        {
            "COR" => GraffitiSlot.Cor,
            "JOGADOR" => GraffitiSlot.Jogador,
            _ => GraffitiSlot.Local,
        }).ToList();

    /// <summary>Monta a frase trocando as lacunas, na ordem, pelos valores escolhidos (já em texto, vindos de listas).</summary>
    public static string Render(string template, IReadOnlyList<string> values)
    {
        var i = 0;
        return Token.Replace(template, _ => i < values.Count ? Sanitize(values[i++]) : "?");
    }
}
