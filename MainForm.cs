namespace MonitorAudioSwitcher;

public class MainForm : Form
{
    private readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false, Font = new Font("Segoe UI", 11f) };
    private readonly Label _details = new() { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(4), ForeColor = SystemColors.GrayText };
    private readonly Button _btnLoad = new() { Text = "Profil laden", Width = 130, Height = 32 };
    private readonly Button _btnSave = new() { Text = "Aktuelles Setup speichern…", Width = 200, Height = 32 };
    private readonly Button _btnDelete = new() { Text = "Löschen", Width = 90, Height = 32 };
    private readonly Button _btnCancel = new() { Text = "Abbrechen", Width = 100, Height = 32 };

    private List<Profile> _profiles = new();

    public MainForm()
    {
        Text = "Monitor/Audio Switcher – Profil wählen";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 380);
        MinimumSize = new Size(500, 300);
        KeyPreview = true;
        AcceptButton = _btnLoad;
        CancelButton = _btnCancel;

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Padding = new Padding(6),
            FlowDirection = FlowDirection.LeftToRight,
        };
        buttons.Controls.AddRange([_btnLoad, _btnSave, _btnDelete, _btnCancel]);

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        content.Controls.Add(_list);
        content.Controls.Add(_details);

        Controls.Add(content);
        Controls.Add(buttons);

        _list.SelectedIndexChanged += (_, _) => UpdateDetails();
        _list.DoubleClick += (_, _) => LoadSelected();
        _btnLoad.Click += (_, _) => LoadSelected();
        _btnSave.Click += (_, _) => SaveCurrent();
        _btnDelete.Click += (_, _) => DeleteSelected();
        _btnCancel.Click += (_, _) => Close();
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete && _list.Focused) DeleteSelected(); };

        RefreshList();
    }

    private void RefreshList(string? select = null)
    {
        try { _profiles = ProfileStore.Load(); }
        catch (Exception ex)
        {
            MessageBox.Show($"Profile konnten nicht gelesen werden:\n{ex.Message}\n\n{ProfileStore.FilePath}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            _profiles = new();
        }

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var p in _profiles) _list.Items.Add(p);
        _list.EndUpdate();

        if (_list.Items.Count > 0)
        {
            int idx = select == null ? 0 : Math.Max(0, _profiles.FindIndex(p => p.Name == select));
            _list.SelectedIndex = idx;
        }
        UpdateDetails();
    }

    private void UpdateDetails()
    {
        var p = _list.SelectedItem as Profile;
        _btnLoad.Enabled = _btnDelete.Enabled = p != null;
        _details.Text = p?.Summary ?? (_profiles.Count == 0
            ? "Noch keine Profile vorhanden. Richte Monitore und Audio wie gewünscht ein und klicke auf \"Aktuelles Setup speichern…\"."
            : "");
    }

    private void LoadSelected()
    {
        if (_list.SelectedItem is not Profile p) return;

        UseWaitCursor = true;
        Enabled = false;
        try
        {
            var warnings = p.Apply();
            if (warnings.Count > 0)
                MessageBox.Show(string.Join("\n", warnings), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close(); // Nach dem Wechsel beenden
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Profil \"{p.Name}\" konnte nicht geladen werden:\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Enabled = true;
            UseWaitCursor = false;
        }
    }

    private void SaveCurrent()
    {
        var name = Prompt("Name für das neue Profil:", (_list.SelectedItem as Profile)?.Name ?? "");
        if (string.IsNullOrWhiteSpace(name)) return;
        name = name.Trim();

        int existing = _profiles.FindIndex(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing >= 0 &&
            MessageBox.Show($"Profil \"{name}\" existiert bereits. Überschreiben?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            var profile = Profile.CaptureCurrent(name);
            if (existing >= 0) _profiles[existing] = profile;
            else _profiles.Add(profile);
            ProfileStore.Save(_profiles);
            RefreshList(name);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Setup konnte nicht gespeichert werden:\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteSelected()
    {
        if (_list.SelectedItem is not Profile p) return;
        if (MessageBox.Show($"Profil \"{p.Name}\" löschen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        _profiles.Remove(p);
        ProfileStore.Save(_profiles);
        RefreshList();
    }

    private string? Prompt(string message, string defaultValue)
    {
        using var dlg = new Form
        {
            Text = "Profil speichern",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(380, 120),
        };
        var lbl = new Label { Text = message, Left = 12, Top = 12, AutoSize = true };
        var txt = new TextBox { Text = defaultValue, Left = 12, Top = 36, Width = 356 };
        var ok = new Button { Text = "Speichern", DialogResult = DialogResult.OK, Left = 186, Top = 76, Width = 90, Height = 30 };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, Left = 280, Top = 76, Width = 90, Height = 30 };
        dlg.Controls.AddRange([lbl, txt, ok, cancel]);
        dlg.AcceptButton = ok;
        dlg.CancelButton = cancel;
        return dlg.ShowDialog(this) == DialogResult.OK ? txt.Text : null;
    }
}
