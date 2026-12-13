namespace MonitorAudioSwitcher;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Profil direkt per Kommandozeile laden, ohne Auswahlfenster:
        //   MonitorAudioSwitcher.exe "Gaming"
        //   MonitorAudioSwitcher.exe --profile "Gaming"   (auch -p oder /p)
        var argList = args.ToList();
        if (argList.Count > 0 && argList[0] is "--profile" or "-p" or "/p")
            argList.RemoveAt(0);

        if (argList.Count > 0)
        {
            var name = string.Join(" ", argList).Trim();
            var profiles = ProfileStore.Load();
            var profile = profiles.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (profile == null)
            {
                var available = profiles.Count > 0 ? string.Join("\n", profiles.Select(p => "  • " + p.Name)) : "  (keine)";
                MessageBox.Show($"Profil \"{name}\" nicht gefunden.\n\nVorhandene Profile:\n{available}",
                    "Monitor/Audio Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                var warnings = profile.Apply();
                if (warnings.Count > 0)
                    MessageBox.Show(string.Join("\n", warnings), "Monitor/Audio Switcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Monitor/Audio Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }

        Application.Run(new MainForm());
    }
}
