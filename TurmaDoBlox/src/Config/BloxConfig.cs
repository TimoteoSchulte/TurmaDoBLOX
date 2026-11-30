using BepInEx.Configuration;

namespace TurmaDoBlox.Config;

/// <summary>
/// Configurações via BepInEx (arquivo BepInEx/config). TODOS os valores numéricos aqui são PROVISÓRIOS —
/// o documento de design não definiu cooldowns/durações finais. O menu do administrador da sala vem depois.
/// Liga/desliga do mod NÃO fica aqui: é o botão em Configurações (ver Core/ModSwitch).
/// </summary>
public static class BloxConfig
{
    public static ConfigEntry<float> BonusCor = null!;
    public static ConfigEntry<float> ShokeBonusVelocidade = null!;
    public static ConfigEntry<TurmaDoBlox.Roles.RoleId> FuncaoTeste = null!;
    public static ConfigEntry<float> FlameRecarga = null!;
    public static ConfigEntry<float> FlameAlcance = null!;
    public static ConfigEntry<int> FlamePaleta = null!;
    public static ConfigEntry<float> FlameEstacaoX = null!;
    public static ConfigEntry<float> FlameEstacaoY = null!;
    public static ConfigEntry<float> GreenRecargaArmadilha = null!;
    public static ConfigEntry<float> GreenRaio = null!;
    public static ConfigEntry<float> GreenDuracao = null!;
    public static ConfigEntry<int> GreenUsosFotossintese = null!;
    public static ConfigEntry<float> GreenBonusOxigenio = null!;
    public static ConfigEntry<float> PaintRecarga = null!;
    public static ConfigEntry<string> PaintModelos = null!;
    public static ConfigEntry<float> PurpleRecargaMetamorfose = null!;
    public static ConfigEntry<float> PurpleDuracaoMetamorfose = null!;
    public static ConfigEntry<float> PurpleRecargaControle = null!;
    public static ConfigEntry<float> PurpleDuracaoControle = null!;
    public static ConfigEntry<float> InjRecarga = null!;
    public static ConfigEntry<float> InjDistanciaMax = null!;
    public static ConfigEntry<float> TedRecargaZzz = null!;
    public static ConfigEntry<float> PiroRecargaIncendio = null!;
    public static ConfigEntry<float> PiroDuracaoIncendio = null!;

    public static void Bind(ConfigFile cfg)
    {
        BonusCor = cfg.Bind("Sorteio", "BonusCor", 0.20f, "Bônus relativo de chance para a função da sua cor (0.20 = +20%).");
        ShokeBonusVelocidade = cfg.Bind("SHOKE", "BonusVelocidade", 0.5f, "Quanto o SHOKE soma na velocidade da sala durante o apagão (0.5: sala 1,75x vira 2,25x).");
        FuncaoTeste = cfg.Bind("Teste", "FuncaoNoJogarLivre", TurmaDoBlox.Roles.RoleId.Shoke, "Função que você recebe no Jogar Livre, para testar sozinho.");
        FlameRecarga = cfg.Bind("FLAME", "RecargaColeta", 15f, "PROVISÓRIO: segundos entre coletas de amostra.");
        FlameAlcance = cfg.Bind("FLAME", "AlcanceColeta", 1.5f, "PROVISÓRIO: distância máxima para coletar o DNA de um jogador.");
        FlamePaleta = cfg.Bind("FLAME", "CoresDeSangue", 15, "Não usado: cada jogador tem um DNA único (decisão do usuário).");
        FlameEstacaoX = cfg.Bind("FLAME", "EstacaoX", 1.3f, "Posição da estação forense: distância da borda esquerda da MedBay.");
        FlameEstacaoY = cfg.Bind("FLAME", "EstacaoY", 1.2f, "Posição da estação forense: distância da borda de baixo da MedBay.");
        GreenRecargaArmadilha = cfg.Bind("GREEN", "RecargaArmadilha", 25f, "PROVISÓRIO: segundos entre armadilhas.");
        GreenRaio = cfg.Bind("GREEN", "RaioArmadilha", 0.45f, "PROVISÓRIO: tamanho do círculo da armadilha.");
        GreenDuracao = cfg.Bind("GREEN", "DuracaoInterrogatorio", 30f, "PROVISÓRIO: segundos máximos presos nas vinhas.");
        GreenUsosFotossintese = cfg.Bind("GREEN", "UsosFotossintese", 2, "Usos da Fotossíntese por partida (definido no design: 2).");
        GreenBonusOxigenio = cfg.Bind("GREEN", "SegundosOxigenio", 10f, "Segundos somados ao oxigênio (definido no design: 10).");
        PaintRecarga = cfg.Bind("PAINT", "Recarga", 30f, "PROVISÓRIO: segundos entre pichações (o administrador da sala ajusta).");
        PaintModelos = cfg.Bind("PAINT", "Modelos", Core.GraffitiLogic.DefaultTemplates,
            "Modelos separados por |. Lacunas permitidas: [COR] [JOGADOR] [LOCAL] (1 a 3). Sem texto livre; modelos inválidos são descartados.");
        PurpleRecargaMetamorfose = cfg.Bind("PURPLE", "RecargaMetamorfose", 25f, "PROVISÓRIO: segundos entre metamorfoses.");
        PurpleDuracaoMetamorfose = cfg.Bind("PURPLE", "DuracaoMetamorfose", 30f, "PROVISÓRIO: segundos com a aparência copiada.");
        PurpleRecargaControle = cfg.Bind("PURPLE", "RecargaControle", 40f, "PROVISÓRIO: segundos entre controles.");
        PurpleDuracaoControle = cfg.Bind("PURPLE", "DuracaoControle", 10f, "PROVISÓRIO: segundos controlando outro jogador.");
        InjRecarga = cfg.Bind("INJUSTICEIRO", "RecargaRastros", 30f, "PROVISÓRIO: segundos entre rastros falsos.");
        InjDistanciaMax = cfg.Bind("INJUSTICEIRO", "DistanciaMaxima", 25f, "PROVISÓRIO: quanto o rastro falso anda no máximo (unidades do mapa).");
        TedRecargaZzz = cfg.Bind("TED", "RecargaZzz", 30f, "PROVISÓRIO: segundos entre usos do ZZZ (o sono dura sempre 5 s, definido no design).");
        PiroRecargaIncendio = cfg.Bind("PIROMANIACO", "RecargaIncendio", 35f, "PROVISÓRIO: segundos entre incêndios falsos.");
        PiroDuracaoIncendio = cfg.Bind("PIROMANIACO", "DuracaoIncendio", 12f, "PROVISÓRIO: segundos que o incêndio falso dura.");
    }
}
