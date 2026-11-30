using System;
using System.IO;
using System.Text.RegularExpressions;
using BepInEx;
using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>
/// Liga/desliga o carregador de mods (BepInEx/Doorstop) editando doorstop_config.ini e fecha o jogo.
/// Desativado: na próxima abertura o Among Us roda 100% original (entra em salas públicas).
/// Reativar: widget "Turma do BLOX" (atalho na Área de Trabalho, pasta widget/) fora do jogo.
/// </summary>
public static class ModSwitch
{
    public static string ConfigPath => Path.Combine(Paths.GameRootPath, "doorstop_config.ini");

    public static void DisableAndQuit()
    {
        if (OperatingSystem.IsAndroid()) return; // no celular não existe doorstop: o Starlight decide
        try
        {
            var text = File.ReadAllText(ConfigPath);
            File.WriteAllText(ConfigPath, SetEnabled(text, false));
            TurmaDoBloxPlugin.Logger.LogInfo("Carregador de mods desativado. Fechando o jogo.");
            Application.Quit();
        }
        catch (Exception e)
        {
            TurmaDoBloxPlugin.Logger.LogError($"Não foi possível desativar o mod: {e}");
        }
    }

    /// <summary>Troca "enabled = ..." da seção [General]. Puro, para teste.</summary>
    public static string SetEnabled(string ini, bool enabled) =>
        new Regex(@"(?m)^(\s*enabled\s*=\s*)(true|false)\s*$").Replace(ini, "${1}" + (enabled ? "true" : "false"), 1);
}
