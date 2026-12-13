namespace MonitorAudioSwitcher;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Optional: Profil direkt per Kommandozeile laden, z.B. MonitorAudioSwitcher.exe "Gaming"
        if (args.Length > 0)
        {
            var name = string.Join(" ", args);
            var profile = ProfileStore.Load().FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (profile == null)
            {
                MessageBox.Show($"Profil \"{name}\" nicht gefunden.", "Monitor/Audio Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
