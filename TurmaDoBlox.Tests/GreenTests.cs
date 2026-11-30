using System.Numerics;
using TurmaDoBlox.Core;
using Xunit;

namespace TurmaDoBlox.Tests;

public class GreenTests
{
    private static TrapCandidate C(byte id, float x, float y, bool alive = true, bool vent = false) => new(id, new Vector2(x, y), alive, vent);

    [Fact]
    public void QuemPisaNoCirculoEhPreso()
    {
        var v = VineLogic.FindVictim(Vector2.Zero, 0.5f, 1, new[] { C(1, 0, 0), C(2, 0.3f, 0), C(3, 2, 0) });
        Assert.Equal((byte)2, v);
    }

    [Fact]
    public void DonoMortoOuNoPortalNaoDisparam()
    {
        Assert.Null(VineLogic.FindVictim(Vector2.Zero, 0.5f, 1, new[] { C(1, 0, 0), C(2, 0.1f, 0, alive: false), C(3, 0.1f, 0, vent: true) }));
    }

    [Fact]
    public void ForaDoRaioNaoDispara() =>
        Assert.Null(VineLogic.FindVictim(Vector2.Zero, 0.5f, 1, new[] { C(2, 0.51f, 0) }));

    [Fact]
    public void EscolheOMaisPerto()
    {
        Assert.Equal((byte)3, VineLogic.FindVictim(Vector2.Zero, 1f, 1, new[] { C(2, 0.8f, 0), C(3, 0.2f, 0.1f) }));
    }

    [Fact]
    public void Fotossintese_Soma10_DuasVezes_SoComOxigenioSabotado()
    {
        Assert.False(VineLogic.TryPhotosynthesis(false, 0, 2, 30f, 10f, out _));
        Assert.True(VineLogic.TryPhotosynthesis(true, 0, 2, 30f, 10f, out var t1)); Assert.Equal(40f, t1);
        Assert.True(VineLogic.TryPhotosynthesis(true, 1, 2, 12f, 10f, out var t2)); Assert.Equal(22f, t2);
        Assert.False(VineLogic.TryPhotosynthesis(true, 2, 2, 12f, 10f, out var t3)); Assert.Equal(12f, t3);
    }
}
