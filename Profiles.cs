using System.Text.Json;

namespace MonitorAudioSwitcher;

public class Profile
{
    public string Name { get; set; } = "";
    public DisplaySetup Display { get; set; } = new();
    public string? AudioDeviceId { get; set; }
    public string? AudioDeviceName { get; set; }

    public override string ToString() => Name;

    public string Summary =>
        $"Monitore: {(Display.MonitorNames.Count > 0 ? string.Join(", ", Display.MonitorNames) : "–")}\r\n" +
        $"Audio: {AudioDeviceName ?? "–"}";

    /// <summary>Erstellt ein Profil aus dem aktuellen Monitor- und Audio-Setup.</summary>
    public static Profile CaptureCurrent(string name)
    {
        var audio = Audio.GetDefault();
        return new Profile
        {
            Name = name,
            Display = DisplayConfig.Capture(),
            AudioDeviceId = audio?.Id,
            AudioDeviceName = audio?.Name,
        };
    }

    /// <summary>Wendet das Profil an. Gibt ggf. Warnungen zurück (z.B. Audiogerät nicht gefunden).</summary>
    public List<string> Apply()
    {
        var warnings = new List<string>();

        DisplayConfig.Apply(Display);

        if (AudioDeviceId != null)
        {
            var devices = Audio.GetActiveDevices();
            var target = devices.FirstOrDefault(d => d.Id == AudioDeviceId)
                         ?? devices.FirstOrDefault(d => d.Name == AudioDeviceName);
            if (target == null)
                warnings.Add($"Audiogerät \"{AudioDeviceName}\" ist nicht verfügbar.");
            else
            {
                try { Audio.SetDefault(target.Id); }
                catch (Exception ex) { warnings.Add($"Audiogerät konnte nicht gesetzt werden: {ex.Message}"); }
            }
        }
        return warnings;
    }
}

public static class ProfileStore
{
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorAudioSwitcher");

    public static string FilePath => Path.Combine(Folder, "profiles.json");

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, IncludeFields = true };

    public static List<Profile> Load()
    {
        if (!File.Exists(FilePath)) return new List<Profile>();
        var json = File.ReadAllText(FilePath);
        return JsonSerializer.Deserialize<List<Profile>>(json, Options) ?? new List<Profile>();
    }

    public static void Save(List<Profile> profiles)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(profiles, Options));
    }
}
