using TurmaDoBlox.Core;
using TurmaDoBlox.Roles;
using Xunit;

// O idioma é global: testes rodam um de cada vez para não se atrapalharem.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace TurmaDoBlox.Tests;

[Collection("Lang")] // mexe no idioma global: não roda em paralelo com outros testes de idioma
public class LangTests
{
    [Fact]
    public void SemProvedor_Portugues()
    {
        Lang.Provider = null;
        Assert.Equal("oi", Lang.T("oi", "hi"));
        Assert.Equal("PIROMANÍACO", RoleRegistry.Get(RoleId.Piromaniaco).Nome);
    }

    [Fact]
    public void Ingles_TraduzFuncoesModelosECores()
    {
        Lang.Provider = () => true;
        try
        {
            Assert.Equal("PYROMANIAC", RoleRegistry.Get(RoleId.Piromaniaco).Nome);
            Assert.Equal("SHOKE", RoleRegistry.Get(RoleId.Shoke).Nome);
            foreach (var r in RoleRegistry.All) Assert.NotEqual(r.DescricaoCurtaPtBr, r.Descricao);
            Assert.Equal("[COR] killed [COR]", GraffitiLogic.Localize("[COR] matou [COR]"));
            Assert.Equal("Sapo", GraffitiLogic.Localize("Sapo")); // modelo personalizado fica igual
            Assert.Equal("Moss green", BloodPalette.Name(0));
            Assert.Equal("[COLOR]", GraffitiLogic.SlotName(GraffitiSlot.Cor));
        }
        finally { Lang.Provider = null; }
    }

    [Fact]
    public void ModelosEmIngles_TemAsMesmasLacunas()
    {
        var pt = GraffitiLogic.DefaultTemplates.Split('|');
        var en = GraffitiLogic.DefaultTemplatesEn.Split('|');
        Assert.Equal(pt.Length, en.Length);
        for (var i = 0; i < pt.Length; i++) Assert.Equal(GraffitiLogic.Slots(pt[i]), GraffitiLogic.Slots(en[i]));
    }
}
