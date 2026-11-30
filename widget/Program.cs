using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TurmaDoBloxWidget;

/// <summary>
/// Widget do mod: mostra se o Turma do BLOX está ativado e tem os botões Ativar / Desativar.
/// Liga/desliga o carregador de mods (doorstop_config.ini → enabled = true/false), igual ao botão dentro do jogo.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // Teste: "Turma do BLOX.exe" --captura <pasta-do-jogo> <arquivo.png>  → salva a imagem da janela e fecha.
        if (args.Length == 3 && args[0] == "--captura")
        {
            using var f = new WidgetForm(args[1]) { StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000), ShowInTaskbar = false };
            f.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
            bmp.Save(args[2]);
            return;
        }
        Application.Run(new WidgetForm(args.FirstOrDefault()));
    }
}

/// <summary>Lógica pura de achar o jogo e trocar o liga/desliga.</summary>
internal static class ModToggle
{
    private static readonly Regex Enabled = new(@"(?m)^(\s*enabled\s*=\s*)(true|false)\s*$");

    public static bool IsGameFolder(string dir) =>
        !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "Among Us.exe")) && File.Exists(Path.Combine(dir, "GameAssembly.dll"));

    public static string IniPath(string game) => Path.Combine(game, "doorstop_config.ini");

    /// <summary>null = mod não instalado nessa pasta.</summary>
    public static bool? IsEnabled(string game)
    {
        var ini = IniPath(game);
        if (!File.Exists(ini)) return null;
        var m = Enabled.Match(File.ReadAllText(ini));
        return m.Success ? m.Groups[2].Value == "true" : (bool?)null;
    }

    public static void SetEnabled(string game, bool on)
    {
        var ini = IniPath(game);
        var text = File.ReadAllText(ini);
        text = Enabled.Replace(text, "${1}" + (on ? "true" : "false"), 1);
        File.WriteAllText(ini, text, new UTF8Encoding(false));
    }

    public static bool GameRunning() => Process.GetProcessesByName("Among Us").Length > 0;

    /// <summary>Procura o Among Us: pasta do próprio widget, arquivo de configuração, Game Pass, Steam e Epic.</summary>
    public static string Find(string hint)
    {
        var candidates = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrEmpty(hint)) candidates.Add(hint);
        var here = AppDomain.CurrentDomain.BaseDirectory;
        candidates.Add(here);
        var saved = Path.Combine(here, "pasta-do-jogo.txt");
        if (File.Exists(saved)) candidates.Add(File.ReadAllText(saved).Trim());
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            candidates.Add(Path.Combine(d.RootDirectory.FullName, @"XboxGames\Among Us\Content"));
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steam = key?.GetValue("SteamPath") as string;
            if (!string.IsNullOrEmpty(steam))
            {
                candidates.Add(Path.Combine(steam, @"steamapps\common\Among Us"));
                var vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                        candidates.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common\Among Us"));
            }
        }
        catch { /* sem Steam */ }
        candidates.Add(@"C:\Program Files\Epic Games\AmongUs");
        candidates.Add(@"C:\Program Files (x86)\Epic Games\AmongUs");
        return candidates.FirstOrDefault(c => IsGameFolder(c) && IsEnabled(c) != null);
    }
}

internal sealed class WidgetForm : Form
{
    private static readonly Color Bg = Color.FromArgb(38, 4, 64);
    private static readonly Color Purple = Color.FromArgb(150, 70, 230);
    private static readonly Color Green = Color.FromArgb(60, 190, 90);
    private static readonly Color Red = Color.FromArgb(200, 50, 60);

    private readonly string _game;
    private readonly Label _status = new();
    private readonly Label _hint = new();
    private readonly Button _on;
    private readonly Button _off;

    public WidgetForm(string hint)
    {
        Text = "Turma do BLOX";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 350);
        BackColor = Bg;
        Font = new Font("Segoe UI", 10f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var logo = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(110, 14, 120, 130) };
        using (var s = typeof(WidgetForm).Assembly.GetManifestResourceStream("logo.png"))
            if (s != null) logo.Image = Image.FromStream(s);
        Controls.Add(logo);

        Controls.Add(new Label
        {
            Text = "Turma do BLOX", ForeColor = Color.White, Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(0, 148, 340, 38),
        });
        _status.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _status.TextAlign = ContentAlignment.MiddleCenter;
        _status.Bounds = new Rectangle(0, 190, 340, 30);
        Controls.Add(_status);

        _on = MakeButton("Ativar", Green, new Rectangle(30, 232, 130, 48), () => Toggle(true));
        _off = MakeButton("Desativar", Red, new Rectangle(180, 232, 130, 48), () => Toggle(false));

        _hint.ForeColor = Color.FromArgb(215, 200, 235);
        _hint.Font = new Font("Segoe UI", 9f);
        _hint.TextAlign = ContentAlignment.TopCenter;
        _hint.Bounds = new Rectangle(16, 292, 308, 54);
        Controls.Add(_hint);

        _game = ModToggle.Find(hint);
        Refresh2();
    }

    private Button MakeButton(string text, Color color, Rectangle bounds, Action click)
    {
        var b = new Button
        {
            Text = text, Bounds = bounds, BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold), Cursor = Cursors.Hand,
        };
        b.FlatAppearance.BorderColor = Color.White;
        b.FlatAppearance.BorderSize = 2;
        b.Click += (_, _) => click();
        Controls.Add(b);
        return b;
    }

    private void Toggle(bool on)
    {
        if (_game == null) return;
        if (ModToggle.GameRunning())
        {
            MessageBox.Show(this, "Feche o Among Us antes de " + (on ? "ativar" : "desativar") + " o mod.", "Turma do BLOX",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try { ModToggle.SetEnabled(_game, on); }
        catch (Exception e)
        {
            MessageBox.Show(this, "Não consegui mudar: " + e.Message, "Turma do BLOX", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        Refresh2();
    }

    private void Refresh2()
    {
        var state = _game == null ? null : ModToggle.IsEnabled(_game);
        if (state == null)
        {
            _status.Text = "Mod não encontrado";
            _status.ForeColor = Color.Orange;
            _hint.Text = "Não achei o Among Us com o Turma do BLOX instalado.\nRode o \"Instalar Turma do BLOX\" primeiro.";
            _on.Enabled = _off.Enabled = false;
            return;
        }
        var on = state.Value;
        _status.Text = on ? "ATIVADO ✓" : "DESATIVADO";
        _status.ForeColor = on ? Green : Color.FromArgb(255, 120, 120);
        _on.Enabled = !on;
        _off.Enabled = on;
        _on.BackColor = on ? Color.FromArgb(70, 60, 90) : Green;
        _off.BackColor = on ? Red : Color.FromArgb(70, 60, 90);
        _hint.Text = on
            ? "Abra o Among Us: funções da Turma do BLOX, só partidas privadas por código."
            : "Abra o Among Us: jogo normal, com partidas públicas.";
    }
}
