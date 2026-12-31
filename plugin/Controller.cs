using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace AcrSteerLock
{
    public class CarEntry
    {
        public string Asset { get; set; }
        public string Name { get; set; }
        public string SimHubModel { get; set; }
        public int Angle { get; set; }
        public int? Override { get; set; }
    }

    public class OriginalStop { public int Angle, Firmness, LastWritten; }

    public class Settings
    {
        public bool Enabled = true;
        public int? Firmness;       // null: the firmest the base has
        public int ExtraDegrees = 0;
        public List<CarEntry> Cars = new List<CarEntry>();
        /// <summary>By base name. An entry is there while that base holds one of our stops.</summary>
        public Dictionary<string, OriginalStop> Originals = new Dictionary<string, OriginalStop>();
    }

    /// <summary>What the game mod wrote. Fresh: written since this run of the game started.</summary>
    public class LiveCar
    {
        public bool Fresh;
        public string Asset, Name;
        public double Half;

        public static LiveCar Parse(string text, bool fresh)
        {
            var live = new LiveCar { Fresh = fresh };
            var p = (text ?? "").Trim().Split('|');
            if (p[p.Length - 1] != "end") { live.Fresh = false; return live; }
            double half;
            if (p.Length == 5 && p[0] == "car"
                && double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out half)
                && half >= 45 && half <= 1260)
            { live.Asset = p[1]; live.Name = p[2]; live.Half = half; }
            return live;
        }
    }

    public class Telemetry { public bool Valid; public double SpeedKmh; public string CarModel; }

    /// <summary>When to set and restore the stop. Knows no brand of wheel base and touches no files or USB itself.</summary>
    public class Controller
    {
        const double CentreDegrees = 20, StandstillKmh = 1;
        const int MaxOverwrites = 3;
        static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(5), SafeFor = TimeSpan.FromSeconds(1);

        readonly IWheelBase[] bases;
        IWheelBase wheel;       // the connected one; looked for again after an error
        readonly Settings settings;
        readonly Action save;
        string stageKey;
        int target, overwrites, failures;
        bool done, gaveUp;
        DateTime lastCheck, safeSince = DateTime.MaxValue;

        public string Status = "Waiting for AC Rally";
        public string Car = "";
        public int Target { get { return stageKey == null ? 0 : target; } }

        public Controller(IWheelBase[] bases, Settings settings, Action save)
        { this.bases = bases; this.settings = settings; this.save = save; }

        public IWheelBase Wheel { get { return wheel; } }

        void FindWheel()
        {
            if (wheel == null) wheel = bases.FirstOrDefault(b => b.IsConnected());
            if (wheel == null) throw new IOException("No supported wheel base found");
        }

        int Firmness()
        {
            int top = Math.Max(0, wheel.FirmnessLevels.Length - 1);
            return Math.Max(0, Math.Min(settings.Firmness ?? top, top));
        }

        public void Tick(DateTime now, bool gameRunning, LiveCar live, Telemetry t)
        {
            try { Step(now, gameRunning, live, t); }
            catch { wheel = null; throw; }
        }

        void Step(DateTime now, bool gameRunning, LiveCar live, Telemetry t)
        {
            if (!gameRunning || !settings.Enabled)
            {
                stageKey = null; Car = "";
                Status = settings.Enabled ? "Waiting for AC Rally" : "Switched off";
                Restore();
                return;
            }

            CarEntry car = live.Fresh
                ? (live.Asset == null ? null : Remember(live))
                : (t.Valid && !string.IsNullOrEmpty(t.CarModel) ? settings.Cars.FirstOrDefault(c => c.SimHubModel == t.CarModel) : null);
            if (car == null)
            {
                stageKey = null; Car = "";
                Status = live.Fresh ? "Waiting for a car" : "No angle: the game mod isn't reporting and this car has no saved angle";
                return;
            }

            int want = car.Override ?? car.Angle + settings.ExtraDegrees;
            if (stageKey != car.Asset || target != want)
            {
                stageKey = car.Asset; target = want; Car = car.Name;
                done = gaveUp = false; overwrites = failures = 0;
                lastCheck = DateTime.MinValue; safeSince = DateTime.MaxValue;
            }
            if (gaveUp || (done && now - lastCheck < CheckEvery)) return;
            lastCheck = now;

            FindWheel();
            var s = wheel.Read();
            int angle = Math.Max(90, Math.Min(want, s.MaxAngle)), firmness = Firmness();
            if (s.Angle == angle && s.Firmness == firmness)
            {
                done = true;
                if (live.Fresh && t.Valid && !string.IsNullOrEmpty(t.CarModel) && car.SimHubModel != t.CarModel)
                { car.SimHubModel = t.CarModel; save(); }
                Status = "Stop set to " + angle + "°" + (angle < want ? " (limited by the base's rotation range)" : "") + (live.Fresh ? "" : ", from the saved list");
                return;
            }
            if (done)
            {
                done = false;
                if (++overwrites > MaxOverwrites) { GiveUp("Another program, such as the base's own software, keeps changing the stop. Not setting it again on this stage"); return; }
            }

            // Moving the stop inside the wheel's position can kill force feedback: only standing still and centred.
            bool safe = t.Valid && Math.Abs(t.SpeedKmh) < StandstillKmh && Math.Abs(wheel.WheelDegrees()) < CentreDegrees;
            if (!safe) { safeSince = DateTime.MaxValue; Status = "Waiting to set " + angle + "°: stand still with the wheel centred"; return; }
            if (safeSince == DateTime.MaxValue) safeSince = now;
            if (now - safeSince < SafeFor) return;

            OriginalStop original;
            if (!settings.Originals.TryGetValue(wheel.Name, out original))
                settings.Originals[wheel.Name] = original = new OriginalStop { Angle = s.Angle, Firmness = s.Firmness };
            original.LastWritten = angle;
            save();     // before the write: a crash after it can still be put right at the next start
            wheel.WriteStop(angle, firmness);
            var after = wheel.Read();
            if (after.Angle == angle && after.Firmness == firmness) { done = true; Status = "Stop set to " + angle + "°"; }
            else if (++failures >= 3) GiveUp("The base didn't accept the stop");
        }

        void GiveUp(string why) { gaveUp = true; Status = "WARNING: " + why; }

        CarEntry Remember(LiveCar live)
        {
            int full = (int)Math.Round(live.Half * 2);
            var car = settings.Cars.FirstOrDefault(c => c.Asset == live.Asset);
            if (car == null) { car = new CarEntry { Asset = live.Asset }; settings.Cars.Add(car); }
            if (car.Angle != full || car.Name != live.Name) { car.Angle = full; car.Name = live.Name; save(); }
            return car;
        }

        /// <summary>Puts the stop back as it was. Left alone if something else has changed it since.</summary>
        public void Restore()
        {
            if (settings.Originals.Count == 0) return;
            FindWheel();
            OriginalStop o;
            if (!settings.Originals.TryGetValue(wheel.Name, out o)) return;
            var s = wheel.Read();
            if (s.Angle == o.LastWritten)
            {
                int angle = Math.Max(90, Math.Min(o.Angle, s.MaxAngle));
                if (Math.Abs(wheel.WheelDegrees()) > angle / 2.0 - CentreDegrees) { Status = "Waiting to restore " + angle + "°: centre the wheel"; return; }
                wheel.WriteStop(angle, o.Firmness);
                if (wheel.Read().Angle != angle) { Status = "WARNING: the base didn't accept the restored stop"; return; }
                Status = "Restored to " + angle + "°";
            }
            settings.Originals.Remove(wheel.Name);
            save();
        }
    }
}
