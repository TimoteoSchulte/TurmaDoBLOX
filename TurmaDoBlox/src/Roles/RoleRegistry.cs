using System;
using System.Collections.Generic;
using System.Linq;

namespace TurmaDoBlox.Roles;

/// <summary>Registro central e imutável das 10 funções do Turma do BLOX.</summary>
public static class RoleRegistry
{
    private static readonly Dictionary<RoleId, RoleDefinition> _roles = Build().ToDictionary(r => r.Id);

    public static IReadOnlyCollection<RoleDefinition> All => _roles.Values;
    public static IEnumerable<RoleDefinition> ByTeam(RoleTeam team) => _roles.Values.Where(r => r.Team == team);
    public static RoleDefinition Get(RoleId id) =>
        _roles.TryGetValue(id, out var r) ? r : throw new ArgumentOutOfRangeException(nameof(id), id, "Função desconhecida");
    public static bool TryGet(RoleId id, out RoleDefinition role) => _roles.TryGetValue(id, out role!);

    private static AbilityDefinition A(string key, string nome, string desc, bool passiva = false, int? usos = null)
        => new(key, nome, desc, passiva, usos);

    private static IEnumerable<RoleDefinition> Build()
    {
        // ---------- TRIPULANTES (6) ----------
        yield return new(RoleId.Shoke, "SHOKE", RoleTeam.Crewmate, AmongUsColor.Purple, "#7B2FBE",
            "Fica mais rápido no apagão e tem uma tarefa a menos.",
            new[]
            {
                A("shoke.velocidade_eletrica", "Velocidade elétrica", "Você fica mais rápido enquanto as luzes estiverem sabotadas.", passiva: true),
                A("shoke.facilidade_tarefas", "Facilidade nas tarefas", "Você começa com uma tarefa a menos.", passiva: true),
            }, DescricaoCurtaEn: "Faster during blackouts and has one less task.");

        yield return new(RoleId.Sensei, "SENSEI", RoleTeam.Crewmate, AmongUsColor.Red, "#C51111",
            "Enxerga no escuro e vê os rastros vermelhos dos impostores.",
            new[]
            {
                A("sensei.visao_noturna", "Visão noturna", "Você enxerga normalmente durante a sabotagem das luzes.", passiva: true),
                A("sensei.rastros", "Rastros dos impostores", "Você vê pegadas vermelhas deixadas pelos impostores.", passiva: true),
            }, DescricaoCurtaEn: "Sees in the dark and sees the impostors' red footprints.");

        yield return new(RoleId.Flame, "FLAME", RoleTeam.Crewmate, AmongUsColor.Orange, "#F07D0D",
            "Cientista forense: arquivo de corpos e amostras de sangue.",
            new[]
            {
                A("flame.arquivo_corpos", "Arquivo de corpos", "Na votação, abra a prancheta para ver os corpos registrados e onde foram encontrados.", passiva: true),
                A("flame.coletar_amostra", "Coletar amostra", "Na MedBay, colete amostras de sangue e compare com uma amostra suspeita."),
            }, DescricaoCurtaEn: "Forensic scientist: body archive and blood samples.");

        yield return new(RoleId.Green, "GREEN", RoleTeam.Crewmate, AmongUsColor.Green, "#117F2D",
            "Prende jogadores em vinhas e ganha tempo no oxigênio.",
            new[]
            {
                A("green.armadilha_vinhas", "Armadilha de vinhas", "Coloque uma armadilha invisível. Quem pisar fica preso e pode ser interrogado em um chat privado."),
                A("green.fotossintese", "Fotossíntese", "Durante a sabotagem de oxigênio, adicione 10 segundos ao cronômetro.", usos: 2),
            }, DescricaoCurtaEn: "Traps players in vines and buys time on oxygen.");

        yield return new(RoleId.Paint, "PAINT", RoleTeam.Crewmate, AmongUsColor.Lime, "#50EF39",
            "Faz pichações nas paredes com mensagens pré-definidas.",
            new[]
            {
                A("paint.pichacao", "Pichação", "Escolha uma parede e um modelo de mensagem para pichar."),
            },
            HexFundoTabela: "#FFFFFF", DescricaoCurtaEn: "Sprays graffiti on walls with preset messages.");

        yield return new(RoleId.Paradox, "PARADOX", RoleTeam.Crewmate, AmongUsColor.Yellow, "#F6F657",
            "Pode viajar pelos portais roxos, assim como os impostores.",
            new[]
            {
                A("paradox.portais", "Portais", "Você pode usar os portais roxos que substituem as ventilações.", passiva: true),
            }, DescricaoCurtaEn: "Can travel through the purple portals, just like impostors.");

        // ---------- IMPOSTORES (4) ----------
        yield return new(RoleId.Purple, "PURPLE", RoleTeam.Impostor, AmongUsColor.Purple, "#7B2FBE",
            "Copia aparências e controla outros jogadores pelos portais.",
            new[]
            {
                A("purple.metamorfose", "Metamorfose", "Entre em um portal e saia com a aparência de outro jogador."),
                A("purple.controle", "Controle", "Entre em um portal e assuma temporariamente o controle de outro jogador."),
            }, DescricaoCurtaEn: "Copies looks and controls other players through portals.");

        yield return new(RoleId.Injusticeiro, "INJUSTICEIRO", RoleTeam.Impostor, AmongUsColor.Red, "#C51111",
            "Rival do SENSEI: não deixa rastros e cria pegadas falsas.",
            new[]
            {
                A("injusticeiro.passos_silenciosos", "Passos silenciosos", "Você não deixa pegadas.", passiva: true),
                A("injusticeiro.rastros_falsos", "Rastros falsos", "Escolha no mapa para onde pegadas falsas devem levar."),
            }, DescricaoCurtaEn: "SENSEI's rival: leaves no footprints and makes fake ones.");

        yield return new(RoleId.Ted, "TED", RoleTeam.Impostor, AmongUsColor.Brown, "#71491E",
            "O ursinho: tarefas falsas e sono profundo.",
            new[]
            {
                A("ted.tarefas_falsas", "Tarefas falsas", "Você recebe tarefas falsas. Uma delas, em vermelho, serve como prova de inocência.", passiva: true),
                A("ted.sono_profundo", "Sono profundo (ZZZ)", "Escolha um jogador para ficar com a visão prejudicada por 5 segundos."),
            }, DescricaoCurtaEn: "The teddy bear: fake tasks and deep sleep.");

        yield return new(RoleId.Piromaniaco, "PIROMANÍACO", RoleTeam.Impostor, AmongUsColor.Orange, "#F07D0D",
            "Elimina com lança-chamas e cria incêndios falsos.",
            new[]
            {
                A("piromaniaco.eliminacao_incendiaria", "Eliminação incendiária", "Sua eliminação tem uma animação de lança-chamas.", passiva: true),
                A("piromaniaco.incendio_falso", "Incêndio falso", "Escolha uma sala para cobrir de chamas falsas e atrapalhar a visão de quem estiver perto."),
            }, DescricaoCurtaEn: "Kills with a flamethrower and starts fake fires.", NomeEn: "PYROMANIAC");
    }
}
