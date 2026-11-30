using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TurmaDoBlox.Core;
using Xunit;

namespace TurmaDoBlox.Tests;

public class InjusticeiroTests
{
    // Mapa: duas salas ligadas por um corredor no meio; parede no resto da coluna 5.
    private static bool[,] Map()
    {
        var m = new bool[11, 7];
        for (var x = 0; x < 11; x++) for (var y = 0; y < 7; y++) m[x, y] = true;
        for (var y = 0; y < 7; y++) if (y != 3) m[5, y] = false;
        return m;
    }

    [Fact]
    public void CaminhoPassaPelaPorta_NaoAtravessaParede()
    {
        var path = GridPath.Find(Map(), (0, 0), (10, 6));
        Assert.NotNull(path);
        Assert.Contains((5, 3), path!);
        Assert.DoesNotContain(path!, p => p.x == 5 && p.y != 3);
    }

    [Fact]
    public void SemPassagem_SemCaminho()
    {
        var m = Map(); m[5, 3] = false;
        Assert.Null(GridPath.Find(m, (0, 0), (10, 6)));
    }

    [Fact]
    public void NaoCortaQuinaDeParede()
    {
        var m = new bool[3, 3];
        for (var x = 0; x < 3; x++) for (var y = 0; y < 3; y++) m[x, y] = true;
        m[1, 0] = false; m[0, 1] = false;
        Assert.Null(GridPath.Find(m, (0, 0), (1, 1)));
    }

    [Fact]
    public void Deterministico_MesmoCaminhoSempre()
    {
        var a = GridPath.Find(Map(), (0, 0), (10, 6));
        var b = GridPath.Find(Map(), (0, 0), (10, 6));
        Assert.Equal(a, b);
    }

    [Fact]
    public void AndarilhoAndaNaVelocidadeEParaNoLimite()
    {
        var pts = new List<Vector2> { new(0, 0), new(10, 0), new(10, 10) };
        var w = new PathWalker(pts, 2f, 15f);
        Assert.Equal(new Vector2(4, 0), w.PositionAt(2f));
        Assert.Equal(new Vector2(10, 2), w.PositionAt(6f));
        Assert.Equal(new Vector2(10, 5), w.PositionAt(100f)); // parou em 15 de comprimento
        Assert.True(w.Finished(7.5f));
        Assert.False(w.Finished(7f));
    }

    [Fact]
    public void RastroFalsoGeraPegadasIguaisAsReais()
    {
        // O andarilho alimenta a mesma trilha usada pelas pegadas reais: mesmo espaçamento e limites.
        var rules = new FootprintRules();
        var fake = new FootprintTrail(rules);
        var real = new FootprintTrail(rules);
        var w = new PathWalker(new List<Vector2> { new(0, 0), new(6, 0) }, 2.5f, 100f);
        for (var t = 0f; t <= 3f; t += 1f / 30) { fake.Observe(w.PositionAt(t), t); real.Observe(w.PositionAt(t), t); }
        Assert.Equal(real.Prints.Select(p => (p.Position, p.AngleDeg, p.LeftFoot)), fake.Prints.Select(p => (p.Position, p.AngleDeg, p.LeftFoot)));
    }
}
