using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AcrSteerLock
{
    /// <summary>Windows HID calls for any USB wheel base. Knows no brand.</summary>
    static class Hid
    {
        const int HidpSuccess = 0x110000;

        [StructLayout(LayoutKind.Sequential)] struct DevInterface { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(IntPtr p);
        [DllImport("hid.dll")] static extern int HidP_GetValueCaps(int type, byte[] caps, ref ushort n, IntPtr p);
        [DllImport("hid.dll")] static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint v, IntPtr p, byte[] r, uint len);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevsW(ref Guid g, IntPtr e, IntPtr w, int f);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref DevInterface o);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr s, ref DevInterface i, IntPtr d, int n, out int req, IntPtr x);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFileW(string p, uint a, uint s, IntPtr x, uint c, uint f, IntPtr t);

        /// <summary>Path of the first device with all these parts in it, such as "vid_1234&amp;pid_5678". Null if there is none.</summary>
        public static string Find(params string[] parts)
        {
            Guid g; HidD_GetHidGuid(out g);
            var set = SetupDiGetClassDevsW(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
            try
            {
                var d = new DevInterface { Size = Marshal.SizeOf(typeof(DevInterface)) };
                for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d); i++)
                {
                    int n, unused;
                    SetupDiGetDeviceInterfaceDetailW(set, ref d, IntPtr.Zero, 0, out n, IntPtr.Zero);
                    var m = Marshal.AllocHGlobal(n);
                    try
                    {
                        Marshal.WriteInt32(m, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetailW(set, ref d, m, n, out unused, IntPtr.Zero)) continue;
                        var path = Marshal.PtrToStringUni(IntPtr.Add(m, 4)).ToLowerInvariant();
                        if (parts.All(path.Contains)) return path;
                    }
                    finally { Marshal.FreeHGlobal(m); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return null;
        }

        static SafeFileHandle Open(string path)
        {
            var h = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            if (h.IsInvalid) throw new Win32Exception();
            return h;
        }

        /// <summary>report[0] is the report id on the way in.</summary>
        public static void GetFeature(string path, byte[] report)
        {
            using (var h = Open(path)) if (!HidD_GetFeature(h, report, report.Length)) throw new Win32Exception();
        }

        public static void SetFeature(string path, byte[] report)
        {
            using (var h = Open(path)) if (!HidD_SetFeature(h, report, report.Length)) throw new Win32Exception();
        }

        /// <summary>The X axis, -1 to 1, from the next input report with this id.</summary>
        public static double SteeringAxis(string path, byte reportId)
        {
            using (var h = Open(path))
            using (var fs = new FileStream(h, FileAccess.Read, 64, true))
            {
                var r = new byte[64];
                for (int i = 0; ; i++)
                {
                    if (!fs.ReadAsync(r, 0, r.Length).Wait(1000)) throw new IOException("No steering position from the base");
                    if (r[0] == reportId) break;
                    if (i == 20) throw new IOException("No steering position from the base");
                }
                IntPtr p;
                if (!HidD_GetPreparsedData(h, out p)) throw new Win32Exception();
                try
                {
                    ushort n = 64; var c = new byte[64 * 72];
                    HidP_GetValueCaps(0, c, ref n, p);
                    for (int k = 0; k < n * 72; k += 72)
                    {
                        if (BitConverter.ToUInt16(c, k) != 1 || c[k + 12] != 0 || BitConverter.ToUInt16(c, k + 56) != 0x30) continue;
                        uint v;
                        if (HidP_GetUsageValue(0, 1, 0, 0x30, out v, p, r, 64) != HidpSuccess) break;
                        int lo = BitConverter.ToInt32(c, k + 40), hi = BitConverter.ToInt32(c, k + 44);
                        int x = lo < 0 ? (short)v : (int)v;
                        if (hi <= lo) hi = 65535;
                        return (x - (lo + hi) / 2.0) / ((hi - lo) / 2.0);
                    }
                    throw new IOException("No steering axis in the base's report");
                }
                finally { HidD_FreePreparsedData(p); }
            }
        }
    }
}
