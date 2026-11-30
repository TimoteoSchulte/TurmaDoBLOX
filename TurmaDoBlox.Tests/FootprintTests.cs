using System.Linq;
using System.Numerics;
using TurmaDoBlox.Core;
using Xunit;

namespace TurmaDoBlox.Tests;

public class FootprintTests
{
    private static FootprintRules R() => new() { Spacing = 0.5f, Duration = 10f, MaxDistance = 5f, BreakDistance = 2.5f };

    [Fact]
    public void AndandoDeixaPegadasEspacadas()
    {
        var t = new FootprintTrail(R());
        t.Observe(new Vector2(0, 0), 0);
        for (var i = 1; i <= 20; i++) t.Observe(new Vector2(i * 0.1f, 0), i * 0.1f); // anda 2 unidades
        Assert.Equal(4, t.Count);
        var xs = t.Prints.Select(p => p.Position.X).ToArray();
        for (var i = 1; i < xs.Length; i++) Assert.InRange(xs[i] - xs[i - 1], 0.49f, 0.51f);
    }

    [Fact]
    public void PesAlternam()
    {
        var t = new FootprintTrail(R());
        t.Observe(Vector2.Zero, 0); t.Observe(new Vector2(2, 0), 0);
        var feet = t.Prints.Select(p => p.LeftFoot).ToArray();
        for (var i = 1; i < feet.Length; i++) Assert.NotEqual(feet[i], feet[i - 1]);
    }

    [Fact]
    public void ParadoNaoDeixaPegada()
    {
        var t = new FootprintTrail(R());
        for (var i = 0; i < 50; i++) t.Observe(new Vector2(1, 1), i);
        Assert.Equal(0, t.Count);
    }

    [Fact]
    public void ComprimentoMaximoDaTrilha()
    {
        var t = new FootprintTrail(R());
        t.Observe(Vector2.Zero, 0);
        for (var i = 1; i <= 100; i++) t.Observe(new Vector2(i * 0.2f, 0), 0); // 20 unidades
        Assert.Equal(10, t.Count); // 5 / 0,5
        Assert.True(t.Prints.First().Position.X > 14f, "ficam só as mais recentes");
    }

    [Fact]
    public void SomemComOTempo()
    {
        var t = new FootprintTrail(R());
        t.Observe(Vector2.Zero, 0); t.Observe(new Vector2(1, 0), 0);
        t.Observe(new Vector2(2, 0), 5);
        Assert.Equal(4, t.Count);
        t.Expire(10.01f);
        Assert.Equal(2, t.Count);
        t.Expire(15.01f);
        Assert.Equal(0, t.Count);
    }

    [Fact]
    public void PortalOuTeleporteNaoLigaATrilha()
    {
        var t = new FootprintTrail(R());
        t.Observe(Vector2.Zero, 0); t.Observe(new Vector2(1, 0), 0);
        var antes = t.Count;
        t.Observe(new Vector2(20, 20), 1); // saiu de um portal longe
        Assert.Equal(antes, t.Count);
        t.Observe(new Vector2(20.5f, 20), 1);
        Assert.Equal(antes + 1, t.Count);
        Assert.All(t.Prints, p => Assert.False(p.Position.X > 2 && p.Position.X < 19));
    }

    [Fact]
    public void QuebraManualTerminaATrilha()
    {
        var t = new FootprintTrail(R());
        t.Observe(Vector2.Zero, 0); t.Observe(new Vector2(1, 0), 0);
        t.Break();
        t.Observe(new Vector2(2, 0), 0); // primeira posição depois da quebra: só marca
        Assert.Equal(2, t.Count);
    }
}
