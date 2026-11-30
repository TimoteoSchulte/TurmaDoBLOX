using System;
using System.Collections.Generic;
using System.Linq;

namespace TurmaDoBlox.Core;

/// <summary>
/// Cores de DNA. Decisão do usuário (2026-11-29): cada jogador tem um DNA ÚNICO; DNA igual ao do crime = foi ele.
/// (O documento original pedia só pistas; mudado com permissão do usuário.) Não tem relação com a cor da roupa.
/// </summary>
public static class BloodPalette
{
    public static readonly (string Nome, string Hex)[] Colors =
    {
        ("Verde-musgo", "#5B7A1F"), ("Azul-bebê", "#8EC9F0"), ("Amarelo-sol", "#FFD21F"), ("Carmim", "#9B111E"),
        ("Roxo-uva", "#6A2C91"), ("Laranja-fogo", "#FF6A13"), ("Rosa-chiclete", "#FF7EB6"), ("Azul-petróleo", "#1F5F7A"),
        ("Marrom-café", "#6F4E37"), ("Cinza-chumbo", "#5A5F66"), ("Turquesa", "#2EC4B6"), ("Vinho", "#6D1A36"),
        ("Lilás", "#C8A2E8"), ("Verde-limão", "#9BE33A"), ("Bege-areia", "#D8C49A"),
    };

    private static readonly string[] NamesEn =
    {
        "Moss green", "Baby blue", "Sun yellow", "Crimson", "Grape purple", "Fire orange", "Bubblegum pink", "Petrol blue",
        "Coffee brown", "Lead gray", "Turquoise", "Wine", "Lilac", "Lime green", "Sand beige",
    };

    /// <summary>Nome da cor de DNA no idioma do jogador.</summary>
    public static string Name(byte c)
    {
        var i = c % Colors.Length;
        return TurmaDoBlox.Roles.Lang.T(Colors[i].Nome, NamesEn[i]);
    }

    /// <summary>Sorteia um DNA diferente para cada jogador (puro, testável). Mais de 15 jogadores: as cores recomeçam.</summary>
    public static Dictionary<byte, byte> AssignUnique(IEnumerable<byte> playerIds, Random rng)
    {
        var order = Enumerable.Range(0, Colors.Length).OrderBy(_ => rng.Next()).ToList();
        var result = new Dictionary<byte, byte>();
        var i = 0;
        foreach (var id in playerIds) result[id] = (byte)order[i++ % order.Count];
        return result;
    }
}

/// <summary>Um corpo registrado no arquivo do FLAME.</summary>
public sealed record BodyRecord(byte VictimId, string VictimName, string VictimColorHex, string Room, int Meeting, byte? KillerId);

/// <summary>Amostra coletada pelo FLAME.</summary>
public sealed record BloodSample(string Origem, byte BloodColor, bool Suspeita, byte? FromBodyOf);

/// <summary>
/// Arquivo forense (dados de uma partida). Lógica pura e testável.
/// Em toda reunião, todo corpo de quem morreu (reportado ou não) entra no arquivo; registros antigos continuam.
/// </summary>
public sealed class ForensicArchive
{
    private readonly Dictionary<byte, (string name, string hex, string room, byte? killer)> _kills = new();
    private readonly List<byte> _killOrder = new();
    private readonly HashSet<byte> _found = new();
    private readonly Dictionary<byte, byte> _analyzed = new(); // corpo → cor do sangue encontrado
    private readonly List<BodyRecord> _bodies = new();
    private readonly List<BloodSample> _samples = new();
    public int MeetingCount { get; private set; }

    public IReadOnlyList<BodyRecord> Bodies => _bodies;
    public IReadOnlyList<BloodSample> Samples => _samples;

    public void RecordKill(byte victimId, string victimName, string victimColorHex, string room, byte? killerId)
    {
        if (!_kills.ContainsKey(victimId)) _killOrder.Add(victimId);
        _kills[victimId] = (victimName, victimColorHex, room, killerId);
    }

    public bool HasKill(byte victimId) => _kills.ContainsKey(victimId);
    public byte? KillerOf(byte victimId) => _kills.TryGetValue(victimId, out var k) ? k.killer : null;

    /// <summary>Uma reunião começou: todos os corpos ainda não arquivados entram, na ordem das mortes.</summary>
    public void OnMeeting()
    {
        MeetingCount++;
        foreach (var v in _killOrder)
        {
            if (_bodies.Any(x => x.VictimId == v)) continue;
            var k = _kills[v];
            _bodies.Add(new BodyRecord(v, k.name, k.hex, k.room, MeetingCount, k.killer));
        }
    }

    /// <summary>O FLAME passou perto do corpo: ele entra na lista do computador antes mesmo da reunião.</summary>
    public bool MarkFound(byte victimId) => _kills.ContainsKey(victimId) && _found.Add(victimId);

    /// <summary>Corpos que o FLAME conhece (arquivados em reunião ou encontrados), na ordem das mortes.</summary>
    public List<(byte id, string name, string hex, string room)> KnownBodies() =>
        _killOrder.Where(v => _found.Contains(v) || _bodies.Any(b => b.VictimId == v))
                  .Select(v => (v, _kills[v].name, _kills[v].hex, _kills[v].room)).ToList();

    public bool IsAnalyzed(byte victimId) => _analyzed.ContainsKey(victimId);
    public byte? AnalysisOf(byte victimId) => _analyzed.TryGetValue(victimId, out var c) ? c : null;

    /// <summary>Análise de DNA no computador da MedBay: registra a cor do sangue do assassino achada no corpo.</summary>
    public bool Analyze(byte victimId, byte killerBloodColor)
    {
        if (!_kills.ContainsKey(victimId) || _analyzed.ContainsKey(victimId)) return false;
        _analyzed[victimId] = killerBloodColor;
        _samples.Add(new BloodSample(TurmaDoBlox.Roles.Lang.T("corpo de ", "body of ") + _kills[victimId].name, killerBloodColor, true, victimId));
        return true;
    }

    public bool HasSuspectSampleFrom(byte victimId) => _samples.Any(s => s.Suspeita && s.FromBodyOf == victimId);

    public void AddSample(BloodSample s) => _samples.Add(s);

    /// <summary>Compara a amostra de um jogador com as suspeitas. Devolve de quais corpos a cor bate.</summary>
    public List<byte> MatchesFor(BloodSample playerSample) =>
        _samples.Where(s => s.Suspeita && s.BloodColor == playerSample.BloodColor && s.FromBodyOf != null)
                .Select(s => s.FromBodyOf!.Value).ToList();

    public void Clear() { _found.Clear(); _analyzed.Clear(); _kills.Clear(); _killOrder.Clear(); _bodies.Clear(); _samples.Clear(); MeetingCount = 0; }
}
