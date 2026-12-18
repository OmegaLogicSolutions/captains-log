using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using CaptainLog.Chronicle;

namespace CaptainLog.Desktop;

internal sealed class MainForm : Form
{
    private static readonly Color PanelColor = Color.FromArgb(36, 54, 77);
    private static readonly Color Accent = Color.FromArgb(255, 190, 115);
    private static readonly Color Muted = Color.FromArgb(189, 206, 221);
    private readonly string _folder = Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")
        ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CaptainLog");
    private readonly TextBox _source = DirectoryBox("Journal directory");
    private readonly TextBox _output = DirectoryBox("Output directory");
    private readonly ComboBox _careers = new() { Name = "Careers", AccessibleName = "Commander career", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _status = new() { Name = "Status", AutoEllipsis = true, ForeColor = Muted };
    private readonly Label _last = new() { ForeColor = Muted, AutoSize = true };
    private readonly Panel _operations = new();
    private DesktopSettings _saved;
    private bool _busy;
    private string Preferences => Path.Combine(_folder, "settings.json");

    public MainForm(DesktopSettings defaults)
    {
        Text = "Captain's Log";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(17, 27, 41);
        ForeColor = Color.FromArgb(237, 244, 250);
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(710, 560);
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        AutoScroll = true;
        LayoutControls();
        _saved = defaults;
        try
        {
            _saved = DesktopSettings.Load(Preferences, defaults);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            ShowError("Could not load preferences. Verify the selected folders.", error);
        }
        _source.Text = _saved.Journals;
        _output.Text = _saved.Output;
        _output.TextChanged += (_, _) => _careers.Items.Clear();
        _output.Leave += (_, _) => RefreshReports();
        _source.TextChanged += (_, _) => ShowLastUpdate();
        _output.TextChanged += (_, _) => ShowLastUpdate();
        ShowLastUpdate();
        RefreshReports();
        FormClosing += OnClosing;
    }

    private static TextBox DirectoryBox(string label) => new()
    {
        Name = label.Replace(" ", ""),
        AccessibleName = label,
        BackColor = PanelColor,
        ForeColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };

    private static PictureBox Emblem(byte[] bytes)
    {
        using MemoryStream data = new(bytes);
        using Image image = Image.FromStream(data);
        return new PictureBox { Image = new Bitmap(image), SizeMode = PictureBoxSizeMode.Zoom, TabStop = false };
    }

    private static void Place(Control parent, Control control, int x, int y, int width, int height)
    {
        control.SetBounds(x, y, width, height);
        parent.Controls.Add(control);
    }

    private static Button ActionButton(string text, EventHandler action, bool primary = false)
    {
        Button button = new()
        {
            Name = text.Replace(" ", ""),
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : PanelColor,
            ForeColor = primary ? Color.Black : Color.White,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += action;
        return button;
    }

    private void LayoutControls()
    {
        Place(this, Emblem(Branding.Product), 24, 17, 64, 64);
        Place(this, new Label { Text = Text, Font = new Font("Segoe UI", 19, FontStyle.Bold), AutoSize = true }, 104, 18, 300, 34);
        string version = typeof(MainForm).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
        Place(this, new Label { Text = $"Version {version}   ·   Closed alpha", ForeColor = Accent }, 107, 55, 500, 26);

        Place(this, _operations, 24, 98, 662, 284);
        DirectoryRow(_source, 0);
        DirectoryRow(_output, 63);
        Place(_operations, ActionButton("Update Chronicle", async (_, _) => await RunAsync(false), true), 0, 136, 236, 42);
        Place(_operations, ActionButton("Full Rebuild", async (_, _) => await RunAsync(true)), 248, 136, 172, 42);
        Place(_operations, ActionButton("Open Output Folder", (_, _) => Open(false)), 432, 136, 230, 42);
        Place(_operations, new Label { Text = "Commander career" }, 0, 199, 320, 24);
        Place(_operations, _careers, 0, 229, 420, 32);
        Place(_operations, ActionButton("Open Chronicle", (_, _) => Open(true)), 432, 224, 230, 38);

        _status.Text = "Ready. Update to process completed journals.";
        Place(this, _status, 24, 384, 662, 60);
        Place(this, _last, 24, 449, 662, 24);
        Place(this, Emblem(Branding.Developer), 24, 494, 43, 42);
        Place(this, new Label { Text = "Developed by Omega Logic Solutions", ForeColor = Muted }, 80, 493, 590, 24);
        Place(this, new Label { Text = "Unofficial Elite Dangerous companion · Not endorsed by Frontier Developments", ForeColor = Muted, Font = new Font("Segoe UI", 9) }, 80, 518, 607, 26);
    }

    private void DirectoryRow(TextBox box, int y)
    {
        Place(_operations, new Label { Text = box.AccessibleName }, 0, y, 400, 23);
        Place(_operations, box, 0, y + 26, 539, 30);
        Button browse = ActionButton("Browse…", (_, _) =>
        {
            using FolderBrowserDialog dialog = new()
            {
                Description = box.AccessibleName ?? "Choose folder",
                UseDescriptionForTitle = true,
                InitialDirectory = box.Text,
                ShowNewFolderButton = box == _output
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                box.Text = dialog.SelectedPath;
                RefreshReports();
            }
        });
        browse.AccessibleName = "Browse " + box.AccessibleName;
        Place(_operations, browse, 551, y + 20, 111, 35);
    }

    private void RefreshReports()
    {
        try
        {
            string? selected = _careers.SelectedItem?.ToString();
            _careers.Items.Clear();
            _careers.Items.AddRange(ChronicleFile.Discover(_output.Text.Trim()));
            if (_careers.Items.Count > 0)
            {
                _careers.SelectedIndex = Math.Max(0, _careers.FindStringExact(selected ?? ""));
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("Cannot list reports. Check the output directory.", error);
        }
    }

    private DesktopSettings Current() => new(_source.Text.Trim(), _output.Text.Trim());

    private void ShowLastUpdate()
    {
        bool same = Current() == (_saved with { LastUpdate = null });
        _last.Text = same && _saved.LastUpdate is DateTimeOffset time
            ? $"Last successful update   {time.LocalDateTime:yyyy-MM-dd HH:mm:ss} local" : "No successful update recorded for these settings.";
    }

    private async Task RunAsync(bool rebuild)
    {
        if (_busy)
        {
            return;
        }
        DesktopSettings settings = Current();
        bool confirmed = rebuild && MessageBox.Show(this,
            $"Rebuild history in {settings.Output} from the journals currently in {settings.Journals}?\n\n" +
            "History from missing older journals may be lost. Existing state will be backed up under backups before replacement.",
            "Confirm Full Rebuild", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        if (rebuild && !confirmed)
        {
            return;
        }
        _busy = true;
        _operations.Enabled = false;
        UseWaitCursor = true;
        _status.Text = rebuild ? "Rebuilding history…" : "Checking for completed journals…";
        try
        {
            UpdateResult result = await Task.Run(() =>
            {
                Directory.CreateDirectory(_folder);
                using StreamWriter log = new(Path.Combine(_folder, "processing.log"), true) { AutoFlush = true };
                log.WriteLine($"{DateTimeOffset.UtcNow:O} {(rebuild ? "Rebuild" : "Update")}");
                return ChronicleWorkspace.Update(settings, rebuild, confirmed, log);
            });
            _saved = settings with { LastUpdate = DateTimeOffset.Now };
            string outcome = rebuild ? $"Rebuilt from {result.Processed} journals." :
                result.Processed == 0 ? "Up to date. No new completed journals." : $"Updated. New journals processed · {result.Processed}";
            _status.Text = $"{outcome}   Careers available · {result.Careers}" +
                (result.Backup == null ? "" : $"\nBackup · {result.Backup}");
            RefreshReports();
            ShowLastUpdate();
            SavePreferences(_saved);
        }
        catch (Exception error)
        {
            ShowError(error switch
            {
                InvalidDataException => "Cannot update recorded history.",
                IOException or UnauthorizedAccessException => "Processing failed. Check folder access and available disk space.",
                _ => "Processing failed."
            }, error);
        }
        finally
        {
            UseWaitCursor = false;
            _operations.Enabled = true;
            _busy = false;
        }
    }

    private void Open(bool report)
    {
        try
        {
            string path = _output.Text.Trim();
            if (report)
            {
                if (_careers.SelectedItem is not ChronicleFile file || !File.Exists(file.Path))
                {
                    RefreshReports();
                    throw new FileNotFoundException("Choose an available career or run Update Chronicle to regenerate missing reports.");
                }
                path = file.Path;
            }
            else if (!Path.IsPathFullyQualified(path) || !Directory.Exists(path))
            {
                throw new DirectoryNotFoundException("Select an existing output folder or run Update Chronicle to create it.");
            }
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception error)
        {
            ShowError("Unable to open the selected location.", error);
        }
    }

    private void OnClosing(object? sender, FormClosingEventArgs args)
    {
        if (_busy)
        {
            args.Cancel = true;
            return;
        }
        DesktopSettings settings = Current();
        if (settings != (_saved with { LastUpdate = null }))
        {
            SavePreferences(settings);
        }
    }

    private void SavePreferences(DesktopSettings settings)
    {
        try
        {
            settings.Save(Preferences);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowError("Could not save preferences.", error);
        }
    }

    private void ShowError(string message, Exception error)
    {
        _status.Text = $"{message} {error.Message}";
        try
        {
            Directory.CreateDirectory(_folder);
            File.AppendAllText(Path.Combine(_folder, "errors.log"), $"{DateTimeOffset.UtcNow:O} {error}\n");
        }
        catch (Exception logError) when (logError is IOException or UnauthorizedAccessException)
        {
            _status.Text += " Local diagnostics could not be saved.";
        }
        MessageBox.Show(this, _status.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
