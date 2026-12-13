namespace MonitorAudioSwitcher;

public class MainForm : Form
{
    private readonly FlowLayoutPanel _tiles = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        Padding = new Padding(10),
    };
    private readonly Label _empty = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        ForeColor = SystemColors.GrayText,
        Font = new Font("Segoe UI", 11f),
        Text = "Noch keine Profile vorhanden.\r\nRichte Monitore und Audio wie gewünscht ein und klicke auf \"Aktuelles Setup speichern…\".",
    };
    private readonly Button _btnSave = new() { Text = "Aktuelles Setup speichern…", Width = 220, Height = 36 };
    private readonly Button _btnCancel = new() { Text = "Abbrechen", Width = 110, Height = 36 };

    private static readonly Font TitleFont = new("Segoe UI", 16f, FontStyle.Bold);
    private static readonly Font InfoFont = new("Segoe UI", 9f);

    private List<Profile> _profiles = new();

    public MainForm()
    {
        Text = "Monitor/Audio Switcher – Profil wählen";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 480);
        MinimumSize = new Size(420, 300);
        CancelButton = _btnCancel;

        using (var icon = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
            if (icon != null) Icon = new Icon(icon);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            Padding = new Padding(8),
            FlowDirection = FlowDirection.LeftToRight,
        };
        buttons.Controls.AddRange([_btnSave, _btnCancel]);

        var hint = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(14, 8, 0, 0),
            ForeColor = SystemColors.GrayText,
            Text = "Klick auf ein Profil lädt es sofort. Rechtsklick: Überschreiben / Löschen.",
        };

        Controls.Add(_tiles);
        Controls.Add(_empty);
        Controls.Add(hint);
        Controls.Add(buttons);

        _btnSave.Click += (_, _) => SaveCurrent(null);
        _btnCancel.Click += (_, _) => Close();

        RefreshTiles();
    }

    private void RefreshTiles()
    {
        try { _profiles = ProfileStore.Load(); }
        catch (Exception ex)
        {
            MessageBox.Show($"Profile konnten nicht gelesen werden:\n{ex.Message}\n\n{ProfileStore.FilePath}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            _profiles = new();
        }

        _tiles.SuspendLayout();
        foreach (Control c in _tiles.Controls.Cast<Control>().ToList()) c.Dispose();
        _tiles.Controls.Clear();
        foreach (var p in _profiles) _tiles.Controls.Add(CreateTile(p));
        _tiles.ResumeLayout();

        _tiles.Visible = _profiles.Count > 0;
        _empty.Visible = _profiles.Count == 0;
        if (_tiles.Controls.Count > 0) _tiles.Controls[0].Focus();
    }

    private Button CreateTile(Profile p)
    {
        var tile = new Button
        {
            Width = 340,
            Height = 130,
            Margin = new Padding(8),
            FlatStyle = FlatStyle.Flat,
            BackColor = SystemColors.Window,
            Cursor = Cursors.Hand,
            Tag = p,
        };
        tile.FlatAppearance.BorderColor = SystemColors.ControlDark;
        tile.FlatAppearance.MouseOverBackColor = Color.FromArgb(229, 241, 251);
        tile.FlatAppearance.MouseDownBackColor = Color.FromArgb(204, 228, 247);

        // Name groß, darunter Monitore und Audiogerät klein.
        tile.Paint += (_, e) =>
        {
            var r = tile.ClientRectangle;
            r.Inflate(-14, -12);
            TextRenderer.DrawText(e.Graphics, p.Name, TitleFont, new Rectangle(r.X, r.Y, r.Width, 36),
                SystemColors.ControlText, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, p.Summary, InfoFont, new Rectangle(r.X, r.Y + 42, r.Width, r.Height - 42),
                SystemColors.GrayText, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        };

        tile.Click += (_, _) => LoadProfile(p);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Laden", null, (_, _) => LoadProfile(p));
        menu.Items.Add("Mit aktuellem Setup überschreiben", null, (_, _) => SaveCurrent(p.Name));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Löschen", null, (_, _) => DeleteProfile(p));
        tile.ContextMenuStrip = menu;

        return tile;
    }

    private void LoadProfile(Profile p)
    {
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
            if (!IsDisposed)
            {
                Enabled = true;
                UseWaitCursor = false;
            }
        }
    }

    /// <param name="overwriteName">Name eines bestehenden Profils, das ohne Nachfrage überschrieben wird; null = nach Namen fragen.</param>
    private void SaveCurrent(string? overwriteName)
    {
        string? name = overwriteName;
        if (name == null)
        {
            name = Prompt("Name für das neue Profil:", "");
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
        }

        int existing = _profiles.FindIndex(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        string question = overwriteName != null
            ? $"Profil \"{name}\" mit dem aktuellen Setup überschreiben?"
            : $"Profil \"{name}\" existiert bereits. Überschreiben?";
        if (existing >= 0 &&
            MessageBox.Show(question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            var profile = Profile.CaptureCurrent(name);
            if (existing >= 0) _profiles[existing] = profile;
            else _profiles.Add(profile);
            ProfileStore.Save(_profiles);
            RefreshTiles();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Setup konnte nicht gespeichert werden:\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteProfile(Profile p)
    {
        if (MessageBox.Show($"Profil \"{p.Name}\" löschen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        _profiles.Remove(p);
        ProfileStore.Save(_profiles);
        RefreshTiles();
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
