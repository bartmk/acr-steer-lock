using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using GameReaderCommon;
using SimHub.Plugins;

namespace AcrSteerLock
{
    [PluginName("ACR Steer Lock")]
    [PluginAuthor("ACR Steer Lock contributors")]
    [PluginDescription("Sets the wheel base's hard stop to the steering angle of the AC Rally car you drive")]
    public class SteerLockPlugin : IPlugin, IDataPlugin, IWPFSettingsV2
    {
        static readonly string StateFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AcrSteerLock", "state.txt");

        public PluginManager PluginManager { get; set; }
        public ImageSource PictureIcon { get { return null; } }
        public string LeftMenuTitle { get { return "ACR Steer Lock"; } }

        public Settings Settings;
        public Controller Controller;
        public string Problem = "";
        readonly object gate = new object();
        volatile Telemetry telemetry = new Telemetry();
        DateTime telemetryAt;
        Timer timer;
        bool ended;

        public void Init(PluginManager pluginManager)
        {
            Settings = this.ReadCommonSettings("Settings", () => new Settings());
            Controller = new Controller(WheelBases.All, Settings, Save);
            this.AttachDelegate("Status", () => StatusText);
            this.AttachDelegate("Car", () => Controller.Car);
            this.AttachDelegate("Angle", () => Controller.Target);
            timer = new Timer(_ => Tick(), null, 1000, 500);
        }

        public string StatusText { get { return Problem != "" ? "WARNING: " + Problem : Controller.Status; } }

        public void Save() { this.SaveCommonSettings("Settings", Settings); }

        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            var d = data.NewData;
            bool valid = data.GameRunning && d != null && data.GameName == "AssettoCorsaRally";
            telemetry = new Telemetry { Valid = valid, SpeedKmh = valid ? d.SpeedKmh : 0, CarModel = valid ? d.CarModel : null };
            telemetryAt = DateTime.UtcNow;
        }

        void Tick()
        {
            if (!Monitor.TryEnter(gate)) return;    // the last one is still talking to the base
            try
            {
                if (ended) return;
                DateTime started;
                bool running = GameRunning(out started);
                var t = DateTime.UtcNow - telemetryAt < TimeSpan.FromSeconds(1) ? telemetry : new Telemetry();
                string before = StatusText;
                try { Controller.Tick(DateTime.UtcNow, running, ReadLive(started), t); Problem = ""; }
                catch (Exception e) { Problem = (e is AggregateException ? e.InnerException : e).Message; }
                if (StatusText != before) SimHub.Logging.Current.Info("AcrSteerLock: " + Controller.Car + " " + StatusText);
            }
            finally { Monitor.Exit(gate); }
        }

        static bool GameRunning(out DateTime started)
        {
            started = DateTime.MinValue;
            var all = Process.GetProcessesByName("acr");
            try
            {
                if (all.Length == 0) return false;
                try { started = all[0].StartTime.ToUniversalTime(); } catch (Exception) { }
                return true;
            }
            finally { foreach (var p in all) p.Dispose(); }
        }

        static LiveCar ReadLive(DateTime gameStarted)
        {
            try
            {
                if (!File.Exists(StateFile)) return new LiveCar();
                using (var r = new StreamReader(new FileStream(StateFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                    return LiveCar.Parse(r.ReadToEnd(), File.GetLastWriteTimeUtc(StateFile) >= gameStarted);
            }
            catch (IOException) { return new LiveCar(); }
        }

        public void End(PluginManager pluginManager)
        {
            timer.Dispose();
            lock (gate)
            {
                ended = true;
                try { Controller.Restore(); }
                catch (Exception e) { SimHub.Logging.Current.Error("AcrSteerLock: restore failed, tried again at the next start", e); }
                Save();
            }
        }

        public Control GetWPFSettingsControl(PluginManager pluginManager) { return new SettingsView(this); }
    }
}
