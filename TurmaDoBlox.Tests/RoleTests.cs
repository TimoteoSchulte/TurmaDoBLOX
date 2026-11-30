using System;
using System.Linq;
using TurmaDoBlox.Roles;
using Xunit;

namespace TurmaDoBlox.Tests;

public class RoleRegistryTests
{
    [Fact]
    public void TemDezFuncoes_SeisTripulantes_QuatroImpostores()
    {
        Assert.Equal(10, RoleRegistry.All.Count);
        Assert.Equal(6, RoleRegistry.ByTeam(RoleTeam.Crewmate).Count());
        Assert.Equal(4, RoleRegistry.ByTeam(RoleTeam.Impostor).Count());
    }

    [Theory]
    [InlineData(RoleId.Shoke, AmongUsColor.Purple)]
    [InlineData(RoleId.Sensei, AmongUsColor.Red)]
    [InlineData(RoleId.Flame, AmongUsColor.Orange)]
    [InlineData(RoleId.Green, AmongUsColor.Green)]
    [InlineData(RoleId.Paint, AmongUsColor.Lime)]
    [InlineData(RoleId.Paradox, AmongUsColor.Yellow)]
    [InlineData(RoleId.Purple, AmongUsColor.Purple)]
    [InlineData(RoleId.Injusticeiro, AmongUsColor.Red)]
    [InlineData(RoleId.Ted, AmongUsColor.Brown)]
    [InlineData(RoleId.Piromaniaco, AmongUsColor.Orange)]
    public void CoresRepresentativas(RoleId id, AmongUsColor cor) => Assert.Equal(cor, RoleRegistry.Get(id).CorRepresentativa);

    [Fact]
    public void PaintTemSoUmaHabilidade_EFundoBranco()
    {
        var paint = RoleRegistry.Get(RoleId.Paint);
        Assert.Single(paint.Habilidades);
        Assert.Equal("#FFFFFF", paint.HexFundoTabela);
    }

    [Fact]
    public void FotossinteseTemDoisUsos() =>
        Assert.Equal(2, RoleRegistry.Get(RoleId.Green).Habilidades.Single(h => h.Key == "green.fotossintese").MaxUsesPerMatch);
}

public class RoleAssignerTests
{
    private static AssignmentInput P(byte id, RoleTeam t, AmongUsColor c = AmongUsColor.Blue) => new(id, t, (byte)c);

    [Fact]
    public void CadaJogadorRecebeFuncaoDoProprioTime()
    {
        var players = Enumerable.Range(0, 15).Select(i => P((byte)i, i < 3 ? RoleTeam.Impostor : RoleTeam.Crewmate)).ToList();
        for (var seed = 0; seed < 200; seed++)
        {
            var r = RoleAssigner.Assign(players, new AssignmentSettings(), new Random(seed));
            Assert.Equal(15, r.Count);
            foreach (var p in players) Assert.Equal(p.Team, RoleRegistry.Get(r[p.PlayerId]).Team);
        }
    }

    [Fact]
    public void SemRepeticaoEnquantoHouverFuncaoLivre()
    {
        var players = Enumerable.Range(0, 10).Select(i => P((byte)i, i < 4 ? RoleTeam.Impostor : RoleTeam.Crewmate)).ToList();
        for (var seed = 0; seed < 200; seed++)
            Assert.Equal(10, RoleAssigner.Assign(players, new AssignmentSettings(), new Random(seed)).Values.Distinct().Count());
    }

    [Fact]
    public void BonusDeCorAumentaChanceEm20PorCento_MasNaoGarante()
    {
        // 1 tripulante vermelho: SENSEI tem peso 1,2 contra 1,0 das outras 5 → 1,2/6,2 ≈ 19,35%.
        const int n = 200_000;
        var rng = new Random(42);
        var hits = 0;
        for (var i = 0; i < n; i++)
            if (RoleAssigner.Assign(new[] { P(0, RoleTeam.Crewmate, AmongUsColor.Red) }, new AssignmentSettings(), rng)[0] == RoleId.Sensei) hits++;

        var rate = hits / (double)n;
        Assert.InRange(rate, 1.2 / 6.2 - 0.005, 1.2 / 6.2 + 0.005);
        Assert.True(rate < 0.5, "a cor não pode garantir a função");
    }

    [Fact]
    public void ChanceZeroNuncaSai_MesmoQuandoSobraSoEla()
    {
        var s = new AssignmentSettings();
        s.BaseWeights[RoleId.Ted] = 0;
        // 4 impostores: com TED desligado, as outras 3 saem e a 4ª repete uma delas (nunca TED).
        var players = Enumerable.Range(0, 4).Select(i => P((byte)i, RoleTeam.Impostor, AmongUsColor.Brown)).ToList();
        for (var seed = 0; seed < 500; seed++)
            Assert.DoesNotContain(RoleId.Ted, RoleAssigner.Assign(players, s, new Random(seed)).Values);
    }

    [Fact]
    public void ExemploDoUsuario_ShokeZero_GreenAteDois()
    {
        // 6 tripulantes. SHOKE 0%. GREEN: limite 2, chance 40%. Demais: limite 1, 100%.
        var s = new AssignmentSettings();
        s.BaseWeights[RoleId.Shoke] = 0;
        s.BaseWeights[RoleId.Green] = 0.4;
        s.MaxCounts[RoleId.Green] = 2;
        var players = Enumerable.Range(0, 6).Select(i => P((byte)i, RoleTeam.Crewmate)).ToList();
        var sawTwoGreens = false;
        for (var seed = 0; seed < 2000; seed++)
        {
            var roles = RoleAssigner.Assign(players, s, new Random(seed)).Values.ToList();
            Assert.DoesNotContain(RoleId.Shoke, roles);
            var greens = roles.Count(r => r == RoleId.Green);
            Assert.InRange(greens, 0, 2);
            foreach (var other in new[] { RoleId.Sensei, RoleId.Flame, RoleId.Paint, RoleId.Paradox })
                Assert.True(roles.Count(r => r == other) <= 1);
            if (greens == 2) sawTwoGreens = true;
        }
        Assert.True(sawTwoGreens, "com limite 2, às vezes saem dois GREEN");
    }

    [Fact]
    public void Video_14ShokesContra1Purple()
    {
        var s = new AssignmentSettings();
        foreach (var r in RoleRegistry.All) s.BaseWeights[r.Id] = 0;
        s.BaseWeights[RoleId.Shoke] = 1; s.MaxCounts[RoleId.Shoke] = 14;
        s.BaseWeights[RoleId.Purple] = 1;
        var players = Enumerable.Range(0, 15).Select(i => P((byte)i, i == 0 ? RoleTeam.Impostor : RoleTeam.Crewmate)).ToList();
        var r1 = RoleAssigner.Assign(players, s, new Random(9));
        Assert.Equal(14, r1.Values.Count(v => v == RoleId.Shoke));
        Assert.Equal(RoleId.Purple, r1[0]);
    }

    [Fact]
    public void QuantidadeZeroDesliga()
    {
        var s = new AssignmentSettings();
        s.MaxCounts[RoleId.Purple] = 0;
        var players = Enumerable.Range(0, 4).Select(i => P((byte)i, RoleTeam.Impostor)).ToList();
        for (var seed = 0; seed < 300; seed++)
            Assert.DoesNotContain(RoleId.Purple, RoleAssigner.Assign(players, s, new Random(seed)).Values);
    }

    [Fact]
    public void VagasEsgotadas_TodoMundoAindaRecebeFuncao()
    {
        // 3 impostores, só TED ligado com limite 1: os outros também viram TED (ninguém fica sem função).
        var s = new AssignmentSettings();
        foreach (var r in new[] { RoleId.Purple, RoleId.Injusticeiro, RoleId.Piromaniaco }) s.BaseWeights[r] = 0;
        var players = Enumerable.Range(0, 3).Select(i => P((byte)i, RoleTeam.Impostor)).ToList();
        var result = RoleAssigner.Assign(players, s, new Random(5));
        Assert.Equal(3, result.Count);
        Assert.All(result.Values, r => Assert.Equal(RoleId.Ted, r));
    }

    [Fact]
    public void TodasZeradas_VoltaATodas()
    {
        var s = new AssignmentSettings();
        foreach (var r in RoleRegistry.ByTeam(RoleTeam.Impostor)) s.BaseWeights[r.Id] = 0;
        var r1 = RoleAssigner.Assign(new[] { P(0, RoleTeam.Impostor) }, s, new Random(1));
        Assert.Equal(RoleTeam.Impostor, RoleRegistry.Get(r1[0]).Team);
    }

    [Fact]
    public void ChanceMaiorSaiMais()
    {
        var s = new AssignmentSettings { ColorBonus = 0 };
        s.BaseWeights[RoleId.Purple] = 1.0;
        s.BaseWeights[RoleId.Injusticeiro] = 0.5;
        s.BaseWeights[RoleId.Ted] = 0.5;
        s.BaseWeights[RoleId.Piromaniaco] = 0.5;
        var rng = new Random(3);
        var hits = 0;
        const int n = 100_000;
        for (var i = 0; i < n; i++)
            if (RoleAssigner.Assign(new[] { P(0, RoleTeam.Impostor) }, s, rng)[0] == RoleId.Purple) hits++;
        Assert.InRange(hits / (double)n, 0.39, 0.41); // 1,0 / 2,5 = 40%
    }

    [Fact]
    public void SemBonus_DistribuicaoUniforme()
    {
        const int n = 120_000;
        var rng = new Random(7);
        var settings = new AssignmentSettings { ColorBonus = 0 };
        var counts = RoleRegistry.ByTeam(RoleTeam.Impostor).ToDictionary(r => r.Id, _ => 0);
        for (var i = 0; i < n; i++)
            counts[RoleAssigner.Assign(new[] { P(0, RoleTeam.Impostor, AmongUsColor.Red) }, settings, rng)[0]]++;
        foreach (var c in counts.Values) Assert.InRange(c / (double)n, 0.24, 0.26);
    }
}
