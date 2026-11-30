using TurmaDoBlox.Roles;
using UnityEngine;

namespace TurmaDoBlox.Core;

/// <summary>Liga o idioma do Among Us (Configurações → Idioma) aos textos do mod.</summary>
public static class Loc
{
    private static int _frame = -1;
    private static bool _english;

    public static void Install() => Lang.Provider = IsEnglish;

    private static bool IsEnglish()
    {
        if (Time.frameCount == _frame) return _english;
        _frame = Time.frameCount;
        try
        {
            var l = AmongUs.Data.DataManager.Settings.Language.CurrentLanguage;
            _english = l != SupportedLangs.Brazilian && l != SupportedLangs.Portuguese;
        }
        catch { _english = false; }
        return _english;
    }

    /// <summary>Atalho: texto em português ou inglês conforme o idioma do jogo.</summary>
    public static string T(string pt, string en) => Lang.T(pt, en);
}
