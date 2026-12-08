using System.Net;
using System.Text.Json;
using System.Windows.Forms;
using Windows.Devices.Haptics;

// CS2 -> MX Master 4 haptics bridge.
// CS2 pushes Game State Integration (GSI) JSON to http://127.0.0.1:3000/ (official, VAC-safe).
// A drop in the active weapon's ammo_clip = a shot -> haptic pulse via the Windows 11 haptics API.
// The haptics API only works from a thread with a window + message loop, hence the small status window.

const int Port = 3000;
const string GsiToken = "cs2haptics";
bool hurtEnabled = !args.Contains("--no-hurt");

var label = new Label { Dock = DockStyle.Fill, Font = new System.Drawing.Font("Segoe UI", 10), Padding = new Padding(8) };
var form = new Form { Text = "CS2 Haptics", Width = 360, Height = 200, TopMost = true, StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(20, 20) };
form.Controls.Add(label);
var queue = new List<(ushort w, double intensity, int count, int tries)>();
int shots = 0, hurts = 0, okCount = 0, badCount = 0; string lastEvent = "waiting for CS2...";

void Refresh() => label.Text =
    $"Haptics supported: {InputHapticsManager.IsSupported()}\nListening on 127.0.0.1:{Port}\n\nLast event: {lastEvent}\nShots: {shots}   Hurt: {hurts}\nPulses delivered: {okCount}   failed: {badCount}   queued: {queue.Count}";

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
const long MinGapMs = 65;
const int MaxTries = 6;
const int MaxQueue = 40;
long lastPulseTick = 0;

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
    Refresh();
}

void OnUi(Action a) { if (form.IsHandleCreated) form.BeginInvoke(() => { a(); Refresh(); }); }

var shotWave = KnownSimpleHapticsControllerWaveforms.Step;   // gun shot
var hurtWave = KnownSimpleHapticsControllerWaveforms.Align;  // taking damage

var pump = new System.Windows.Forms.Timer { Interval = 10 };
pump.Tick += (_, _) => Pump();

form.Shown += (_, _) =>
{
    Refresh();
    pump.Start();
    var http = new HttpListener();
    http.Prefixes.Add($"http://127.0.0.1:{Port}/");
    http.Start();
    _ = Task.Run(async () =>
    {
        int? lastAmmo = null, lastHealth = null; string? lastWeapon = null;
        while (true)
        {
            var ctx = await http.GetContextAsync();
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

                if (hurtEnabled && p.TryGetProperty("state", out var st) && st.TryGetProperty("health", out var h))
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
};

Application.Run(form);
