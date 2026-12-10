using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Devices.Haptics;

// ShotPulse - CS2 -> MX Master 4 haptics bridge.
// CS2 pushes Game State Integration (GSI) JSON to http://127.0.0.1:3000/ (official, VAC-safe).
// A drop in the active weapon's ammo_clip = a shot -> haptic pulse via the Windows 11 haptics API.
// The haptics API only works from a thread with a window + message loop, so the app always has a (possibly hidden) window.
//
// Run modes:
//   ShotPulse.exe                       normal; window shown (or hidden in the tray if "Run in background" is on)
//   ShotPulse.exe --background          start hidden in the tray
//   ShotPulse.exe --no-hurt             disable damage pulses for this run
//   ShotPulse.exe "<cs2.exe>" <args>    Steam launch option wrapper: ShotPulse.exe %command%
//                                       starts the game, and exits when the game exits.

const int Port = 3000;
const string GsiToken = "cs2haptics";
const string AppName = "ShotPulse";

bool launcher = args.Length > 0 && args[0].EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
bool backgroundArg = args.Contains("--background");
bool noHurtArg = args.Contains("--no-hurt");
string exePath = Environment.ProcessPath ?? Application.ExecutablePath;

// ---- single instance (a second copy only launches the game, or asks the first copy to show itself) ----
using var mutex = new Mutex(true, "Local\\ShotPulse.Cs2Haptics", out bool isFirst);
using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\ShotPulse.Show");

Process? game = null;
if (launcher)
{
    var psi = new ProcessStartInfo(args[0]) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(args[0]) ?? "" };
    foreach (var a in args.Skip(1)) psi.ArgumentList.Add(a);
    game = Process.Start(psi);
}
if (!isFirst)
{
    if (game != null) game.WaitForExit(); else showEvent.Set();   // keep Steam's "playing" status accurate
    return;
}

var settings = Settings.Load();
if (noHurtArg) settings.HurtFeedback = false;
bool exiting = false, badgeMode = false;

// ---- state ----
var tray = new NotifyIcon { Icon = System.Drawing.SystemIcons.Application, Text = AppName, Visible = true };
var pump = new System.Windows.Forms.Timer { Interval = 10 };
var watch = new System.Windows.Forms.Timer { Interval = 1000 };
var queue = new List<(ushort w, double intensity, int count, int tries)>();
int shots = 0, hurts = 0, okCount = 0, badCount = 0; string lastEvent = "waiting for CS2..."; bool cs2Running = false, cs2Seen = false;
var shotWave = KnownSimpleHapticsControllerWaveforms.Step;   // gun shot
var hurtWave = KnownSimpleHapticsControllerWaveforms.Align;  // taking damage
const long MinGapMs = 65;
const int MaxTries = 6;
const int MaxQueue = 40;
long lastPulseTick = 0;

// ---- UI ----
var form = new Form
{
    Text = "ShotPulse", Width = 420, Height = 460, TopMost = true, StartPosition = FormStartPosition.Manual,
    Location = new System.Drawing.Point(20, 20), Icon = System.Drawing.SystemIcons.Application,
};
var status = new Label { AutoSize = true, Font = new System.Drawing.Font("Segoe UI", 10), Margin = new Padding(0, 0, 0, 10) };
var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12), AutoScroll = true };
panel.Controls.Add(status);
var badge = new Label { Dock = DockStyle.Fill, Text = "ShotPulse  ●", TextAlign = System.Drawing.ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, Visible = false };
badge.Click += (_, _) => SetBadge(false);
form.Controls.Add(badge);


CheckBox Check(string text, bool value, Action<bool> onChange)
{
    var c = new CheckBox { Text = text, Checked = value, AutoSize = true, MaximumSize = new System.Drawing.Size(370, 0), Margin = new Padding(0, 3, 0, 3) };
    c.CheckedChanged += (_, _) => { onChange(c.Checked); settings.Save(); };
    panel.Controls.Add(c);
    return c;
}

Check("Run in background (start as a tiny always-on-top badge; closing the window shrinks it to the badge)", settings.RunInBackground, v => settings.RunInBackground = v);
Check("Start with Windows", StartupRegistry.IsEnabled(AppName), v => StartupRegistry.Set(AppName, v ? $"\"{exePath}\" --background" : null));
Check("Quit when CS2 closes", settings.ExitWithCs2, v => settings.ExitWithCs2 = v);
Check("Pulse when I take damage", settings.HurtFeedback, v => settings.HurtFeedback = v);

var steamOption = $"\"{exePath}\" %command%";
var info = new Label
{
    AutoSize = true, MaximumSize = new System.Drawing.Size(370, 0), Margin = new Padding(0, 12, 0, 4),
    Text = "To start automatically with CS2 from Steam: Library > right-click Counter-Strike 2 > Properties > Launch Options, paste this (ShotPulse will quit when the game closes):",
};
var optionBox = new TextBox { ReadOnly = true, Width = 370, Text = steamOption };
panel.Controls.Add(info);
panel.Controls.Add(optionBox);

var buttons = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
var copyBtn = new Button { Text = "Copy launch option", AutoSize = true };
copyBtn.Click += (_, _) => { try { Clipboard.SetText(steamOption); } catch { } };
var testBtn = new Button { Text = "Test pulse", AutoSize = true };
var hideBtn = new Button { Text = "Shrink to badge", AutoSize = true };
hideBtn.Click += (_, _) => SetBadge(true);
var quitBtn = new Button { Text = "Quit ShotPulse", AutoSize = true };
quitBtn.Click += (_, _) => Quit();
buttons.Controls.AddRange(new Control[] { copyBtn, testBtn, hideBtn, quitBtn });
panel.Controls.Add(buttons);
form.Controls.Add(panel);

// Windows only delivers haptics to an app with a window that is actually on screen (not hidden, not covered by the game).
// So "background" mode is a tiny always-on-top badge instead of a hidden window. Click it to expand.
void SetBadge(bool on)
{
    badgeMode = on; panel.Visible = !on; badge.Visible = on;
    if (on) { form.FormBorderStyle = FormBorderStyle.FixedSingle; form.MaximizeBox = false; form.ClientSize = new System.Drawing.Size(140, 28); }
    else { form.FormBorderStyle = FormBorderStyle.Sizable; form.MaximizeBox = true; form.Size = new System.Drawing.Size(420, 460); }
    form.TopMost = true; form.Show();
}

var menu = new ContextMenuStrip();
menu.Items.Add("Open ShotPulse", null, (_, _) => ShowForm());
menu.Items.Add("Test pulse", null, (_, _) => Pulse(shotWave, 1.0, 1));
menu.Items.Add("Quit ShotPulse", null, (_, _) => Quit());
tray.ContextMenuStrip = menu;
form.ContextMenuStrip = menu; badge.ContextMenuStrip = menu;   // right-click the window or badge for Open / Test / Quit
new ToolTip().SetToolTip(badge, "Click: open settings   Right-click: menu   X: quit");
tray.DoubleClick += (_, _) => ShowForm();

void ShowForm() { SetBadge(false); form.WindowState = FormWindowState.Normal; form.Activate(); }
void Quit()
{
    if (exiting) return;
    exiting = true;
    try { tray.Visible = false; tray.Dispose(); } catch { }
    try { pump.Stop(); watch.Stop(); } catch { }
    Application.Exit();
}

// X button: in background mode the expanded window shrinks to the badge; everywhere else (normal mode, or X on the badge) it quits.
form.FormClosing += (_, e) =>
{
    if (!exiting && e.CloseReason == CloseReason.UserClosing && settings.RunInBackground && !badgeMode) { e.Cancel = true; SetBadge(true); }
    else Quit();
};

// ---- haptics ----

void Refresh() => status.Text =
    $"Haptics supported: {InputHapticsManager.IsSupported()}\nCS2: {(cs2Running ? "running" : "not running")}   Listening on 127.0.0.1:{Port}\n\nLast event: {lastEvent}\nShots: {shots}   Hurt: {hurts}\nPulses delivered: {okCount}   failed: {badCount}   queued: {queue.Count}";

// Pulse strength per weapon: (intensity 0..1, repeats). Tweak these to taste.
(double intensity, int count) Strength(string? type, string? weapon) => (type, weapon) switch
{
    (_, "weapon_awp" or "weapon_scar20" or "weapon_g3sg1") => (1.0, 2),   // heavy snipers / autos
    ("SniperRifle", _) => (1.0, 1),
    ("Shotgun", _) => (1.0, 2),
    ("Machine Gun", _) => (1.0, 1),
    ("Rifle", _) => (0.95, 1),
    ("SubmachineGun", _) => (0.8, 1),
    ("Pistol", "weapon_deagle" or "weapon_revolver") => (1.0, 1),
    ("Pistol", _) => (0.6, 1),
    _ => (0.85, 1),
};

// Pulses go through a queue so none are dropped: paced at least MinGapMs apart (safety: ~15/sec max,
// so a full-auto spray can't hammer the motor) and retried a few times if Windows refuses one.

bool Pulse(ushort w, double intensity = 1.0, int count = 1)
{
    if (queue.Count >= MaxQueue) { badCount++; return false; }   // only if we are >2.5s behind
    queue.Add((w, intensity, count, 0));
    return true;
}

void Pump()
{
    if (queue.Count == 0 || Environment.TickCount64 - lastPulseTick < MinGapMs) return;
    var item = queue[0];
    lastPulseTick = Environment.TickCount64;
    bool r;
    try { r = InputHapticsManager.GetForCurrentThread().TrySendHapticWaveformForPlayCount(item.w, 0, item.intensity, item.count, TimeSpan.Zero); }
    catch (Exception e) { lastEvent = "haptic error: " + e.Message; r = false; }
    if (r) { queue.RemoveAt(0); okCount++; }
    else if (item.tries + 1 >= MaxTries) { queue.RemoveAt(0); badCount++; }
    else queue[0] = (item.w, item.intensity, item.count, item.tries + 1);   // retry same pulse first
    if (form.Visible) Refresh();
}

void OnUi(Action a) { if (form.IsHandleCreated) form.BeginInvoke(() => { a(); if (form.Visible) Refresh(); }); }

testBtn.Click += (_, _) => Pulse(shotWave, 1.0, 1);

pump.Tick += (_, _) => Pump();

// Watch CS2 once a second (for the status line, "quit when CS2 closes", and the Steam wrapper).
watch.Tick += (_, _) =>
{
    cs2Running = Process.GetProcessesByName("cs2").Length > 0;
    if (cs2Running) cs2Seen = true;
    if (game != null) { if (game.HasExited) Quit(); }                                  // launched via Steam: follow the game
    else if (settings.ExitWithCs2 && cs2Seen && !cs2Running) Quit();
    if (form.Visible) Refresh();
};

// Second copy asked us to show the window.
var showThread = new Thread(() => { while (showEvent.WaitOne()) form.BeginInvoke(ShowForm); }) { IsBackground = true };

// ---- GSI listener ----
_ = form.Handle;   // create the settings window handle even if it stays hidden
var http = new HttpListener();
http.Prefixes.Add($"http://127.0.0.1:{Port}/");
http.Start();
_ = Task.Run(async () =>
{
    int? lastAmmo = null, lastHealth = null; string? lastWeapon = null;
    while (true)
    {
        var ctx = await http.GetContextAsync();
        if (ctx.Request.HttpMethod == "GET")   // handy for diagnostics: http://127.0.0.1:3000/status
        {
            var json = JsonSerializer.Serialize(new { shots, hurts, delivered = okCount, failed = badCount, queued = queue.Count, cs2Running, visible = form.Visible });
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            ctx.Response.ContentType = "application/json"; ctx.Response.OutputStream.Write(bytes); ctx.Response.Close();
            continue;
        }
        string body;
        using (var r = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding)) body = await r.ReadToEndAsync();
        ctx.Response.StatusCode = 200; ctx.Response.Close();
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (!root.TryGetProperty("auth", out var auth) || auth.GetProperty("token").GetString() != GsiToken) continue;
            if (!root.TryGetProperty("player", out var p)) continue;

            // Only react to our own player, not spectated ones.
            if (root.TryGetProperty("provider", out var prov) && p.TryGetProperty("steamid", out var sid) &&
                prov.TryGetProperty("steamid", out var own) && sid.GetString() != own.GetString()) { lastAmmo = null; continue; }

            if (settings.HurtFeedback && p.TryGetProperty("state", out var st) && st.TryGetProperty("health", out var h))
            {
                int hp = h.GetInt32();
                if (lastHealth is int lh && hp < lh && hp > 0) OnUi(() => { hurts++; lastEvent = "hurt"; Pulse(hurtWave); });
                lastHealth = hp;
            }

            string? weapon = null, type = null; int? ammo = null;
            if (p.TryGetProperty("weapons", out var ws))
                foreach (var w in ws.EnumerateObject())
                    if (w.Value.TryGetProperty("state", out var s) && s.GetString() == "active")
                    {
                        weapon = w.Value.GetProperty("name").GetString();
                        type = w.Value.TryGetProperty("type", out var t) ? t.GetString() : null;
                        if (w.Value.TryGetProperty("ammo_clip", out var a)) ammo = a.GetInt32();
                    }

            bool isGun = type is not (null or "Knife" or "Grenade" or "C4" or "StackableItem" or "Fists" or "Melee");
            if (isGun && ammo is int cur && lastAmmo is int prev && weapon == lastWeapon && cur < prev)
            {
                // One pulse per bullet, even if several shots landed in one GSI update.
                var (inten, cnt) = Strength(type, weapon);
                int fired = Math.Min(prev - cur, 5);
                OnUi(() => { shots += fired; lastEvent = $"shot x{fired} ({weapon})"; for (int i = 0; i < fired; i++) Pulse(shotWave, inten, cnt); });
            }
            lastAmmo = ammo; lastWeapon = weapon;
        }
        catch (Exception e) { OnUi(() => lastEvent = "parse error: " + e.Message); }
    }
});

pump.Start(); watch.Start(); showThread.Start();
Refresh();
form.Show();
if (settings.RunInBackground || backgroundArg) SetBadge(true);
Application.Run();

// ---- settings + autostart ----
class Settings
{
    public bool RunInBackground { get; set; } = false;
    public bool ExitWithCs2 { get; set; } = false;
    public bool HurtFeedback { get; set; } = true;

    static string PathFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShotPulse", "settings.json");
    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFile)) ?? new Settings(); }
        catch { return new Settings(); }
    }
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathFile)!);
            File.WriteAllText(PathFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}

static class StartupRegistry
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool IsEnabled(string name) { using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue(name) != null; }
    public static void Set(string name, string? command)
    {
        using var k = Registry.CurrentUser.OpenSubKey(Key, true);
        if (k == null) return;
        if (command == null) k.DeleteValue(name, false); else k.SetValue(name, command);
    }
}
