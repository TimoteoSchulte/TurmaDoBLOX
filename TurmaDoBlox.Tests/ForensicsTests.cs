using System;
using System.Linq;
using TurmaDoBlox.Core;
using Xunit;

namespace TurmaDoBlox.Tests;

public class ForensicsTests
{
    [Fact]
    public void TodoCorpoEntraNaReuniao_ComSalaDaMorte_UmaVezSo()
    {
        var a = new ForensicArchive();
        a.RecordKill(3, "Ana", "#FF0000", "Navegação", 7);
        a.RecordKill(4, "Beto", "#00FF00", "Elétrico", 7); // não reportado
        a.OnMeeting();
        a.OnMeeting(); // os mesmos corpos não duplicam
        Assert.Equal(2, a.Bodies.Count);
        Assert.Equal(new[] { "Navegação", "Elétrico" }, a.Bodies.Select(b => b.Room));
        Assert.All(a.Bodies, b => Assert.Equal(1, b.Meeting));
    }

    [Fact]
    public void RegistrosAntigosFicam_NovosEntramNaReuniaoSeguinte()
    {
        var a = new ForensicArchive();
        a.RecordKill(1, "Bia", "#00FF00", "Elétrico", 5); a.OnMeeting();
        a.OnMeeting(); // reunião sem mortes novas
        a.RecordKill(2, "Caio", "#0000FF", "O2", 5); a.OnMeeting();
        Assert.Equal(2, a.Bodies.Count);
        Assert.Equal(new[] { 1, 3 }, a.Bodies.Select(b => b.Meeting));
    }

    [Fact]
    public void ComparacaoPorCor_EhPistaNaoIdentificacao()
    {
        var a = new ForensicArchive();
        a.AddSample(new BloodSample("corpo de Ana", 2, true, 3));
        var x = new BloodSample("Davi", 2, false, null);
        var y = new BloodSample("Eva", 1, false, null);
        a.AddSample(x); a.AddSample(y);
        Assert.Equal(new byte[] { 3 }, a.MatchesFor(x));
        Assert.Empty(a.MatchesFor(y));
        Assert.True(a.HasSuspectSampleFrom(3));
    }

    [Fact]
    public void DnaUnico_ParaCadaJogador()
    {
        var ids = Enumerable.Range(0, 15).Select(i => (byte)i).ToList();
        for (var seed = 0; seed < 50; seed++)
        {
            var dna = BloodPalette.AssignUnique(ids, new Random(seed));
            Assert.Equal(15, dna.Count);
            Assert.Equal(15, dna.Values.Distinct().Count());
        }
    }

    [Fact]
    public void DnaIgualAoDoCrime_IdentificaOAssassino()
    {
        var a = new ForensicArchive();
        var dna = BloodPalette.AssignUnique(new byte[] { 1, 2, 3, 4 }, new Random(4));
        a.RecordKill(1, "Ana", "#FF0000", "O2", 3);
        a.Analyze(1, dna[3]); // sangue do assassino (jogador 3) no corpo
        foreach (var p in new byte[] { 2, 3, 4 })
        {
            var s = new BloodSample($"j{p}", dna[p], false, null);
            Assert.Equal(p == 3, a.MatchesFor(s).Count > 0);
        }
    }
}
