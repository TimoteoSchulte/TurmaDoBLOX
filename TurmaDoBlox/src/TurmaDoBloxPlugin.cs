using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Reactor;
using TurmaDoBlox.Abilities;
using TurmaDoBlox.Abilities.Roles;
using TurmaDoBlox.Config;
using TurmaDoBlox.Core;

namespace TurmaDoBlox;

[BepInPlugin(Id, "Turma do BLOX", Version)]
[BepInProcess("Among Us.exe")]
[BepInDependency(ReactorPlugin.Id)]
public class TurmaDoBloxPlugin : BasePlugin
{
    public const string Id = "com.turmadoblox.amongus";
    public const string Version = "0.1.0";

    public static ManualLogSource Logger { get; private set; } = null!;
    public Harmony Harmony { get; } = new(Id);

    public override void Load()
    {
        Logger = Log;
        Loc.Install();
        BloxConfig.Bind(Config);
        RoleChanceSettings.Bind(Config);
        // Se este código está rodando, o carregador está ligado = mod ativado.
        ModState.LocalEnabled = true;
        AbilityRegistry.Register(new ShokeBehaviour());
        AbilityRegistry.Register(new SenseiBehaviour());
        AbilityRegistry.Register(new FlameBehaviour());
        AbilityRegistry.Register(new GreenBehaviour());
        AbilityRegistry.Register(new PaintBehaviour());
        AbilityRegistry.Register(new ParadoxBehaviour());
        AbilityRegistry.Register(new PurpleBehaviour());
        AbilityRegistry.Register(new InjusticeiroBehaviour());
        AbilityRegistry.Register(new TedBehaviour());
        AbilityRegistry.Register(new PiromaniacoBehaviour());
        Harmony.PatchAll();
        Log.LogInfo($"Turma do BLOX {Version} carregado.");
    }
}
