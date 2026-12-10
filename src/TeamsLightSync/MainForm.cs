using System.Drawing;
using System.Windows.Forms;
using Windows.Devices.Enumeration;
using Windows.Devices.Lights;
using WinColor = Windows.UI.Color;

namespace TeamsLightSync;

public sealed class MainForm : Form
{
    private readonly ComboBox devices = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 425 };
    private readonly ComboBox statuses = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
    private readonly Label availability = new() { AutoSize = true, Text = "Not connected" };
    private readonly TextBox log = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 560, Height = 140 };
    private readonly NumericUpDown brightness = new() { Minimum = 1, Maximum = 100, Value = 60, Width = 70 };
    private readonly CheckBox enabled = new() { Text = "Enable lighting control", Checked = true, AutoSize = true };
    private readonly CheckBox followStatus = new() { Text = "Apply simulated status automatically", Checked = true, AutoSize = true };
    private readonly NotifyIcon tray = new() { Icon = SystemIcons.Application, Visible = true, Text = "TeamsLightSync (simulation)" };
    private readonly System.Windows.Forms.Timer poll = new() { Interval = 5000 };
    private readonly List<(string Name, string Id)> found = new();
    private LampArray? active;
    private bool scanning;
    private bool closing;
    private string? lastApplied;

    public MainForm()
    {
        Text = "TeamsLightSync v0.2 | WDL preview";
        ClientSize = new Size(620, 500);
        MinimumSize = new Size(635, 535);
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(16) };
        Controls.Add(layout);
        layout.Controls.Add(new Label { Text = "Windows Dynamic Lighting devices", AutoSize = true, Font = new Font(Font, FontStyle.Bold) });
        var deviceRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        deviceRow.Controls.Add(devices);
        var refresh = new Button { Text = "Refresh", AutoSize = true };
        refresh.Click += async (_, _) => await ScanAsync();
        deviceRow.Controls.Add(refresh);
        layout.Controls.Add(deviceRow);
        layout.Controls.Add(availability);
        layout.Controls.Add(enabled);
        layout.Controls.Add(new Label { Text = "Simulated Teams status (Microsoft Graph not connected)", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 15, 3, 3) });
        foreach (var status in new[] { "Available", "Busy", "In a meeting", "In a call", "Do not disturb", "Away", "Be right back", "Offline" }) statuses.Items.Add(status);
        statuses.SelectedIndex = 0;
        var statusRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        statusRow.Controls.Add(statuses);
        var apply = new Button { Text = "Apply status color", AutoSize = true };
        apply.Click += (_, _) => ApplySelectedStatus(force: true);
        statusRow.Controls.Add(apply);
        layout.Controls.Add(statusRow);
        layout.Controls.Add(followStatus);
        var brightnessRow = new FlowLayoutPanel { AutoSize = true };
        brightnessRow.Controls.Add(new Label { Text = "Brightness %", AutoSize = true, Margin = new Padding(3, 8, 8, 3) });
        brightnessRow.Controls.Add(brightness);
        layout.Controls.Add(brightnessRow);
        layout.Controls.Add(new Label { Text = "Quick color test", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 15, 3, 3) });
        var colors = new FlowLayoutPanel { AutoSize = true };
        foreach (var (name, color) in new[] { ("Green", Color.LimeGreen), ("Red", Color.Red), ("Purple", Color.MediumPurple), ("Yellow", Color.Gold), ("White", Color.White), ("Off", Color.Black) })
        {
            var b = new Button { Text = name, AutoSize = true };
            b.Click += (_, _) => SetLighting(color, name, force: true);
            colors.Controls.Add(b);
        }
        layout.Controls.Add(colors);
        layout.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(570, 0), Text = "Preview only: unsigned builds may be blocked by Smart App Control. Unpackaged app lighting may not persist in the background." });
        layout.Controls.Add(new Label { Text = "Diagnostic log", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 14, 3, 3) });
        layout.Controls.Add(log);

        devices.SelectedIndexChanged += async (_, _) => await SelectDeviceAsync();
        statuses.SelectedIndexChanged += (_, _) => { if (followStatus.Checked) ApplySelectedStatus(); };
        brightness.ValueChanged += (_, _) => { if (followStatus.Checked) ApplySelectedStatus(); };
        enabled.CheckedChanged += (_, _) => { lastApplied = null; if (enabled.Checked) ApplySelectedStatus(); else Write("Control paused; previous device effect is not restored by this app."); };
        poll.Tick += async (_, _) => await ScanAsync(quiet: true);
        poll.Start();
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); });
        menu.Items.Add("Refresh devices", null, async (_, _) => await ScanAsync());
        menu.Items.Add("Exit", null, (_, _) => { closing = true; Close(); });
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); };
        Shown += async (_, _) => await ScanAsync();
    }

    private void Write(string message)
    {
        if (!IsDisposed) log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private async Task ScanAsync(bool quiet = false)
    {
        if (scanning || closing) return;
        scanning = true;
        try
        {
            var list = await DeviceInformation.FindAllAsync(LampArray.GetDeviceSelector());
            var newDevices = list.Select(x => (Name: x.Name, Id: x.Id)).ToList();
            var oldId = devices.SelectedIndex >= 0 && devices.SelectedIndex < found.Count ? found[devices.SelectedIndex].Id : null;
            bool changed = newDevices.Count != found.Count || newDevices.Where((d, i) => i >= found.Count || d.Id != found[i].Id).Any();
            if (changed)
            {
                devices.Items.Clear(); found.Clear(); found.AddRange(newDevices);
                foreach (var d in found) devices.Items.Add(string.IsNullOrWhiteSpace(d.Name) ? "Unnamed WDL device" : d.Name);
                int index = found.FindIndex(d => d.Id == oldId);
                devices.SelectedIndex = index >= 0 ? index : (found.Count > 0 ? 0 : -1);
                if (found.Count == 0) { active = null; availability.Text = "No WDL device found. Connect/power on your Scape."; }
            }
            if (!quiet || changed) Write($"WDL scan: {found.Count} device(s).");
            if (devices.SelectedIndex >= 0 && (active is null || !active.IsConnected)) await SelectDeviceAsync();
            else if (active is not null) availability.Text = $"Connected: {active.IsConnected} | LEDs: {active.LampCount}";
        }
        catch (Exception ex) { Write($"Scan failed: {ex}"); availability.Text = "Scan error (see log)"; }
        finally { scanning = false; }
    }

    private async Task SelectDeviceAsync()
    {
        active = null; lastApplied = null;
        if (devices.SelectedIndex < 0 || devices.SelectedIndex >= found.Count) return;
        try
        {
            var selected = found[devices.SelectedIndex];
            active = await LampArray.FromIdAsync(selected.Id);
            availability.Text = active is null ? "Unable to open device" : $"Connected: {active.IsConnected} | LEDs: {active.LampCount}";
            Write($"Selected: {selected.Name}; connected: {active?.IsConnected}");
            if (followStatus.Checked) ApplySelectedStatus();
        }
        catch (Exception ex) { Write($"Open failed: {ex}"); }
    }

    private void ApplySelectedStatus(bool force = false)
    {
        var status = statuses.SelectedItem?.ToString() ?? "Available";
        var color = status switch
        {
            "Available" => Color.LimeGreen,
            "Busy" or "In a meeting" or "In a call" => Color.Red,
            "Do not disturb" => Color.MediumPurple,
            "Away" or "Be right back" => Color.Gold,
            _ => Color.White
        };
        SetLighting(color, status, force);
    }

    private void SetLighting(Color color, string label, bool force = false)
    {
        if (!enabled.Checked) { Write("Lighting control is paused."); return; }
        if (active is null) { Write("No device selected."); return; }
        try
        {
            if (!active.IsConnected) { Write("Device disconnected; waiting for reconnect."); return; }
            var key = $"{label}|{brightness.Value}|{devices.SelectedIndex}";
            if (!force && key == lastApplied) return;
            active.BrightnessLevel = (double)brightness.Value / 100.0;
            active.SetColor(WinColor.FromArgb(255, color.R, color.G, color.B));
            lastApplied = key;
            Write($"Applied {label}: #{color.R:X2}{color.G:X2}{color.B:X2} at {brightness.Value}%.");
        }
        catch (Exception ex) { Write($"Lighting error: {ex}"); }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!closing && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true; Hide(); tray.ShowBalloonTip(2000, "TeamsLightSync", "Still running; background lighting is not guaranteed in this preview.", ToolTipIcon.Info);
            return;
        }
        poll.Stop(); tray.Visible = false; tray.Dispose(); base.OnFormClosing(e);
    }
}
