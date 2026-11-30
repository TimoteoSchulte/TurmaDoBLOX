using System.Linq;
using TurmaDoBlox.Core;
using Xunit;

namespace TurmaDoBlox.Tests;

public class PaintTests
{
    [Fact]
    public void ModelosPadraoDoDesign()
    {
        var t = GraffitiLogic.ParseTemplates(GraffitiLogic.DefaultTemplates);
        Assert.Equal(5, t.Count);
        Assert.Contains("[JOGADOR] estava em [LOCAL]", t);
    }

    [Fact]
    public void LacunasNaOrdem()
    {
        Assert.Equal(new[] { GraffitiSlot.Cor, GraffitiSlot.Cor }, GraffitiLogic.Slots("[COR] matou [COR]"));
        Assert.Equal(new[] { GraffitiSlot.Jogador, GraffitiSlot.Local }, GraffitiLogic.Slots("[JOGADOR] estava em [LOCAL]"));
    }

    [Fact]
    public void MontaAFrase()
    {
        Assert.Equal("Vermelho matou Azul", GraffitiLogic.Render("[COR] matou [COR]", new[] { "Vermelho", "Azul" }));
        Assert.Equal("Ana estava em Elétrica", GraffitiLogic.Render("[JOGADOR] estava em [LOCAL]", new[] { "Ana", "Elétrica" }));
    }

    [Theory]
    [InlineData("texto livre sem lacuna")]
    [InlineData("[NOME] é legal")]
    [InlineData("[COR] [COR] [COR] [COR] demais")]
    [InlineData("")]
    public void FiltroRecusaModelosInvalidos(string bad) => Assert.False(GraffitiLogic.IsValid(GraffitiLogic.Sanitize(bad)));

    [Fact]
    public void FiltroTiraTagsEQuebras()
    {
        var t = GraffitiLogic.ParseTemplates("<color=red>[JOGADOR]</color> é\nsuspeito|[COR] matou [COR]");
        Assert.Contains("color=red[JOGADOR]/color é suspeito", t);
        Assert.All(t, x => Assert.DoesNotContain("<", x));
    }

    [Fact]
    public void ConfiguracaoVaziaOuRuimVoltaAoPadrao()
    {
        Assert.Equal(5, GraffitiLogic.ParseTemplates("lixo|sem lacuna").Count);
        Assert.Equal(5, GraffitiLogic.ParseTemplates(null).Count);
    }

    [Fact]
    public void ValoresTambemSaoFiltrados()
    {
        var r = GraffitiLogic.Render("[JOGADOR] é suspeito", new[] { "<b>Ana</b>" });
        Assert.DoesNotContain("<", r);
        Assert.DoesNotContain(">", r);
    }
}
