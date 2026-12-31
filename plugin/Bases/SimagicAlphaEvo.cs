using System;
using System.IO;

namespace AcrSteerLock
{
    /// <summary>Simagic Alpha EVO (3670:0500). Report layout from github.com/JacKeTUs/simagic-ff, checked on a real base.</summary>
    public class SimagicAlphaEvo : IWheelBase
    {
        public string Name { get { return "Simagic Alpha EVO"; } }
        public string[] FirmnessLevels { get { return new[] { "Soft", "Normal", "Firm" }; } }
        public bool IsConnected() { return Find() != null; }

        static string Find() { return Hid.Find("vid_3670&pid_0500", "&mi_00"); }
        string Path() { var p = Find(); if (p == null) throw new IOException(Name + " not found"); return p; }

        byte[] Status()
        {
            var b = new byte[64]; b[0] = 0x81;
            Hid.GetFeature(Path(), b);
            int max = b[2] | b[3] << 8, stop = b[16] | b[17] << 8;
            if (b[0] != 0x81 || max < 90 || max > 2520 || stop < 90 || stop > 2520 || b[20] > 2)
                throw new IOException("The base's answer doesn't look right (new firmware?)");
            return b;
        }

        public StopState Read()
        {
            var b = Status();
            return new StopState { MaxAngle = b[2] | b[3] << 8, Angle = b[16] | b[17] << 8, Firmness = b[20] };
        }

        public double WheelDegrees() { return Hid.SteeringAxis(Path(), 1) * Read().MaxAngle / 2.0; }

        public void WriteStop(int angle, int firmness)
        {
            var b = Status();
            if (angle < 90 || angle > (b[2] | b[3] << 8) || firmness < 0 || firmness > 2) throw new ArgumentOutOfRangeException("angle");
            var w = new byte[64];
            w[0] = 0x80; w[1] = 0x02; w[2] = (byte)angle; w[3] = (byte)(angle >> 8);
            w[4] = b[18]; w[5] = b[19]; w[6] = (byte)firmness; w[7] = b[21]; w[8] = b[22]; w[9] = b[23];   // the rest as it was
            Hid.SetFeature(Path(), w);
            System.Threading.Thread.Sleep(300);
        }
    }
}
