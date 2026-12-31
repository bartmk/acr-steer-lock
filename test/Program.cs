using System;
using AcrSteerLock;

// "read": the real base, read only. Otherwise: the rules, against a fake base.
if (args.Length > 0 && args[0] == "read")
{
    var real = Array.Find(WheelBases.All, x => x.IsConnected());
    if (real == null) { Console.WriteLine("No supported wheel base found"); return 1; }
    var r = real.Read();
    Console.WriteLine($"{real.Name}: stop={r.Angle} max={r.MaxAngle} firmness={r.Firmness} wheel={real.WheelDegrees():0.0}");
    return 0;
}
int bad = 0;
void Check(string what, bool ok) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }
LiveCar Car(string a, double half) => LiveCar.Parse(FormattableString.Invariant($"car|{a}|{a} name|{half}|end"), true);
var none = LiveCar.Parse("none|end", true); var dead = new LiveCar();

(Fake b, Settings s, Controller c, Func<LiveCar, bool, int> run) New(Settings given = null)
{
    var b = new Fake(); var s = given ?? new Settings(); var c = new Controller(new IWheelBase[] { b }, s, () => { }); var now = DateTime.UtcNow;
    return (b, s, c, (live, game) => { for (int i = 0; i < 24; i++) { now = now.AddSeconds(0.5); c.Tick(now, game, live, new Telemetry { Valid = true, CarModel = live.Name ?? "Fabia name" }); } return b.S.Angle; });
}
var (b, s, c, run) = New();
Check("menu: nothing written", run(none, true) == 1440 && b.Writes == 0);
b.Wheel = -140; Check("wheel over half way to the stop: waits", run(Car("Fabia", 270), true) == 1440 && b.Writes == 0 && c.Status.EndsWith("centre"));
b.Wheel = 130; Check("wheel under half way: 540, once", run(Car("Fabia", 270), true) == 540 && b.Writes == 1);
Check("range untouched, firm", b.S.MaxAngle == 1440 && b.S.Firmness == 2);
Check("next car, wheel too far for its stop: waits", run(Car("i20", 226), true) == 540); b.Wheel = 100;
Check("next car, straight from the last: 452", run(Car("i20", 226), true) == 452);
b.S.Angle = 1440; b.Wheel = 200; Check("overwritten, wheel turned: waits", run(Car("i20", 226), true) == 1440); b.Wheel = 0;
Check("overwritten, wheel back: set again", run(Car("i20", 226), true) == 452);
for (int i = 0; i < 4; i++) { b.S.Angle = 1440; run(Car("i20", 226), true); }
Check("overwritten again and again: gives up", b.S.Angle == 1440 && c.Status.StartsWith("WARNING"));
Check("next stage: tries again", run(none, true) == 1440 && run(Car("i20", 226), true) == 452);
Check("game closed: 1440 and soft again", run(none, false) == 1440 && b.S.Firmness == 0 && s.Originals.Count == 0);

(b, s, c, run) = New(); run(Car("Fabia", 270), true); run(none, false);
Check("mod dead: saved angle", run(dead, true) == 540);
(b, s, c, run) = New(); Check("mod dead, unknown car: nothing", run(dead, true) == 1440 && b.Writes == 0);
(b, s, c, run) = New(); run(Car("Fabia", 270), true); b.S.Angle = 900; run(none, false);
Check("changed by hand before closing: left alone", b.S.Angle == 900 && s.Originals.Count == 0);
(b, s, c, run) = New(); run(Car("Fabia", 270), true);
var b2 = new Fake(); b2.S.Angle = 540; b2.S.Firmness = 2; new Controller(new IWheelBase[] { b2 }, s, () => { }).Tick(DateTime.UtcNow, false, none, new Telemetry());
Check("SimHub crashed: restored at next start", b2.S.Angle == 1440);
(b, s, c, run) = New(); b.S.MaxAngle = 900; b.S.Angle = 900; Check("car wider than the range: limited", run(Car("Fulvia", 585), true) == 900);
(b, s, c, run) = New(); run(Car("Fabia", 270), true); s.Cars[0].Override = 600; Check("override", run(Car("Fabia", 270), true) == 600);
(b, s, c, run) = New(); b.Levels = new string[0];
Check("base without firmness: set and restored", run(Car("Fabia", 270), true) == 540 && b.S.Firmness == 0 && run(none, false) == 1440);
(b, s, c, run) = New(); run(Car("Fabia", 270), true);
var other = new Fake { Name = "Other" }; new Controller(new IWheelBase[] { other }, s, () => { }).Tick(DateTime.UtcNow, false, none, new Telemetry());
Check("another base connected: not given the first one's stop", other.Writes == 0 && s.Originals.Count == 1);
(b, s, c, run) = New(); b.Connected = false; string error = "";
try { run(Car("Fabia", 270), true); } catch (System.IO.IOException e) { error = e.Message; }
b.Connected = true; Check("no base: says so, then finds it", error != "" && run(Car("Fabia", 270), true) == 540);
Check("half-written file ignored", !LiveCar.Parse("car|Fabia|Fab", true).Fresh);
Console.WriteLine(bad == 0 ? "ALL OK" : bad + " FAILED"); return bad;

class Fake : IWheelBase
{
    public StopState S = new StopState { MaxAngle = 1440, Angle = 1440, Firmness = 0 }; public double Wheel; public int Writes;
    public string[] Levels = { "Soft", "Normal", "Firm" }; public bool Connected = true;
    public string Name { get; set; } = "Fake";
    public string[] FirmnessLevels => Levels;
    public bool IsConnected() => Connected;
    public StopState Read() => new StopState { MaxAngle = S.MaxAngle, Angle = S.Angle, Firmness = S.Firmness };
    public double WheelDegrees() => Wheel;
    public void WriteStop(int angle, int firmness) { S.Angle = angle; S.Firmness = firmness; Writes++; }
}
