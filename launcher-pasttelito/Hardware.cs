// ItsNotPasttelito VI - what the PC has: graphics card (name, own memory, driver), RAM,
// page file, Windows version. Read from the registry and Windows, nothing installed.
using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Pasttelito
{
    public sealed class Hardware
    {
        public string GpuName = "";
        public double VramGb;          // the card's own memory
        public string DriverVersion = "";
        public bool IsNvidia, IsAmd, IsIntel;
        public int RtxSeries;          // 20, 30, 40, 50 (0: not an RTX)
        public double RamGb;
        public double CommitLimitGb;   // RAM + page file
        public int WindowsBuild;

        public bool IsNvidiaRtx { get { return IsNvidia && RtxSeries >= 20; } }
        public bool IsWindows11 { get { return WindowsBuild >= 22000; } }
        /// The cards Vodka is offered for: NVIDIA RTX with 6 to 16 GB of their own (8 GB reads as 7.99).
        public bool SuitsVodka { get { return IsNvidiaRtx && VramGb >= 5.5 && VramGb < 16.6; } }
        /// DLSS frame generation: RTX 40 and later (NVIDIA's rule).
        public bool HasDlssFrameGen { get { return IsNvidia && RtxSeries >= 40; } }
        /// More than 2x (DLSS multi frame generation): RTX 50 and later.
        public bool HasMultiFrameGen { get { return IsNvidia && RtxSeries >= 50; } }

        public static Hardware Detect()
        {
            var hw = new Hardware();
            try { ReadGpu(hw); } catch (Exception) { }
            try { ReadMemory(hw); } catch (Exception) { }
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    int b;
                    if (k != null && int.TryParse(Convert.ToString(k.GetValue("CurrentBuildNumber")), out b)) hw.WindowsBuild = b;
                }
            }
            catch (Exception) { }
            return hw;
        }

        // The display adapters' class key: each card's DriverDesc, DriverVersion and its memory
        // size as a 64-bit value (WMI's AdapterRAM stops at 4 GB).
        static void ReadGpu(Hardware hw)
        {
            string device = "";
            const string cls = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            using (var root = Registry.LocalMachine.OpenSubKey(cls))
            {
                if (root == null) return;
                foreach (string sub in root.GetSubKeyNames())
                {
                    if (sub.Length != 4) continue; // 0000, 0001, ...
                    using (var k = root.OpenSubKey(sub))
                    {
                        if (k == null) continue;
                        string name = Convert.ToString(k.GetValue("DriverDesc") ?? "");
                        if (name.Length == 0) continue;
                        long bytes = 0;
                        object q = k.GetValue("HardwareInformation.qwMemorySize");
                        if (q is long) bytes = (long)q;
                        else if (q is byte[] && ((byte[])q).Length >= 8) bytes = BitConverter.ToInt64((byte[])q, 0);
                        else
                        {
                            object d = k.GetValue("HardwareInformation.MemorySize");
                            if (d is int) bytes = (uint)(int)d;
                            else if (d is byte[] && ((byte[])d).Length >= 4) bytes = BitConverter.ToUInt32((byte[])d, 0);
                        }
                        double gb = bytes / 1073741824.0;
                        // The card with the most memory of its own (not an integrated one).
                        if (gb > hw.VramGb || hw.GpuName.Length == 0)
                        {
                            hw.GpuName = name.Trim();
                            device = Convert.ToString(k.GetValue("MatchingDeviceId") ?? "").ToUpperInvariant();
                            hw.VramGb = gb;
                            hw.DriverVersion = Convert.ToString(k.GetValue("DriverVersion") ?? "");
                        }
                    }
                }
            }
            string n = hw.GpuName.ToUpperInvariant();
            hw.IsNvidia = n.Contains("NVIDIA") || n.Contains("GEFORCE") || n.Contains("RTX");
            hw.IsAmd = n.Contains("AMD") || n.Contains("RADEON");
            hw.IsIntel = n.Contains("INTEL") && !hw.IsNvidia && !hw.IsAmd;
            // A driver with a name of no maker (Windows' basic one): by the card's own id.
            if (!hw.IsNvidia && !hw.IsAmd && !hw.IsIntel)
            {
                hw.IsNvidia = device.Contains("VEN_10DE");
                hw.IsAmd = device.Contains("VEN_1002");
                hw.IsIntel = device.Contains("VEN_8086");
            }
            Match m = Regex.Match(n, @"RTX\s*(?:A)?\s*(\d)(\d)\d{2}");
            if (m.Success) hw.RtxSeries = int.Parse(m.Groups[1].Value + "0");
            if (hw.RtxSeries == 10 || hw.RtxSeries == 0)
            {
                // "RTX 2060" .. "RTX 5090": the first digit is the series.
                Match m2 = Regex.Match(n, @"RTX\s*(\d)0\d0");
                if (m2.Success) hw.RtxSeries = int.Parse(m2.Groups[1].Value) * 10;
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        static void ReadMemory(Hardware hw)
        {
            var st = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(st))
            {
                hw.RamGb = st.ullTotalPhys / 1073741824.0;
                // ullTotalPageFile is the commit limit: RAM plus every page file.
                hw.CommitLimitGb = st.ullTotalPageFile / 1073741824.0;
            }
        }

        /// One line for the main screen.
        public string Summary
        {
            get
            {
                string gpu = GpuName.Length > 0 ? GpuName : "?";
                return string.Format("{0} · {1:0} GB  |  RAM {2:0} GB", gpu, VramGb, RamGb);
            }
        }
    }
}
