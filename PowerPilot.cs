using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
namespace PowerPilot
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength; public uint dwMemoryLoad;
            public ulong ullTotalPhys; public ulong ullAvailPhys;
            public ulong ullTotalPageFile; public ulong ullAvailPageFile;
            public ulong ullTotalVirtual; public ulong ullAvailVirtual; public ulong ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus; public byte BatteryFlag; public byte BatteryLifePercent;
            public byte SystemStatusFlag; public int BatteryLifeTime; public int BatteryFullLifeTime;
        }
        [DllImport("kernel32.dll")]
        public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, int Msg, IntPtr wParam, string lParam, int flags, int timeout, out IntPtr result);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
        [DllImport("powrprof.dll")] public static extern uint PowerGetActiveScheme(IntPtr user, out IntPtr scheme);
        [DllImport("powrprof.dll")] public static extern uint PowerReadACValueIndex(IntPtr user, IntPtr scheme, IntPtr sub, IntPtr setting, out uint val);
        [DllImport("powrprof.dll")] public static extern uint PowerReadDCValueIndex(IntPtr user, IntPtr scheme, IntPtr sub, IntPtr setting, out uint val);
        [DllImport("powrprof.dll")] public static extern uint PowerWriteACValueIndex(IntPtr user, IntPtr scheme, IntPtr sub, IntPtr setting, uint val);
        [DllImport("powrprof.dll")] public static extern uint PowerWriteDCValueIndex(IntPtr user, IntPtr scheme, IntPtr sub, IntPtr setting, uint val);
        [DllImport("powrprof.dll")] public static extern uint PowerSetActiveScheme(IntPtr user, IntPtr scheme);
        [DllImport("kernel32.dll")] public static extern IntPtr LocalFree(IntPtr h);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion; public short dmDriverVersion; public short dmSize; public short dmDriverExtra;
            public int dmFields; public int dmPositionX; public int dmPositionY; public int dmDisplayOrientation; public int dmDisplayFixedOutput;
            public short dmColor; public short dmDuplex; public short dmYResolution; public short dmTTOption; public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels; public int dmBitsPerPel; public int dmPelsWidth; public int dmPelsHeight; public int dmDisplayFlags; public int dmDisplayFrequency;
            public int dmICMMethod; public int dmICMIntent; public int dmMediaType; public int dmDitherType; public int dmReserved1; public int dmReserved2; public int dmPanningWidth; public int dmPanningHeight;
        }
        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        public static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);
        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        public static extern int ChangeDisplaySettings(ref DEVMODE devMode, int flags);
        [StructLayout(LayoutKind.Sequential)]
        public struct PDH_VAL { public uint CStatus; public uint pad; public double d; }
        [StructLayout(LayoutKind.Sequential)]
        public struct PDH_ITEM { public IntPtr szName; public PDH_VAL val; }
        public static readonly int PDH_ITEM_SIZE = Marshal.SizeOf(typeof(PDH_ITEM));
        public static readonly int MEMSTATUS_SIZE = Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern uint PdhOpenQuery(string src, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")] public static extern uint PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")] public static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint fmt, out uint type, out PDH_VAL val);
        [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")] public static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint fmt, out uint size, out uint count, IntPtr buf);
        [DllImport("pdh.dll")] public static extern uint PdhCloseQuery(IntPtr query);
    }
    static class C
    {
        public static readonly Color Bg = Color.FromArgb(14, 17, 23);
        public static readonly Color Card = Color.FromArgb(22, 27, 36);
        public static readonly Color CardHover = Color.FromArgb(30, 38, 52);
        public static readonly Color Border = Color.FromArgb(35, 44, 58);
        public static readonly Color BorderLight = Color.FromArgb(54, 70, 92);
        public static readonly Color Text = Color.FromArgb(230, 236, 245);
        public static readonly Color TextSoft = Color.FromArgb(196, 206, 220);
        public static readonly Color TextDim = Color.FromArgb(124, 137, 157);
        public static readonly Color Track = Color.FromArgb(33, 41, 55);
        public static readonly Color Blue = Color.FromArgb(76, 154, 255);
        public static readonly Color Green = Color.FromArgb(53, 208, 165);
        public static readonly Color Orange = Color.FromArgb(255, 122, 69);
        public static readonly Color Violet = Color.FromArgb(155, 140, 255);
        public static readonly Color Pink = Color.FromArgb(244, 114, 182);
        public static readonly Color Cyan = Color.FromArgb(34, 211, 238);
        public static readonly Color Red = Color.FromArgb(255, 92, 92);
        public static readonly Color Amber = Color.FromArgb(255, 180, 84);
    }
    static class L
    {
        public static bool En = false;
        public static string T(string zh, string en) { return En ? en : zh; }
        public static string ModeName(int i)
        {
            return i == 0 ? T("性能模式", "Performance") : (i == 1 ? T("平衡模式", "Balanced") : T("节能模式", "Power Saver"));
        }
    }
    class PdhSet : IDisposable
    {
        IntPtr _q;
        readonly Dictionary<string, IntPtr> _c = new Dictionary<string, IntPtr>();
        public string LastError = "";
        public PdhSet()
        {
            IntPtr q;
            uint r = Native.PdhOpenQuery(null, IntPtr.Zero, out q);
            if (r == 0) _q = q; else LastError = "PdhOpenQuery=" + r;
        }
        public bool Ok { get { return _q != IntPtr.Zero; } }
        public void Add(string key, string path)
        {
            if (_q == IntPtr.Zero) return;
            IntPtr c;
            uint r = Native.PdhAddEnglishCounter(_q, path, IntPtr.Zero, out c);
            if (r == 0) _c[key] = c; else LastError = "Add " + path + "=" + r;
        }
        public bool Collect()
        {
            if (_q == IntPtr.Zero) return false;
            uint r = Native.PdhCollectQueryData(_q);
            if (r != 0) { LastError = "Collect=" + r; return false; }
            return true;
        }
        public bool Get(string key, out double v)
        {
            v = 0; IntPtr c;
            if (!_c.TryGetValue(key, out c)) return false;
            Native.PDH_VAL val; uint t;
            if (Native.PdhGetFormattedCounterValue(c, 0x200, out t, out val) != 0) return false;
            if (val.CStatus != 0 && val.CStatus != 1) return false;
            v = val.d; return true;
        }
        public bool GetNamed(string key, Dictionary<string, double> into)
        {
            IntPtr c;
            if (!_c.TryGetValue(key, out c)) return false;
            uint size = 0, count = 0;
            uint r = Native.PdhGetFormattedCounterArray(c, 0x200, out size, out count, IntPtr.Zero);
            if (r != 0x800007D2 || size == 0 || count == 0) return false;
            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                r = Native.PdhGetFormattedCounterArray(c, 0x200, out size, out count, buf);
                if (r != 0) return false;
                for (int i = 0; i < count; i++)
                {
                    Native.PDH_ITEM it = (Native.PDH_ITEM)Marshal.PtrToStructure(new IntPtr(buf.ToInt64() + i * Native.PDH_ITEM_SIZE), typeof(Native.PDH_ITEM));
                    if (it.val.CStatus != 0 && it.val.CStatus != 1) continue;
                    string nm = Marshal.PtrToStringUni(it.szName);
                    if (!string.IsNullOrEmpty(nm)) into[nm] = it.val.d;
                }
                return true;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        public double[] GetArray(string key)
        {
            IntPtr c;
            if (!_c.TryGetValue(key, out c)) return new double[0];
            uint size = 0, count = 0;
            uint r = Native.PdhGetFormattedCounterArray(c, 0x200, out size, out count, IntPtr.Zero);
            if (r != 0x800007D2 || size == 0 || count == 0) return new double[0];
            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                r = Native.PdhGetFormattedCounterArray(c, 0x200, out size, out count, buf);
                if (r != 0) return new double[0];
                double[] arr = new double[count];
                for (int i = 0; i < count; i++)
                {
                    Native.PDH_ITEM it = (Native.PDH_ITEM)Marshal.PtrToStructure(new IntPtr(buf.ToInt64() + i * Native.PDH_ITEM_SIZE), typeof(Native.PDH_ITEM));
                    arr[i] = (it.val.CStatus == 0 || it.val.CStatus == 1) ? it.val.d : -1;
                }
                return arr;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        public void Dispose() { if (_q != IntPtr.Zero) { Native.PdhCloseQuery(_q); _q = IntPtr.Zero; } }
    }
    class ProcInfo { public string Name; public double CpuPct; public double MemMB; public List<int> Pids = new List<int>(); }
    class Metrics
    {
        public double CpuPct, FreqMHz, TempC, MemPct, MemUsedGB, MemTotalGB, GpuPct, DiskPct, NetDownKB, NetUpKB;
        public int BatPct; public bool OnAc; public int BatSec = -1; public bool BatCharging;
        public bool HasTemp, HasGpu;
        public int FanRpmReal = -1;
        public string FanRpmSource = "";
        public List<ProcInfo> Top = new List<ProcInfo>();
    }
    class ModeDef
    {
        public string Icon, Warn;
        public int Min, Max, Boost, Cool;
        public string Overlay;
        public Color Accent;
        public string Name { get { return L.ModeName(Idx); } }
        public int Idx;
        public string LineA { get { return L.T("最小 ", "Min ") + Min + "%  ·  " + L.T("最大 ", "Max ") + Max + "%"; } }
        public string LineB { get { return L.T("加速 ", "Boost ") + BoostName(Boost) + "  ·  " + L.T("散热 ", "Cool ") + CoolName(Cool); } }
        public static string BoostName(int b)
        {
            switch (b)
            {
                case 0: return L.T("关闭", "Off");
                case 1: return L.T("启用", "On");
                case 2: return L.T("激进", "Aggressive");
                case 3: return L.T("高效启用", "Efficient On");
                case 4: return L.T("高效激进", "Efficient Aggressive");
                default: return L.T("默认", "Default");
            }
        }
        public static string CoolName(int c) { return c == 0 ? L.T("被动", "Passive") : (c == 1 ? L.T("主动", "Active") : L.T("默认", "Default")); }
    }
    class SysInfo
    {
        public string Model = "", Cpu = "", Gpu = "", Screen = "", BatteryCap = "";
        public int Cores, Threads;
        public double RamGB, MaxClockMHz = 3000;
        public bool HasBattery;
        public int BatteryHealth = -1;
        public bool HasBrightness;
        public static SysInfo Load()
        {
            SysInfo s = new SysInfo();
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (k != null)
                    {
                        object n = k.GetValue("ProcessorNameString");
                        if (n != null) s.Cpu = n.ToString().Trim();
                        object mc = k.GetValue("~MHz");
                        if (mc != null) { try { double mv = Convert.ToDouble(mc); if (mv > 0) s.MaxClockMHz = mv; } catch { } }
                    }
                }
            }
            catch { }
            s.Threads = Environment.ProcessorCount;
            s.Cores = s.Threads;
            try
            {
                string cores = Wmi("root\\cimv2", "SELECT NumberOfCores FROM Win32_Processor", "NumberOfCores");
                int c0; if (int.TryParse(cores, out c0) && c0 > 0) s.Cores = c0;
                string mx = Wmi("root\\cimv2", "SELECT MaxClockSpeed FROM Win32_Processor", "MaxClockSpeed");
                double m0; if (double.TryParse(mx, out m0) && m0 > 0) s.MaxClockMHz = m0;
            }
            catch { }
            try
            {
                string fam = Wmi("root\\cimv2", "SELECT Model,SystemFamily FROM Win32_ComputerSystem", "SystemFamily").Trim();
                string mod = Wmi("root\\cimv2", "SELECT Model,SystemFamily FROM Win32_ComputerSystem", "Model").Trim();
                if (string.IsNullOrEmpty(mod)) mod = fam;
                if (string.IsNullOrEmpty(fam) || string.Equals(fam, mod, StringComparison.OrdinalIgnoreCase)) s.Model = mod;
                else s.Model = fam + " · " + mod;
            }
            catch { }
            try
            {
                List<string> gpus = new List<string>();
                Rectangle pb = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                string refresh = "";
                using (ManagementObjectSearcher se = new ManagementObjectSearcher("root\\cimv2", "SELECT Name,CurrentHorizontalResolution,CurrentVerticalResolution,CurrentRefreshRate FROM Win32_VideoController"))
                {
                    foreach (ManagementObject o in se.Get())
                    {
                        string nm = o["Name"] == null ? "" : o["Name"].ToString();
                        if (nm.Contains("Idd") || nm.Contains("Virtual") || nm.Contains("Oray") || nm.Contains("Basic")
                            || nm.Contains("Remote") || nm.Contains("Parsec") || nm.Contains("Indirect") || nm.Contains("Meta")) continue;
                        if (!gpus.Contains(nm)) gpus.Add(nm);
                        object w = o["CurrentHorizontalResolution"]; object h = o["CurrentVerticalResolution"]; object rr = o["CurrentRefreshRate"];
                        if (w != null && h != null && rr != null && refresh == "" && s.Screen == "")
                        {
                            int wi, hi, ri;
                            if (int.TryParse(w.ToString(), out wi) && int.TryParse(h.ToString(), out hi) && int.TryParse(rr.ToString(), out ri)
                                && wi == pb.Width && hi == pb.Height && ri > 0) refresh = " @ " + ri + "Hz";
                        }
                    }
                }
                s.Gpu = gpus.Count > 0 ? string.Join(" / ", gpus.ToArray()) : L.T("未识别", "Unknown");
                s.Screen = pb.Width + "×" + pb.Height + refresh;
                int mc = System.Windows.Forms.Screen.AllScreens.Length;
                if (mc > 1) s.Screen += " · " + mc + L.T(" 屏", " displays");
            }
            catch { }
            try
            {
                string bn = Wmi("root\\cimv2", "SELECT Name FROM Win32_Battery", "Name");
                s.HasBattery = !string.IsNullOrEmpty(bn);
            }
            catch { }
            try
            {
                string fc = Wmi("root\\wmi", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity", "FullChargedCapacity");
                string dc = Wmi("root\\wmi", "SELECT DesignedCapacity FROM BatteryStaticData", "DesignedCapacity");
                double f0, d0;
                if (double.TryParse(fc, NumberStyles.Float, CultureInfo.InvariantCulture, out f0) && f0 > 0)
                {
                    s.BatteryCap = (f0 / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "Wh";
                    if (double.TryParse(dc, NumberStyles.Float, CultureInfo.InvariantCulture, out d0) && d0 > 0)
                        s.BatteryHealth = (int)Math.Round(f0 / d0 * 100.0);
                }
            }
            catch { }
            s.HasBrightness = Brightness.Supported();
            try
            {
                Native.MEMORYSTATUSEX ms = new Native.MEMORYSTATUSEX();
                ms.dwLength = (uint)Native.MEMSTATUS_SIZE;
                if (Native.GlobalMemoryStatusEx(ref ms)) s.RamGB = ms.ullTotalPhys / 1073741824.0;
            }
            catch { }
            if (string.IsNullOrEmpty(s.Screen))
            {
                Rectangle b = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                s.Screen = b.Width + "×" + b.Height;
            }
            string cpu = s.Cpu;
            int wIdx = cpu.IndexOf(" w/", StringComparison.OrdinalIgnoreCase);
            if (wIdx > 0) cpu = cpu.Substring(0, wIdx);
            cpu = cpu.Replace("AMD ", "").Replace("Intel(R) ", "").Replace("Intel ", "").Replace("(R)", "").Replace("(TM)", "")
                     .Replace("CPU ", "").Replace("Processor", "").Trim();
            cpu = Regex.Replace(cpu, @"\s{2,}", " ");
            s.Cpu = cpu;
            return s;
        }
        static string Wmi(string ns, string query, string prop)
        {
            try
            {
                using (ManagementObjectSearcher se = new ManagementObjectSearcher(ns, query))
                {
                    foreach (ManagementObject o in se.Get())
                    {
                        object v = o[prop];
                        if (v != null) return v.ToString();
                    }
                }
            }
            catch { }
            return "";
        }
    }
    static class Brightness
    {
        static bool? _supported;
        public static bool Supported()
        {
            if (_supported.HasValue) return _supported.Value;
            try
            {
                using (ManagementObjectSearcher se = new ManagementObjectSearcher("root\\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                {
                    foreach (ManagementObject o in se.Get()) { _supported = true; return true; }
                }
            }
            catch { }
            _supported = false; return false;
        }
        public static int Get()
        {
            try
            {
                using (ManagementObjectSearcher se = new ManagementObjectSearcher("root\\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                {
                    foreach (ManagementObject o in se.Get())
                    {
                        object v = o["CurrentBrightness"];
                        if (v != null) return Convert.ToInt32(v);
                    }
                }
            }
            catch { }
            return -1;
        }
        public static bool Set(int value)
        {
            if (value < 0) value = 0; if (value > 100) value = 100;
            try
            {
                using (ManagementObjectSearcher se = new ManagementObjectSearcher("root\\wmi", "SELECT InstanceName FROM WmiMonitorBrightness"))
                {
                    bool any = false;
                    foreach (ManagementObject o in se.Get())
                    {
                        using (ManagementObject m = new ManagementObject("root\\wmi", "WmiMonitorBrightnessMethods.InstanceName='" + o["InstanceName"] + "'", null))
                        {
                            m.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)value });
                            any = true;
                        }
                    }
                    return any;
                }
            }
            catch { return false; }
        }
    }
    static class RefreshRate
    {
        public static int Current()
        {
            Native.DEVMODE dm = new Native.DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(Native.DEVMODE));
            if (!Native.EnumDisplaySettings(null, -1, ref dm)) return 0;
            return dm.dmDisplayFrequency;
        }
        public static List<int> Available()
        {
            List<int> l = new List<int>();
            Native.DEVMODE cur = new Native.DEVMODE();
            cur.dmSize = (short)Marshal.SizeOf(typeof(Native.DEVMODE));
            if (!Native.EnumDisplaySettings(null, -1, ref cur)) return l;
            for (int i = 0; ; i++)
            {
                Native.DEVMODE dm = new Native.DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(Native.DEVMODE));
                if (!Native.EnumDisplaySettings(null, i, ref dm)) break;
                if (dm.dmPelsWidth == cur.dmPelsWidth && dm.dmPelsHeight == cur.dmPelsHeight && dm.dmBitsPerPel == cur.dmBitsPerPel
                    && dm.dmDisplayFrequency > 1 && !l.Contains(dm.dmDisplayFrequency)) l.Add(dm.dmDisplayFrequency);
            }
            l.Sort();
            return l;
        }
        public static int Set(int hz)
        {
            Native.DEVMODE dm = new Native.DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(Native.DEVMODE));
            if (!Native.EnumDisplaySettings(null, -1, ref dm)) return -1;
            dm.dmDisplayFrequency = hz;
            dm.dmFields = 0x80000 | 0x100000 | 0x400000;
            return Native.ChangeDisplaySettings(ref dm, 0);
        }
    }
    class PowerManager
    {
        public const string SubProc = "54533251-82be-4824-96c1-47b60b740d00";
        public const string GuidMin = "893dee8e-2bef-41e0-89c6-b55d0929964c";
        public const string GuidMax = "bc5038f7-23e0-4960-96da-33abaf5935ec";
        public const string GuidBoost = "be337238-0d82-4146-a960-4f3749d470c7";
        public const string GuidCool = "94d3a615-a899-4ac5-ae2e-e4d8f634367f";
        public const string OverlayPerf = "ded574b5-45a0-4f42-8737-46345c09c238";
        public const string OverlaySave = "961cc777-2547-4f9d-8174-7d86181b8a7a";
        public const string RegPower = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
        public string ActiveScheme = "";
        public int Min = -1, Max = -1, Boost = -1, Cool = -1;
        public int MinDc = -1, MaxDc = -1, BoostDc = -1, CoolDc = -1;
        public string Overlay = "";
        public bool OverlayApplied = true;
        public bool CoolSupported = true;
        public string LastError = "";
        static readonly IntPtr PtrSub = G(SubProc);
        static readonly IntPtr PtrMin = G(GuidMin);
        static readonly IntPtr PtrMax = G(GuidMax);
        static readonly IntPtr PtrBoost = G(GuidBoost);
        static readonly IntPtr PtrCool = G(GuidCool);
        static IntPtr G(string s)
        {
            byte[] b = Guid.Parse(s).ToByteArray();
            IntPtr h = Marshal.AllocHGlobal(16);
            Marshal.Copy(b, 0, h, 16);
            return h;
        }
        static int Read(IntPtr sch, IntPtr set, bool dc)
        {
            uint v;
            uint r = dc ? Native.PowerReadDCValueIndex(IntPtr.Zero, sch, PtrSub, set, out v) : Native.PowerReadACValueIndex(IntPtr.Zero, sch, PtrSub, set, out v);
            return r == 0 ? (int)v : -1;
        }
        int ReadReg(string settingGuid, string valueName)
        {
            try
            {
                string path = RegPower + @"\" + ActiveScheme + @"\" + SubProc + @"\" + settingGuid;
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(path))
                {
                    if (k == null) return -1;
                    object v = k.GetValue(valueName);
                    if (v == null) return -1;
                    return Convert.ToInt32(v);
                }
            }
            catch { return -1; }
        }
        public void Refresh()
        {
            IntPtr sch = IntPtr.Zero;
            if (Native.PowerGetActiveScheme(IntPtr.Zero, out sch) == 0 && sch != IntPtr.Zero)
            {
                byte[] gb = new byte[16]; Marshal.Copy(sch, gb, 0, 16);
                ActiveScheme = new Guid(gb).ToString();
                try
                {
                    Min = Read(sch, PtrMin, false); Max = Read(sch, PtrMax, false);
                    Boost = Read(sch, PtrBoost, false); Cool = Read(sch, PtrCool, false);
                    MinDc = Read(sch, PtrMin, true); MaxDc = Read(sch, PtrMax, true);
                    BoostDc = Read(sch, PtrBoost, true); CoolDc = Read(sch, PtrCool, true);
                }
                finally { Native.LocalFree(sch); }
            }
            if (Min < 0) Min = ReadReg(GuidMin, "ACSettingIndex");
            if (Max < 0) Max = ReadReg(GuidMax, "ACSettingIndex");
            if (Boost < 0) Boost = ReadReg(GuidBoost, "ACSettingIndex");
            if (Cool < 0) Cool = ReadReg(GuidCool, "ACSettingIndex");
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(RegPower))
                {
                    if (k != null)
                    {
                        object ov = k.GetValue("ActiveOverlayScheme");
                        Overlay = ov == null ? "" : ov.ToString();
                    }
                }
            }
            catch { }
        }
        public string Apply(ModeDef m)
        {
            LastError = "";
            IntPtr sch = IntPtr.Zero;
            uint r = Native.PowerGetActiveScheme(IntPtr.Zero, out sch);
            if (r != 0 || sch == IntPtr.Zero) { LastError = "PowerGetActiveScheme=" + r; return LastError; }
            try
            {
                uint w = 0, wc = 0;
                w |= Native.PowerWriteACValueIndex(IntPtr.Zero, sch, PtrSub, PtrMin, (uint)m.Min);
                w |= Native.PowerWriteDCValueIndex(IntPtr.Zero, sch, PtrSub, PtrMin, (uint)m.Min);
                w |= Native.PowerWriteACValueIndex(IntPtr.Zero, sch, PtrSub, PtrMax, (uint)m.Max);
                w |= Native.PowerWriteDCValueIndex(IntPtr.Zero, sch, PtrSub, PtrMax, (uint)m.Max);
                w |= Native.PowerWriteACValueIndex(IntPtr.Zero, sch, PtrSub, PtrBoost, (uint)m.Boost);
                w |= Native.PowerWriteDCValueIndex(IntPtr.Zero, sch, PtrSub, PtrBoost, (uint)m.Boost);
                wc |= Native.PowerWriteACValueIndex(IntPtr.Zero, sch, PtrSub, PtrCool, (uint)m.Cool);
                wc |= Native.PowerWriteDCValueIndex(IntPtr.Zero, sch, PtrSub, PtrCool, (uint)m.Cool);
                if (wc != 0) CoolSupported = false;
                uint a = Native.PowerSetActiveScheme(IntPtr.Zero, sch);
                if (w != 0 || a != 0) { LastError = "PowerWrite=" + w + " PowerSetActiveScheme=" + a; }
            }
            finally { Native.LocalFree(sch); }
            bool overlayOk = true;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(RegPower, true))
                {
                    if (k == null) overlayOk = false;
                    else
                    {
                        if (string.IsNullOrEmpty(m.Overlay)) k.DeleteValue("ActiveOverlayScheme", false);
                        else k.SetValue("ActiveOverlayScheme", m.Overlay, RegistryValueKind.String);
                    }
                }
            }
            catch { overlayOk = false; }
            OverlayApplied = overlayOk;
            Refresh();
            return LastError;
        }
    }
    static class FanReader
    {
        public const string SrcLibre = "LibreHardwareMonitor";
        public const string SrcOhm = "OpenHardwareMonitor";
        public const string SrcWmiFan = "Win32_Fan";
        public static string Detect()
        {
            if (ReadFromNs("root\\LibreHardwareMonitor", "SELECT Value FROM Sensor WHERE SensorType='Fan'") > 0) return SrcLibre;
            if (ReadFromNs("root\\OpenHardwareMonitor", "SELECT Value FROM Sensor WHERE SensorType='Fan'") > 0) return SrcOhm;
            if (ReadWin32Fan() > 0) return SrcWmiFan;
            return "";
        }
        public static int Read(string src)
        {
            if (string.IsNullOrEmpty(src)) return -1;
            if (src == SrcLibre) return ReadFromNs("root\\LibreHardwareMonitor", "SELECT Value FROM Sensor WHERE SensorType='Fan'");
            if (src == SrcOhm) return ReadFromNs("root\\OpenHardwareMonitor", "SELECT Value FROM Sensor WHERE SensorType='Fan'");
            if (src == SrcWmiFan) return ReadWin32Fan();
            return -1;
        }
        static readonly Dictionary<string, ManagementScope> _scopes = new Dictionary<string, ManagementScope>();
        static int ReadFromNs(string ns, string query)
        {
            try
            {
                ManagementScope scope;
                if (!_scopes.TryGetValue(ns, out scope) || scope == null)
                {
                    scope = new ManagementScope("\\\\.\\" + ns);
                    scope.Connect();
                    _scopes[ns] = scope;
                }
                using (ManagementObjectSearcher se = new ManagementObjectSearcher(scope, new ObjectQuery(query)))
                {
                    int best = 0;
                    foreach (ManagementObject o in se.Get())
                    {
                        object v = o["Value"];
                        if (v == null) continue;
                        double d;
                        if (!double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) continue;
                        if (d > 0 && (best == 0 || d > best)) best = (int)Math.Round(d);
                    }
                    return best > 0 ? best : -1;
                }
            }
            catch { return -1; }
        }
        static int ReadWin32Fan()
        {
            try
            {
                using (ManagementObjectSearcher se = new ManagementObjectSearcher("root\\cimv2", "SELECT CurrentReading FROM Win32_Fan"))
                {
                    int best = 0;
                    foreach (ManagementObject o in se.Get())
                    {
                        object v = o["CurrentReading"];
                        if (v == null) continue;
                        double d = Convert.ToDouble(v);
                        if (d > 0 && d < 30000 && (best == 0 || d > best)) best = (int)Math.Round(d);
                    }
                    return best > 0 ? best : -1;
                }
            }
            catch { return -1; }
        }
    }
    class Monitor
    {
        public const int HistLen = 300;
        public static volatile Metrics Current = new Metrics();
        public static readonly double[] HCpu = new double[HistLen], HTemp = new double[HistLen], HMem = new double[HistLen], HFan = new double[HistLen], HGpu = new double[HistLen], HDisk = new double[HistLen];
        public static int HCount;
        public static DateTime HLast;
        public static string LastError = "";
        readonly PdhSet _pdhp = new PdhSet();
        readonly PdhSet _pdh = new PdhSet();
        Thread _th; volatile bool _stop;
        NetworkInterface[] _nics = new NetworkInterface[0];
        long _lastRx, _lastTx; DateTime _lastNet = DateTime.MinValue;
        List<ProcInfo> _top = new List<ProcInfo>();
        int _tick;
        string _fanSrc = "";
        int _realRpm = -1;
        int _fanRound;
        static readonly Regex InstSuffix = new Regex(@"#\d+$", RegexOptions.Compiled);
        public string InitError { get { return _pdh.LastError + (_pdh.LastError != "" && _pdhp.LastError != "" ? "; " : "") + _pdhp.LastError; } }
        public Monitor()
        {
            _pdh.Add("cpu", @"\Processor(_Total)\% Processor Time");
            _pdh.Add("freq", @"\Processor Information(_Total)\Processor Frequency");
            _pdh.Add("disk", @"\PhysicalDisk(_Total)\% Disk Time");
            _pdh.Add("temp", @"\Thermal Zone Information(*)\Temperature");
            _pdh.Add("gpu", @"\GPU Engine(*)\Utilization Percentage");
            _pdhp.Add("pcpu", @"\Process(*)\% Processor Time");
            _pdhp.Add("pmem", @"\Process(*)\Working Set");
            _pdhp.Add("ppid", @"\Process(*)\ID Process");
        }
        public void Start()
        {
            try
            {
                List<NetworkInterface> l = new List<NetworkInterface>();
                foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up) continue;
                    if (n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    l.Add(n);
                }
                _nics = l.ToArray();
            }
            catch { }
            ThreadPool.QueueUserWorkItem(delegate { try { _fanSrc = FanReader.Detect(); } catch { _fanSrc = ""; } });
            _pdh.Collect(); _pdhp.Collect();
            _th = new Thread(Loop);
            _th.IsBackground = true;
            _th.Priority = ThreadPriority.BelowNormal;
            _th.Start();
        }
        public void Stop() { _stop = true; }
        void Loop()
        {
            while (!_stop)
            {
                Thread.Sleep(1000);
                try { Sample(); _tick++; if (_tick % 3 == 0) SampleProcs(); }
                catch (Exception ex) { LastError = ex.GetType().Name + ": " + ex.Message; }
            }
        }
        static double Clamp(double v, double a, double b) { return v < a ? a : (v > b ? b : v); }
        static double TempToC(double raw)
        {
            if (raw <= 0 || double.IsNaN(raw) || double.IsInfinity(raw)) return double.NaN;
            double c;
            if (raw > 2000) c = raw / 10.0 - 273.15;
            else if (raw > 1000) c = raw / 10.0;
            else if (raw > 100) c = raw - 273.15;
            else c = raw;
            if (c < -20 || c > 150) return double.NaN;
            return c;
        }
        void Sample()
        {
            if (!_pdh.Collect()) { if (_pdh.LastError != "") LastError = _pdh.LastError; }
            Metrics m = new Metrics();
            double v;
            if (_pdh.Get("cpu", out v)) m.CpuPct = Clamp(v, 0, 100);
            if (_pdh.Get("freq", out v)) m.FreqMHz = v;
            if (_pdh.Get("disk", out v)) m.DiskPct = Clamp(v, 0, 100);
            double[] ta = _pdh.GetArray("temp");
            double mx = double.MinValue;
            foreach (double t in ta) if (t > mx) mx = t;
            double tc = TempToC(mx);
            if (!double.IsNaN(tc)) { m.TempC = tc; m.HasTemp = true; }
            double[] ga = _pdh.GetArray("gpu");
            if (ga.Length > 0)
            {
                double gmax = 0;
                foreach (double g0 in ga) if (g0 > gmax) gmax = g0;
                m.GpuPct = Clamp(gmax, 0, 100); m.HasGpu = true;
            }
            try
            {
                Native.MEMORYSTATUSEX ms = new Native.MEMORYSTATUSEX();
                ms.dwLength = (uint)Native.MEMSTATUS_SIZE;
                if (Native.GlobalMemoryStatusEx(ref ms))
                {
                    m.MemTotalGB = ms.ullTotalPhys / 1073741824.0;
                    m.MemUsedGB = (ms.ullTotalPhys - ms.ullAvailPhys) / 1073741824.0;
                    m.MemPct = ms.dwMemoryLoad;
                }
            }
            catch { }
            try
            {
                Native.SYSTEM_POWER_STATUS sp;
                if (Native.GetSystemPowerStatus(out sp))
                {
                    m.OnAc = sp.ACLineStatus == 1 || sp.BatteryFlag == 128;
                    m.BatPct = sp.BatteryLifePercent == 255 ? -1 : sp.BatteryLifePercent;
                    m.BatCharging = (sp.BatteryFlag & 8) != 0;
                    m.BatSec = sp.BatteryLifeTime > 0 && sp.BatteryLifeTime != -1 ? sp.BatteryLifeTime : -1;
                }
            }
            catch { }
            try
            {
                long rx = 0, tx = 0;
                foreach (NetworkInterface n in _nics)
                {
                    try { IPInterfaceStatistics st = n.GetIPStatistics(); rx += st.BytesReceived; tx += st.BytesSent; } catch { }
                }
                DateTime now = DateTime.UtcNow;
                if (_lastNet != DateTime.MinValue)
                {
                    double dt = (now - _lastNet).TotalSeconds;
                    if (dt > 0.2)
                    {
                        m.NetDownKB = Math.Max(0, (rx - _lastRx) / dt / 1024.0);
                        m.NetUpKB = Math.Max(0, (tx - _lastTx) / dt / 1024.0);
                    }
                }
                _lastRx = rx; _lastTx = tx; _lastNet = now;
            }
            catch { }
            m.FanRpmReal = _realRpm;
            m.FanRpmSource = _fanSrc;
            m.Top = _top;
            PushHistory(m);
            Current = m;
        }
        static void PushHistory(Metrics m)
        {
            lock (HCpu)
            {
                Array.Copy(HCpu, 1, HCpu, 0, HistLen - 1); HCpu[HistLen - 1] = m.CpuPct;
                Array.Copy(HTemp, 1, HTemp, 0, HistLen - 1); HTemp[HistLen - 1] = m.HasTemp ? m.TempC : 0;
                Array.Copy(HMem, 1, HMem, 0, HistLen - 1); HMem[HistLen - 1] = m.MemPct;
                Array.Copy(HFan, 1, HFan, 0, HistLen - 1); HFan[HistLen - 1] = m.FanRpmReal > 0 ? m.FanRpmReal : -1;
                Array.Copy(HGpu, 1, HGpu, 0, HistLen - 1); HGpu[HistLen - 1] = m.HasGpu ? m.GpuPct : 0;
                Array.Copy(HDisk, 1, HDisk, 0, HistLen - 1); HDisk[HistLen - 1] = m.DiskPct;
                if (HCount < HistLen) HCount++;
                HLast = DateTime.Now;
            }
        }
        void SampleProcs()
        {
            if (!_pdhp.Collect()) return;
            Dictionary<string, double> cpu = new Dictionary<string, double>(256), mem = new Dictionary<string, double>(256), pid = new Dictionary<string, double>(256);
            if (!_pdhp.GetNamed("pcpu", cpu)) return;
            _pdhp.GetNamed("pmem", mem); _pdhp.GetNamed("ppid", pid);
            Dictionary<string, ProcInfo> agg = new Dictionary<string, ProcInfo>(128);
            int cores = Environment.ProcessorCount;
            foreach (KeyValuePair<string, double> kv in cpu)
            {
                string inst = kv.Key;
                if (inst == "_Total" || inst == "Idle") continue;
                string name = InstSuffix.Replace(inst, "");
                ProcInfo p;
                if (!agg.TryGetValue(name, out p)) { p = new ProcInfo { Name = name }; agg[name] = p; }
                p.CpuPct += Clamp(kv.Value / cores, 0, 100);
                double mv;
                if (mem.TryGetValue(inst, out mv)) p.MemMB += mv / 1048576.0;
                double pv;
                if (pid.TryGetValue(inst, out pv) && pv > 0) p.Pids.Add((int)pv);
            }
            List<ProcInfo> top = new List<ProcInfo>();
            foreach (ProcInfo p in agg.Values.OrderByDescending(x => x.CpuPct).ThenByDescending(x => x.MemMB).Take(5)) top.Add(p);
            _top = top;
            if (!string.IsNullOrEmpty(_fanSrc))
            {
                _fanRound++;
                if ((_fanRound & 1) == 1) { try { _realRpm = FanReader.Read(_fanSrc); } catch { _realRpm = -1; } }
            }
        }
    }
    static class FanModel
    {
        public static double TargetDuty(double tempC, bool hasTemp, double cpuPct, int cooling, int modeIdx)
        {
            double d;
            if (hasTemp) d = (tempC - 42.0) / (88.0 - 42.0) * 100.0;
            else d = cpuPct * 0.6;
            if (cooling == 1) d += 8;
            if (modeIdx == 0) d += 12; else if (modeIdx == 2) d -= 8;
            return Math.Max(0, Math.Min(100, d));
        }
        public static int Rpm(double duty) { return (int)Math.Round(1500 + duty / 100.0 * 3300); }
        public static double RpmToDuty(int rpm) { return Math.Max(0, Math.Min(100, (rpm - 1000) / 3500.0 * 100.0)); }
        public static string StateName(double duty)
        {
            if (duty < 12) return L.T("停转 / 怠速", "Stopped / Idle");
            if (duty < 35) return L.T("低速静音", "Low & Quiet");
            if (duty < 60) return L.T("中速运行", "Mid Speed");
            if (duty < 80) return L.T("高速运行", "High Speed");
            return L.T("全速运转", "Full Speed");
        }
        public static Color StateColor(double duty)
        {
            if (duty < 12) return C.TextDim;
            if (duty < 35) return C.Green;
            if (duty < 60) return C.Blue;
            if (duty < 80) return C.Amber;
            return C.Orange;
        }
    }
    static class Settings
    {
        public const string Key = @"Software\PowerPilot";
        public static int GetInt(string n, int def)
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key)) { if (k != null) { object v = k.GetValue(n); if (v != null) return Convert.ToInt32(v); } } } catch { }
            return def;
        }
        public static void SetInt(string n, int v) { try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(n, v, RegistryValueKind.DWord); } catch { } }
        public static string GetStr(string n, string def)
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key)) { if (k != null) { object v = k.GetValue(n); if (v != null) return v.ToString(); } } } catch { }
            return def;
        }
        public static void SetStr(string n, string v) { try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(n, v, RegistryValueKind.String); } catch { } }
        public static bool AutoStart
        {
            get
            {
                try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) { return k != null && k.GetValue("PowerPilot") != null; } }
                catch { return false; }
            }
            set
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    {
                        if (value) k.SetValue("PowerPilot", "\"" + Application.ExecutablePath + "\" --minimized", RegistryValueKind.String);
                        else k.DeleteValue("PowerPilot", false);
                    }
                }
                catch { }
            }
        }
    }
    class FanWheel : Control
    {
        public double Duty = 30;
        double _angle;
        readonly System.Windows.Forms.Timer _t;
        public FanWheel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(72, 72);
            TabStop = false;
            _t = new System.Windows.Forms.Timer();
            _t.Interval = 150;
            _t.Tick += delegate
            {
                Form pf = Parent as Form;
                if (Duty >= 3 && Visible && pf != null && pf.WindowState != FormWindowState.Minimized)
                {
                    _angle += 1.4 + Duty * 0.11; if (_angle >= 360) _angle -= 360;
                    Invalidate();
                }
                int want = Duty < 3 ? 1000 : (Duty < 35 ? 160 : (Duty < 60 ? 120 : 90));
                if (_t.Interval != want) _t.Interval = want;
            };
            _t.Start();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C.Card);
            float k = Width / 72f;
            g.ScaleTransform(k, k);
            float cx = 36f, cy = 36f, r = 31f;
            Color col = FanModel.StateColor(Duty);
            using (Pen tr = new Pen(C.Track, 4f)) { tr.StartCap = LineCap.Round; tr.EndCap = LineCap.Round; g.DrawEllipse(tr, cx - r, cy - r, r * 2, r * 2); }
            if (Duty > 1)
            {
                float sweep = (float)(Duty / 100.0 * 360.0); if (sweep > 359.5f) sweep = 359.5f;
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddArc(cx - r, cy - r, r * 2, r * 2, -90, sweep);
                    using (Pen fg = new Pen(col, 4f)) { fg.StartCap = LineCap.Round; fg.EndCap = LineCap.Round; g.DrawPath(fg, p); }
                }
            }
            g.TranslateTransform(cx, cy);
            g.RotateTransform((float)_angle);
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(Duty < 5 ? 110 : 235, col)))
            {
                for (int i = 0; i < 4; i++)
                {
                    g.RotateTransform(90f);
                    using (GraphicsPath bp = new GraphicsPath())
                    {
                        bp.AddClosedCurve(new PointF[] { new PointF(0, -3), new PointF(13, -15), new PointF(11, -22), new PointF(3, -19), new PointF(0, -8) });
                        g.FillPath(bb, bp);
                    }
                }
            }
            g.ResetTransform();
            using (SolidBrush hb = new SolidBrush(col)) g.FillEllipse(hb, cx - 5, cy - 5, 10, 10);
            using (SolidBrush hc = new SolidBrush(C.Card)) g.FillEllipse(hc, cx - 2.5f, cy - 2.5f, 5, 5);
        }
        protected override void Dispose(bool disposing) { if (disposing) _t.Dispose(); base.Dispose(disposing); }
    }
    class MainForm : Form
    {
        Monitor _mon;
        SysInfo _sys;
        PowerManager _pm = new PowerManager();
        System.Windows.Forms.Timer _timer;
        ModeDef[] _modes;
        int _activeMode = 1;
        Rectangle[] _modeRects = new Rectangle[3];
        Rectangle[] _togRects = new Rectangle[3];
        Rectangle[] _procRects = new Rectangle[5];
        Rectangle _btnMin, _btnClose, _btnSmart, _btnEdit, _expRect, _rrRect, _brightTrack;
        int _hoverMode = -1, _hoverTog = -1, _hoverProc = -1;
        bool _hoverMin, _hoverClose, _hoverSmart, _hoverEdit, _hoverExp, _hoverRr;
        bool _applying; int _applyingIdx = -1;
        readonly List<string> _logs = new List<string>();
        bool _gameMode = true, _transparency = true, _anim = true;
        bool _smart;
        DateTime _smartHoldUntil = DateTime.MinValue, _smartCooldownUntil = DateTime.MinValue, _hotSince = DateTime.MinValue;
        bool _tempAlerted, _cpuAlerted; DateTime _cpuHotSince = DateTime.MinValue;
        double[] _disp = new double[6];
        bool _dispInit;
        int _brightness = -1; bool _brightDragging;
        string _fam = "Microsoft YaHei UI";
        NotifyIcon _tray; bool _exiting, _trayHintShown, _posDirty;
        const int W = 1040, H = 840;
        Rectangle RFan = new Rectangle(24, 546, 312, 184);
        Rectangle RChart = new Rectangle(360, 244, 656, 172);
        Rectangle RInfo = new Rectangle(360, 426, 322, 250);
        Rectangle RFeat = new Rectangle(694, 426, 322, 250);
        Rectangle RProc = new Rectangle(360, 686, 656, 134);
        FanWheel _fanWheel;
        double _fanDuty = 25;
        float _scale = 1f;
        Font fTitle, fTag, fSection, fCardTitle, fIcon, fCardBody, fCardWarn, fRingVal, fRingCap, fBody, fSmall, fLog, fBadge, fPlc, fProc, fFanState, fFanNote;
        FontFamily _ff;
        readonly Dictionary<int, SolidBrush> _brCache = new Dictionary<int, SolidBrush>();
        readonly Dictionary<long, Pen> _pnCache = new Dictionary<long, Pen>();
        readonly Dictionary<string, GraphicsPath> _pathCache = new Dictionary<string, GraphicsPath>();
        readonly double[] _target = new double[6];
        readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        LinearGradientBrush _gradBrush;
        Bitmap _static;
        readonly int[] _legendW = new int[4];
        SolidBrush Br(Color c)
        {
            int k = c.ToArgb(); SolidBrush b;
            if (!_brCache.TryGetValue(k, out b)) { b = new SolidBrush(c); _brCache[k] = b; }
            return b;
        }
        Pen Pn(Color c, float w)
        {
            long k = ((long)c.ToArgb() << 16) | (long)(w * 10);
            Pen p;
            if (!_pnCache.TryGetValue(k, out p))
            {
                p = new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                _pnCache[k] = p;
            }
            return p;
        }
        GraphicsPath RPath(RectangleF r, float rad)
        {
            string k = r.X + "," + r.Y + "," + r.Width + "," + r.Height + "," + rad;
            GraphicsPath p;
            if (_pathCache.TryGetValue(k, out p)) return p;
            p = Round(r, rad);
            if (_pathCache.Count < 128) _pathCache[k] = p;
            return p;
        }
        Font F(float pt, FontStyle st)
        {
            return new Font(_ff, (float)(pt * 96.0 / 72.0 * _scale), st, GraphicsUnit.Pixel);
        }
        public MainForm(bool startHidden)
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            try
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                float sysDpi = 96f;
                try
                {
                    using (RegistryKey dk = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics"))
                    {
                        if (dk != null)
                        {
                            object v = dk.GetValue("AppliedDPI");
                            float d;
                            if (v != null && float.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d >= 96f && d <= 480f) sysDpi = d;
                        }
                    }
                }
                catch { }
                float want = sysDpi / 96f;
                if (want < 1f) want = 1f; if (want > 2f) want = 2f;
                float sc = want;
                float fit = Math.Min((wa.Width - 16f) / W, (wa.Height - 16f) / H);
                if (fit < sc) sc = fit;
                string env = Environment.GetEnvironmentVariable("POWERPILOT_SCALE");
                float ev;
                if (!string.IsNullOrEmpty(env) && float.TryParse(env, NumberStyles.Float, CultureInfo.InvariantCulture, out ev) && ev >= 0.5f && ev <= 2f) sc = ev;
                if (sc < 0.5f) sc = 0.5f; if (sc > 2f) sc = 2f;
                _scale = sc;
            }
            catch { _scale = 1f; }
            ClientSize = new Size((int)Math.Round(W * _scale), (int)Math.Round(H * _scale));
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Text = "PowerPilot 性能控制台";
            BackColor = C.Bg;
            try { _ff = new FontFamily(_fam); } catch { _ff = new FontFamily("Microsoft YaHei"); }
            L.En = Settings.GetInt("Lang", 0) == 1;
            _smart = Settings.GetInt("Smart", 0) == 1;
            LoadModes();
            int px = Settings.GetInt("WinX", int.MinValue), py = Settings.GetInt("WinY", int.MinValue);
            if (px != int.MinValue && py != int.MinValue)
            {
                Rectangle target = new Rectangle(px, py, Width, Height);
                foreach (Screen sc2 in Screen.AllScreens) if (sc2.WorkingArea.IntersectsWith(target)) { Location = new Point(px, py); break; }
            }
            if (Location.IsEmpty || !IsOnScreen())
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
            }
            for (int i = 0; i < 3; i++) _modeRects[i] = new Rectangle(24, 102 + i * 148, 312, 136);
            _btnSmart = new Rectangle(W - 214, 12, 58, 28);
            _btnEdit = new Rectangle(W - 150, 12, 58, 28);
            _btnMin = new Rectangle(W - 88, 12, 38, 28);
            _btnClose = new Rectangle(W - 46, 12, 38, 28);
            _expRect = new Rectangle(RChart.X + 170, RChart.Y + 7, 58, 24);
            _rrRect = new Rectangle(RFeat.X + 10, RFeat.Y + 136, RFeat.Width - 20, 26);
            _brightTrack = new Rectangle(RFan.X + 92, RFan.Y + 143, 160, 6);
            BuildFonts();
            BuildStatic();
            _fanWheel = new FanWheel();
            _fanWheel.Location = new Point((int)((RFan.X + 14) * _scale), (int)((RFan.Y + 46) * _scale));
            _fanWheel.Size = new Size(Math.Max(24, (int)(72 * _scale)), Math.Max(24, (int)(72 * _scale)));
            Controls.Add(_fanWheel);
            try { using (GraphicsPath p = Round(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), 16f * _scale)) Region = new Region(p); } catch { }
            _pm.Refresh();
            _activeMode = ClassifyMode();
            LoadFeatures();
            _mon = new Monitor();
            _mon.Start();
            ThreadPool.QueueUserWorkItem(delegate
            {
                SysInfo s = SysInfo.Load();
                try { BeginInvoke(new Action(delegate { _sys = s; if (s.HasBrightness) _brightness = Brightness.Get(); BuildStatic(); Invalidate(); })); } catch { }
            });
            BuildTray();
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += delegate { OnTick(); };
            _timer.Start();
            Log(L.T("程序已启动", "Started"));
            if (startHidden) { _trayHintShown = true; HideToTray(false); }
        }
        void BuildFonts()
        {
            fTitle = F(15f, FontStyle.Bold);
            fTag = F(8.5f, FontStyle.Regular);
            fSection = F(9.5f, FontStyle.Bold);
            fCardTitle = F(12.5f, FontStyle.Bold);
            fIcon = F(13f, FontStyle.Bold);
            fCardBody = F(8.5f, FontStyle.Regular);
            fCardWarn = F(8f, FontStyle.Regular);
            fRingVal = F(9.5f, FontStyle.Bold);
            fRingCap = F(8f, FontStyle.Regular);
            fBody = F(9f, FontStyle.Regular);
            fSmall = F(8f, FontStyle.Regular);
            fLog = F(8f, FontStyle.Regular);
            fBadge = F(7.5f, FontStyle.Bold);
            fPlc = F(8.5f, FontStyle.Regular);
            fProc = F(8.5f, FontStyle.Regular);
            fFanState = F(11.5f, FontStyle.Bold);
            fFanNote = F(7.5f, FontStyle.Regular);
        }
        void LoadModes()
        {
            _modes = new ModeDef[3];
            _modes[0] = new ModeDef { Idx = 0, Icon = "性", Warn = L.T("持续高频，风扇会明显变响", "Full speed, fans get loud"), Min = 100, Max = 100, Boost = 2, Cool = 1, Overlay = PowerManager.OverlayPerf, Accent = C.Orange };
            _modes[1] = new ModeDef { Idx = 1, Icon = "平", Warn = L.T("日常推荐", "Recommended"), Min = 5, Max = 100, Boost = 1, Cool = 0, Overlay = "", Accent = C.Blue };
            _modes[2] = new ModeDef { Idx = 2, Icon = "节", Warn = L.T("续航优先，性能受限", "Battery first, limited performance"), Min = 5, Max = 55, Boost = 0, Cool = 0, Overlay = PowerManager.OverlaySave, Accent = C.Green };
            for (int i = 0; i < 3; i++)
            {
                string s = Settings.GetStr("Mode" + i, "");
                if (string.IsNullOrEmpty(s)) continue;
                string[] p = s.Split(',');
                int a, b, c, d;
                if (p.Length == 4 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && int.TryParse(p[2], out c) && int.TryParse(p[3], out d))
                {
                    _modes[i].Min = Math.Max(0, Math.Min(100, a)); _modes[i].Max = Math.Max(5, Math.Min(100, b));
                    _modes[i].Boost = Math.Max(0, Math.Min(4, c)); _modes[i].Cool = Math.Max(0, Math.Min(1, d));
                }
            }
        }
        public static string ModeKey(int i) { return "Mode" + i; }
        bool IsOnScreen()
        {
            Rectangle me = new Rectangle(Location, Size);
            foreach (Screen s in Screen.AllScreens) if (s.WorkingArea.IntersectsWith(me)) return true;
            return false;
        }
        void OnTick()
        {
            Metrics m = Monitor.Current;
            double td = FanModel.TargetDuty(m.HasTemp ? m.TempC : 0, m.HasTemp, m.CpuPct, _pm.Cool, _activeMode);
            _fanDuty += (td - _fanDuty) * 0.12;
            if (_fanDuty < 0) _fanDuty = 0; else if (_fanDuty > 100) _fanDuty = 100;
            double dispDuty = m.FanRpmReal > 0 ? FanModel.RpmToDuty(m.FanRpmReal) : _fanDuty;
            _fanWheel.Duty = dispDuty;
            if (_tick5++ % 5 == 0)
            {
                int old = _activeMode;
                _pm.Refresh();
                _activeMode = ClassifyMode();
                if (old != _activeMode) { Log(L.T("检测到电源模式变化：", "Power mode changed: ") + L.ModeName(_activeMode)); }
            }
            bool onBatt = _sys != null && _sys.HasBattery && !m.OnAc;
            if (m.HasTemp && m.TempC >= 85) { if (_hotSince == DateTime.MinValue) _hotSince = DateTime.Now; } else _hotSince = DateTime.MinValue;
            if (m.HasTemp && m.TempC >= 85 && !_tempAlerted && (DateTime.Now - _hotSince).TotalSeconds >= 10)
            {
                _tempAlerted = true;
                Balloon(L.T("温度过高", "High temperature"), L.T("CPU 热区温度已达 ", "CPU thermal zone is at ") + m.TempC.ToString("0", CultureInfo.InvariantCulture) + "°C" + (_smart ? L.T("，智能模式已降档", ", smart mode stepped down") : L.T("，建议切换到节能模式", ", consider Power Saver mode")));
            }
            if (m.HasTemp && m.TempC < 78) _tempAlerted = false;
            if (m.CpuPct >= 97) { if (_cpuHotSince == DateTime.MinValue) _cpuHotSince = DateTime.Now; } else _cpuHotSince = DateTime.MinValue;
            if (m.CpuPct >= 97 && !_cpuAlerted && (DateTime.Now - _cpuHotSince).TotalSeconds >= 30)
            {
                _cpuAlerted = true;
                Balloon(L.T("CPU 持续满载", "CPU sustained load"), L.T("CPU 已连续 30 秒满载，Top1 进程：", "CPU at full load for 30s. Top process: ") + (m.Top.Count > 0 ? m.Top[0].Name : "--"));
            }
            if (m.CpuPct < 80) _cpuAlerted = false;
            if (_smart && !_applying && DateTime.Now >= _smartHoldUntil && DateTime.Now >= _smartCooldownUntil)
            {
                int want = onBatt ? 2 : 0;
                if (_hotSince != DateTime.MinValue && (DateTime.Now - _hotSince).TotalSeconds >= 10 && _activeMode < 2) want = Math.Min(2, _activeMode + 1);
                if (want != _activeMode)
                {
                    ApplyMode(want, true);
                    _smartCooldownUntil = DateTime.Now.AddSeconds(120);
                }
            }
            if (_tray != null)
            {
                string t = "PowerPilot · CPU " + Fmt(m.CpuPct, "0") + "%" + (m.HasTemp ? " · " + Fmt(m.TempC, "0") + "°C" : "") + " · " + L.ModeName(_activeMode);
                if (t.Length > 63) t = t.Substring(0, 63);
                if (_tray.Text != t) _tray.Text = t;
            }
            if (_posDirty && WindowState == FormWindowState.Normal)
            {
                Settings.SetInt("WinX", Location.X); Settings.SetInt("WinY", Location.Y); _posDirty = false;
            }
            if (WindowState != FormWindowState.Minimized && Visible) Invalidate();
        }
        int _tick5;
        void BuildTray()
        {
            _tray = new NotifyIcon();
            try { _tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            _tray.Text = "PowerPilot";
            _tray.Visible = true;
            _tray.DoubleClick += delegate { ShowFromTray(); };
            System.Windows.Forms.ContextMenuStrip menu = new System.Windows.Forms.ContextMenuStrip();
            menu.BackColor = C.Card; menu.ForeColor = C.Text;
            menu.Opening += delegate
            {
                menu.Items.Clear();
                for (int i = 0; i < 3; i++)
                {
                    int idx = i;
                    ToolStripMenuItem it = new ToolStripMenuItem((_activeMode == i ? "● " : "○ ") + L.ModeName(i));
                    it.Click += delegate { ShowFromTray(); ApplyMode(idx, false); };
                    menu.Items.Add(it);
                }
                menu.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem sm = new ToolStripMenuItem(L.T("智能模式（电源→性能 / 电池→节能）", "Smart mode (AC→Performance / Battery→Power Saver)")) { Checked = _smart };
                sm.Click += delegate { _smart = !_smart; Settings.SetInt("Smart", _smart ? 1 : 0); Log(L.T("智能模式已", "Smart mode ") + (_smart ? L.T("开启", "on") : L.T("关闭", "off"))); UpdateSmartTrayIcon(); Invalidate(); };
                menu.Items.Add(sm);
                ToolStripMenuItem lang = new ToolStripMenuItem(L.T("Language: English", "语言：中文"));
                lang.Click += delegate
                {
                    L.En = !L.En; Settings.SetInt("Lang", L.En ? 1 : 0);
                    LoadModes(); BuildFonts(); BuildStatic();
                    _logs.Clear(); Log(L.T("语言已切换", "Language switched")); Invalidate();
                    menu.Close();
                };
                menu.Items.Add(lang);
                menu.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem autoItem = new ToolStripMenuItem(L.T("开机自启（静默到托盘）", "Start with Windows (silent)")) { Checked = Settings.AutoStart };
                autoItem.Click += delegate { Settings.AutoStart = !Settings.AutoStart; Log((Settings.AutoStart ? L.T("已开启开机自启", "Autostart on") : L.T("已关闭开机自启", "Autostart off"))); menu.Close(); };
                menu.Items.Add(autoItem);
                ToolStripMenuItem show = new ToolStripMenuItem(L.T("显示主窗口", "Show window"));
                show.Click += delegate { ShowFromTray(); };
                menu.Items.Add(show);
                ToolStripMenuItem quit = new ToolStripMenuItem(L.T("退出", "Exit"));
                quit.Click += delegate { _exiting = true; Close(); };
                menu.Items.Add(quit);
            };
            _tray.ContextMenuStrip = menu;
            UpdateSmartTrayIcon();
        }
        void UpdateSmartTrayIcon()
        {
            if (_tray == null) return;
            string t = _smart ? L.T("PowerPilot · 智能模式已开启", "PowerPilot · Smart mode on") : "PowerPilot";
            if (_tray.Text == "PowerPilot" || _tray.Text.StartsWith("PowerPilot · 智能模式") || _tray.Text.StartsWith("PowerPilot · Smart")) _tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;
        }
        void Balloon(string title, string text)
        {
            try { if (_tray != null) { _tray.BalloonTipTitle = title; _tray.BalloonTipText = text; _tray.BalloonTipIcon = ToolTipIcon.Warning; _tray.ShowBalloonTip(6000); } } catch { }
            Log(title);
        }
        void HideToTray(bool hint)
        {
            SavePos();
            Hide();
            if (hint && !_trayHintShown && _tray != null)
            {
                _trayHintShown = true;
                _tray.BalloonTipTitle = "PowerPilot";
                _tray.BalloonTipText = L.T("已最小化到托盘，双击托盘图标可恢复窗口", "Minimized to tray. Double-click the tray icon to restore.");
                _tray.BalloonTipIcon = ToolTipIcon.Info;
                _tray.ShowBalloonTip(4000);
            }
        }
        void ShowFromTray()
        {
            Show(); WindowState = FormWindowState.Normal; ShowInTaskbar = true; Activate();
        }
        void SavePos() { if (WindowState == FormWindowState.Normal) { Settings.SetInt("WinX", Location.X); Settings.SetInt("WinY", Location.Y); _posDirty = false; } }
        protected override void OnLocationChanged(EventArgs e) { base.OnLocationChanged(e); if (Visible && WindowState == FormWindowState.Normal) _posDirty = true; }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; HideToTray(true); return; }
            base.OnFormClosing(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try
            {
                SavePos();
                _timer.Stop(); _mon.Stop();
                if (_tray != null) { _tray.Visible = false; _tray.Dispose(); _tray = null; }
                if (_static != null) { _static.Dispose(); _static = null; }
                foreach (SolidBrush b in _brCache.Values) b.Dispose(); _brCache.Clear();
                foreach (Pen p in _pnCache.Values) p.Dispose(); _pnCache.Clear();
                foreach (GraphicsPath gp in _pathCache.Values) gp.Dispose(); _pathCache.Clear();
                if (_gradBrush != null) { _gradBrush.Dispose(); _gradBrush = null; }
                if (_sfCenter != null) _sfCenter.Dispose();
                foreach (Font f in new Font[] { fTitle, fTag, fSection, fCardTitle, fIcon, fCardBody, fCardWarn, fRingVal, fRingCap, fBody, fSmall, fLog, fBadge, fPlc, fProc, fFanState, fFanNote }) if (f != null) f.Dispose();
            }
            catch { }
            base.OnFormClosed(e);
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x218)
            {
                try { _pm.Refresh(); _activeMode = ClassifyMode(); Invalidate(); } catch { }
            }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.D1)) { ApplyMode(0, false); return true; }
            if (keyData == (Keys.Control | Keys.D2)) { ApplyMode(1, false); return true; }
            if (keyData == (Keys.Control | Keys.D3)) { ApplyMode(2, false); return true; }
            if (keyData == Keys.Escape) { HideToTray(false); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        void Log(string s)
        {
            _logs.Insert(0, DateTime.Now.ToString("HH:mm") + "  " + s);
            if (_logs.Count > 4) _logs.RemoveAt(_logs.Count - 1);
        }
        static int RegGetInt(string path, string name, int def)
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(path)) { if (k != null) { object v = k.GetValue(name); if (v != null) return Convert.ToInt32(v); } } } catch { }
            return def;
        }
        static string RegGetStr(string path, string name, string def)
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(path)) { if (k != null) { object v = k.GetValue(name); if (v != null) return v.ToString(); } } } catch { }
            return def;
        }
        void LoadFeatures()
        {
            _gameMode = RegGetInt(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1) != 0;
            _transparency = RegGetInt(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) != 0;
            _anim = RegGetStr(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "1") != "0";
        }
        bool ToggleFeature(int i)
        {
            try
            {
                if (i == 0)
                {
                    _gameMode = !_gameMode;
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                        k.SetValue("AutoGameModeEnabled", _gameMode ? 1 : 0, RegistryValueKind.DWord);
                    Log((_gameMode ? L.T("开启 ", "On: ") : L.T("关闭 ", "Off: ")) + L.T("游戏模式", "Game Mode"));
                }
                else if (i == 1)
                {
                    _transparency = !_transparency;
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                        k.SetValue("EnableTransparency", _transparency ? 1 : 0, RegistryValueKind.DWord);
                    IntPtr res;
                    Native.SendMessageTimeout(new IntPtr(0xffff), 0x001A, IntPtr.Zero, "ImmersiveColorSet", 2, 300, out res);
                    Log((_transparency ? L.T("开启 ", "On: ") : L.T("关闭 ", "Off: ")) + L.T("透明效果", "Transparency"));
                }
                else
                {
                    _anim = !_anim;
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop\WindowMetrics"))
                        k.SetValue("MinAnimate", _anim ? "1" : "0", RegistryValueKind.String);
                    Log((_anim ? L.T("开启 ", "On: ") : L.T("关闭 ", "Off: ")) + L.T("窗口动画（重登生效）", "Window animation (re-login)"));
                }
                return true;
            }
            catch (Exception ex)
            {
                Log(L.T("写入失败：", "Write failed: ") + ex.GetType().Name);
                LoadFeatures();
                return false;
            }
        }
        Rectangle S(Rectangle r) { return new Rectangle((int)Math.Round(r.X * _scale), (int)Math.Round(r.Y * _scale), (int)Math.Round(r.Width * _scale), (int)Math.Round(r.Height * _scale)); }
        Point ToLogical(Point p)
        {
            if (_scale >= 0.999f && _scale <= 1.001f) return p;
            return new Point((int)(p.X / _scale), (int)(p.Y / _scale));
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point pt = ToLogical(e.Location);
            int hm = -1, ht = -1, hp = -1; bool hmin = _btnMin.Contains(pt), hclose = _btnClose.Contains(pt);
            bool hsmart = _btnSmart.Contains(pt), hedit = _btnEdit.Contains(pt), hexp = _expRect.Contains(pt), hrr = _rrRect.Contains(pt);
            for (int i = 0; i < 3; i++) if (_modeRects[i].Contains(pt)) hm = i;
            for (int i = 0; i < 3; i++) if (_togRects[i].Contains(pt)) ht = i;
            if (!_brightDragging) for (int i = 0; i < 5; i++) if (_procRects[i].Contains(pt)) hp = i;
            if (hm != _hoverMode || ht != _hoverTog || hmin != _hoverMin || hclose != _hoverClose || hp != _hoverProc
                || hsmart != _hoverSmart || hedit != _hoverEdit || hexp != _hoverExp || hrr != _hoverRr)
            {
                _hoverMode = hm; _hoverTog = ht; _hoverMin = hmin; _hoverClose = hclose; _hoverProc = hp;
                _hoverSmart = hsmart; _hoverEdit = hedit; _hoverExp = hexp; _hoverRr = hrr;
                Cursor = (hm >= 0 || ht >= 0 || hmin || hclose || hp >= 0 || hsmart || hedit || hexp || hrr) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            if (_brightDragging)
            {
                int v = BrightFromX(pt.X);
                if (v != _brightness) { _brightness = v; Invalidate(); }
            }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverMode != -1 || _hoverTog != -1 || _hoverMin || _hoverClose || _hoverProc != -1 || _hoverSmart || _hoverEdit || _hoverExp || _hoverRr)
            {
                _hoverMode = -1; _hoverTog = -1; _hoverMin = false; _hoverClose = false; _hoverProc = -1; _hoverSmart = false; _hoverEdit = false; _hoverExp = false; _hoverRr = false; Invalidate();
            }
        }
        int BrightFromX(int logicalX)
        {
            int v = (int)Math.Round((logicalX - _brightTrack.X) * 100.0 / Math.Max(1, _brightTrack.Width));
            return v < 0 ? 0 : (v > 100 ? 100 : v);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Point pt = ToLogical(e.Location);
            if (e.Button == MouseButtons.Right)
            {
                for (int i = 0; i < 5; i++) if (_procRects[i].Contains(pt)) { ShowProcMenu(i); return; }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (_btnClose.Contains(pt)) { HideToTray(true); return; }
            if (_btnMin.Contains(pt)) { HideToTray(false); return; }
            if (_btnSmart.Contains(pt))
            {
                _smart = !_smart; Settings.SetInt("Smart", _smart ? 1 : 0);
                Log(L.T("智能模式已", "Smart mode ") + (_smart ? L.T("开启", "on") : L.T("关闭", "off")));
                UpdateSmartTrayIcon(); Invalidate(); return;
            }
            if (_btnEdit.Contains(pt)) { ShowModeEditor(); return; }
            if (_expRect.Contains(pt)) { ExportCsv(); return; }
            if (_rrRect.Contains(pt)) { CycleRefreshRate(); return; }
            Rectangle bhit = new Rectangle(_brightTrack.X - 6, _brightTrack.Y - 10, _brightTrack.Width + 12, _brightTrack.Height + 20);
            if (_brightness >= 0 && bhit.Contains(pt)) { _brightDragging = true; _brightness = BrightFromX(pt.X); Invalidate(); return; }
            for (int i = 0; i < 3; i++) if (_modeRects[i].Contains(pt)) { ApplyMode(i, false); return; }
            for (int i = 0; i < 3; i++) if (_togRects[i].Contains(pt)) { ToggleFeature(i); Invalidate(); return; }
            if (pt.Y < 60) { Native.ReleaseCapture(); Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_brightDragging)
            {
                _brightDragging = false;
                ThreadPool.QueueUserWorkItem(delegate { try { Brightness.Set(_brightness); } catch { } });
            }
        }
        void ShowProcMenu(int row)
        {
            Metrics m = Monitor.Current;
            if (m.Top == null || row >= m.Top.Count) return;
            ProcInfo p = m.Top[row];
            System.Windows.Forms.ContextMenuStrip menu = new System.Windows.Forms.ContextMenuStrip();
            menu.BackColor = C.Card; menu.ForeColor = C.Text;
            string pids = p.Pids.Count > 0 ? string.Join(",", p.Pids.ConvertAll(x => x.ToString()).ToArray()) : "";
            ToolStripMenuItem it = new ToolStripMenuItem(L.T("结束进程 ", "End process ") + p.Name + (pids != "" ? " (" + pids + ")" : ""));
            it.Click += delegate
            {
                int n = 0;
                foreach (int pid in p.Pids) { try { Process p2 = Process.GetProcessById(pid); p2.Kill(); p2.Dispose(); n++; } catch { } }
                Log(L.T("已结束 ", "Ended ") + p.Name + L.T("（", " (") + n + L.T(" 个进程）", " processes)"));
                Invalidate();
            };
            menu.Items.Add(it);
            menu.Show(this, PointToScreen(new Point((int)(_procRects[row].X * _scale), (int)(_procRects[row].Y * _scale))));
        }
        void CycleRefreshRate()
        {
            List<int> list = RefreshRate.Available();
            if (list.Count <= 1) { Log(L.T("当前分辨率仅支持 ", "Only refresh rate supported at this resolution: ") + (list.Count > 0 ? list[0] + "Hz" : "--")); Invalidate(); return; }
            int cur = RefreshRate.Current();
            int next = list[0];
            foreach (int h in list) if (h > cur) { next = h; break; }
            if (next == cur) next = list[0];
            int r = RefreshRate.Set(next);
            Log(r == 0 ? L.T("刷新率已切换为 ", "Refresh rate set to ") + next + "Hz" : L.T("刷新率切换失败（", "Refresh rate change failed (") + r + ")");
            _sys = null; ThreadPool.QueueUserWorkItem(delegate { SysInfo s = SysInfo.Load(); try { BeginInvoke(new Action(delegate { _sys = s; BuildStatic(); Invalidate(); })); } catch { } });
            Invalidate();
        }
        void ExportCsv()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV 文件|*.csv"; dlg.FileName = "PowerPilot_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("time,cpu_pct,temp_c,mem_pct,fan_pct,gpu_pct,disk_pct");
                lock (Monitor.HCpu)
                {
                    int n = Monitor.HCount;
                    DateTime t = Monitor.HLast;
                    for (int i = 0; i < n; i++)
                    {
                        int idx = Monitor.HistLen - n + i;
                        double fan = Monitor.HFan[idx]; if (fan < 0) fan = 0;
                        sb.AppendLine(t.AddSeconds(i - (n - 1)).ToString("HH:mm:ss") + "," + Fmt(Monitor.HCpu[idx], "0.0") + "," + Fmt(Monitor.HTemp[idx], "0.0") + "," + Fmt(Monitor.HMem[idx], "0.0") + "," + Fmt(fan, "0") + "," + Fmt(Monitor.HGpu[idx], "0.0") + "," + Fmt(Monitor.HDisk[idx], "0.0"));
                    }
                }
                try { File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); Log(L.T("已导出曲线数据：", "Exported history: ") + Path.GetFileName(dlg.FileName)); }
                catch (Exception ex) { Log(L.T("导出失败：", "Export failed: ") + ex.Message); }
            }
            Invalidate();
        }
        void ShowModeEditor()
        {
            using (ModeEditForm f = new ModeEditForm(_modes))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                for (int i = 0; i < 3; i++)
                    Settings.SetStr(ModeKey(i), _modes[i].Min + "," + _modes[i].Max + "," + _modes[i].Boost + "," + _modes[i].Cool);
                Log(L.T("自定义模式参数已保存", "Custom mode parameters saved"));
                Invalidate();
            }
        }
        void ApplyMode(int idx, bool bySmart)
        {
            if (_applying || idx < 0 || idx > 2) return;
            _applying = true; _applyingIdx = idx;
            ModeDef m = _modes[idx];
            if (!bySmart)
            {
                Log(L.T("正在切换 ", "Switching to ") + m.Name + L.T(" …", "…"));
                if (_smart) _smartHoldUntil = DateTime.Now.AddMinutes(10);
            }
            else Log(L.T("智能模式：切换 ", "Smart: switching to ") + m.Name);
            Invalidate(); Update();
            string err = null;
            _sw.Reset(); _sw.Start();
            try { err = _pm.Apply(m); } catch (Exception ex) { err = ex.Message; }
            _sw.Stop();
            _applying = false; _applyingIdx = -1;
            if (err == null || err == "")
            {
                _activeMode = idx;
                string extra = "";
                if (!string.IsNullOrEmpty(m.Overlay) && !_pm.OverlayApplied) extra = L.T(" · 叠加层需管理员", " · overlay needs admin");
                if (!_pm.CoolSupported) extra += L.T(" · 无散热策略项", " · no cooling policy");
                Log(L.T("切换为 ", "Switched to ") + m.Name + " · " + _sw.ElapsedMilliseconds + "ms" + extra);
            }
            else Log(L.T("切换失败：", "Switch failed: ") + err);
            Invalidate();
        }
        readonly Stopwatch _sw = new Stopwatch();
        int ClassifyMode()
        {
            if (_pm.Overlay == PowerManager.OverlayPerf) return 0;
            if (_pm.Overlay == PowerManager.OverlaySave) return 2;
            if (_pm.Min >= 80) return 0;
            if (_pm.Max > 0 && _pm.Max <= 70) return 2;
            return 1;
        }
        static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2f;
            if (r.Width < d) d = r.Width;
            if (r.Height < d) d = r.Height;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        void T(Graphics g, string s, Font f, Color c, float x, float y)
        {
            TextRenderer.DrawText(g, s, f, new Point((int)Math.Round(x * _scale), (int)Math.Round(y * _scale)), c, TextFormatFlags.NoPadding);
        }
        void TR(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            TextRenderer.DrawText(g, s, f, S(r), c, TextFormatFlags.NoPadding | TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        void TC(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            TextRenderer.DrawText(g, s, f, S(r), c, TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        void Card(Graphics g, Rectangle r, float rad)
        {
            GraphicsPath p = RPath(r, rad);
            g.FillPath(Br(C.Card), p);
            g.DrawPath(Pn(C.Border, 1f), p);
        }
        static string Fmt(double v, string fmt) { return v.ToString(fmt, CultureInfo.InvariantCulture); }
        void BuildStatic()
        {
            if (_static != null) _static.Dispose();
            _static = new Bitmap(ClientSize.Width, ClientSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(_static))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.ScaleTransform(_scale, _scale);
                RenderStatic(g);
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (_static != null) e.Graphics.DrawImageUnscaled(_static, 0, 0);
            else e.Graphics.Clear(C.Bg);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            e.Graphics.ScaleTransform(_scale, _scale);
            Render(e.Graphics);
        }
        void RenderStatic(Graphics g)
        {
            g.Clear(C.Bg);
            if (_gradBrush == null) _gradBrush = new LinearGradientBrush(new Rectangle(0, 0, W, 150), Color.FromArgb(26, 33, 47), C.Bg, 90f);
            g.FillRectangle(_gradBrush, 0, 0, W, 150);
            if (_legendW[0] == 0)
            {
                string[] names = { "CPU", L.T("温度", "Temp"), L.T("风扇", "Fan"), "GPU" };
                for (int i = 0; i < 4; i++) _legendW[i] = TextRenderer.MeasureText(g, names[i], fSmall, new Size(200, 20), TextFormatFlags.NoPadding).Width;
            }
            _titleW = TextRenderer.MeasureText(g, "PowerPilot", fTitle, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
            T(g, "PowerPilot", fTitle, C.Text, 26, 14);
            T(g, L.T("性能控制台", "Console"), fTitle, C.Blue, 26 + _titleW + 10, 14);
            T(g, L.T("一键切换电源模式 · 硬件状态实时监控 · Ctrl+1/2/3 快捷切换", "One-click power modes · Live hardware monitor · Ctrl+1/2/3"), fTag, C.TextDim, 28, 44);
            g.DrawPath(Pn(_hoverSmart ? C.BorderLight : C.Border, 1f), RPath(_btnSmart, 8f));
            g.DrawPath(Pn(_hoverEdit ? C.BorderLight : C.Border, 1f), RPath(_btnEdit, 8f));
            TC(g, L.T("自定义", "Custom"), fBadge, C.TextSoft, _btnEdit);
            g.DrawPath(Pn(C.Border, 1f), RPath(_btnMin, 8f));
            g.DrawPath(Pn(C.Border, 1f), RPath(_btnClose, 8f));
            g.FillRectangle(Br(C.TextDim), _btnMin.X + 14, _btnMin.Y + 13, 11, 1.6f);
            Pen penClose = Pn(C.TextDim, 1.5f);
            g.DrawLine(penClose, _btnClose.X + 14, _btnClose.Y + 9, _btnClose.X + 24, _btnClose.Y + 19);
            g.DrawLine(penClose, _btnClose.X + 24, _btnClose.Y + 9, _btnClose.X + 14, _btnClose.Y + 19);
            T(g, L.T("运行模式", "POWER MODE"), fSection, C.TextSoft, 26, 78);
            T(g, L.T("点击卡片立即生效", "Click a card to apply"), fSmall, C.TextDim, 250, 80);
            T(g, L.T("操作日志", "LOG"), fSection, C.TextSoft, 26, 742);
            for (int i = 0; i < 3; i++) { Card(g, _modeRects[i], 14f); }
            Card(g, RFan, 14f);
            Card(g, RChart, 14f);
            Card(g, RInfo, 14f);
            Card(g, RFeat, 14f);
            Card(g, RProc, 14f);
            T(g, L.T("风扇与散热", "FAN & COOLING"), fSection, C.TextSoft, RFan.X + 16, RFan.Y + 13);
            T(g, L.T("实时曲线 · 最近 60 秒", "LIVE CHART · LAST 60s"), fSection, C.TextSoft, RChart.X + 16, RChart.Y + 12);
            T(g, L.T("硬件与系统", "HARDWARE & SYSTEM"), fSection, C.TextSoft, RInfo.X + 16, RInfo.Y + 13);
            T(g, L.T("功能开关与电源参数", "FEATURES & POWER"), fSection, C.TextSoft, RFeat.X + 16, RFeat.Y + 13);
            T(g, L.T("实时资源占用  Top 5 进程", "TOP 5 PROCESSES"), fSection, C.TextSoft, RProc.X + 16, RProc.Y + 12);
            TR(g, L.T("每 3 秒采样 · 右键结束进程", "Sampled every 3s · Right-click to end"), fSmall, C.TextDim, new Rectangle(RProc.Right - 190, RProc.Y + 12, 174, 20));
            TC(g, L.T("导出CSV", "Export CSV"), fSmall, _hoverExp ? C.Blue : C.TextDim, _expRect);
            {
                string[] names = { "CPU", L.T("温度", "Temp"), L.T("风扇", "Fan"), "GPU" };
                Color[] cols = { C.Blue, C.Orange, C.Violet, C.Pink };
                float lx = RChart.Right - 16;
                for (int i = 3; i >= 0; i--)
                {
                    lx -= _legendW[i];
                    T(g, names[i], fSmall, C.TextDim, lx, RChart.Y + 15);
                    lx -= 16;
                    g.DrawLine(Pn(cols[i], 2.2f), lx, RChart.Y + 24, lx + 12, RChart.Y + 24);
                    lx -= 12;
                }
                Rectangle pr = ChartPlot();
                Pen gp = Pn(Color.FromArgb(30, 38, 52), 1f);
                for (int i = 0; i <= 4; i++)
                {
                    float yy = (float)Math.Round(pr.Y + pr.Height * i / 4f) + 0.5f;
                    g.DrawLine(gp, pr.X, yy, pr.Right, yy);
                    TC(g, (100 - i * 25).ToString(), fRingCap, C.TextDim, new Rectangle(RChart.X + 2, (int)yy - 10, 36, 20));
                }
                T(g, L.T("60 秒前", "60s ago"), fRingCap, C.TextDim, pr.X, pr.Bottom + 5);
                TR(g, L.T("现在", "now"), fRingCap, C.TextDim, new Rectangle(pr.Right - 50, pr.Bottom + 2, 50, 18));
            }
            {
                float cy = 148f, r = 40f, stroke = 7f, cellW = 656f / 6f;
                string[] caps = { L.T("CPU 使用率", "CPU usage"), L.T("CPU 频率", "CPU clock"), L.T("CPU 温度", "CPU temp"), L.T("内存占用", "Memory"), L.T("GPU 使用率", "GPU usage"), L.T("磁盘活动", "Disk") };
                for (int i = 0; i < 6; i++)
                {
                    float cx = 360f + cellW * i + cellW / 2f;
                    g.DrawEllipse(Pn(C.Track, stroke), cx - r, cy - r, r * 2, r * 2);
                    TC(g, caps[i], fRingCap, C.TextDim, new Rectangle((int)(cx - 52), (int)(cy + r + 8), 104, 20));
                }
            }
            {
                string[] labels = { L.T("机型", "Model"), L.T("处理器", "CPU"), L.T("显卡", "GPU"), L.T("内存", "RAM"), L.T("电池", "Battery"), L.T("屏幕", "Display"), L.T("网络", "Network"), L.T("运行时长", "Uptime") };
                int y = RInfo.Y + 46;
                for (int i = 0; i < 8; i++) { T(g, labels[i], fBody, C.TextDim, RInfo.X + 16, y); y += 25; }
            }
            {
                string[] names = { L.T("游戏模式", "Game Mode"), L.T("透明效果", "Transparency"), L.T("窗口动画", "Animation") };
                int y0 = RFeat.Y + 42;
                for (int i = 0; i < 3; i++) { T(g, names[i], fBody, C.Text, RFeat.X + 16, y0 + i * 30 + 2); }
                g.DrawLine(Pn(C.Border, 1f), RFeat.X + 16, y0 + 94, RFeat.Right - 16, y0 + 94);
                T(g, L.T("屏幕刷新率", "Refresh rate"), fBody, C.Text, RFeat.X + 16, RFeat.Y + 142);
                T(g, L.T("当前生效参数", "ACTIVE POWER SETTINGS"), fSmall, C.TextDim, RFeat.X + 16, RFeat.Y + 168);
                string[] pl = { L.T("最小 / 最大处理器状态", "Min / Max processor state"), L.T("加速模式 · 散热方式", "Boost · Cooling"), L.T("Windows 电源模式", "Windows power mode") };
                for (int i = 0; i < 3; i++) T(g, pl[i], fSmall, C.TextDim, RFeat.X + 16, RFeat.Y + 186 + i * 18);
                if (_brightness >= 0) T(g, L.T("屏幕亮度", "Brightness"), fSmall, C.TextDim, RFan.X + 16, RFan.Y + 136);
            }
        }
        Rectangle ChartPlot() { return new Rectangle(RChart.X + 44, RChart.Y + 46, RChart.Width - 62, RChart.Height - 72); }
        int _titleW = -1;
        void Render(Graphics g)
        {
            Metrics m = Monitor.Current;
            SysInfo sys = _sys;
            double[] target = _target;
            target[0] = m.CpuPct;
            target[1] = sys != null && sys.MaxClockMHz > 0 ? Math.Min(100.0, m.FreqMHz / sys.MaxClockMHz * 100.0) : 0;
            target[2] = m.HasTemp ? Math.Max(0, Math.Min(100.0, m.TempC)) : 0;
            target[3] = m.MemPct;
            target[4] = m.GpuPct;
            target[5] = m.DiskPct;
            for (int i = 0; i < 6; i++) { if (!_dispInit) _disp[i] = target[i]; else _disp[i] += (target[i] - _disp[i]) * 0.35; }
            _dispInit = true;
            DrawHeaderDynamic(g);
            DrawModes(g);
            DrawFanCard(g, m);
            DrawGauges(g, m);
            DrawChart(g);
            DrawInfo(g, m, sys);
            DrawFeatures(g, sys != null && sys.HasBattery);
            DrawProcs(g, m);
        }
        void DrawHeaderDynamic(Graphics g)
        {
            if (_hoverMin) g.FillPath(Br(C.CardHover), RPath(_btnMin, 8f));
            if (_hoverClose) g.FillPath(Br(Color.FromArgb(232, 17, 35)), RPath(_btnClose, 8f));
            if (_hoverClose)
            {
                Pen pc = Pn(Color.White, 1.5f);
                g.DrawLine(pc, _btnClose.X + 14, _btnClose.Y + 9, _btnClose.X + 24, _btnClose.Y + 19);
                g.DrawLine(pc, _btnClose.X + 24, _btnClose.Y + 9, _btnClose.X + 14, _btnClose.Y + 19);
            }
            if (_hoverSmart || _smart) g.FillPath(Br(_smart ? Color.FromArgb(60, C.Violet) : C.CardHover), RPath(_btnSmart, 8f));
            g.FillEllipse(Br(_smart ? C.Violet : C.TextDim), _btnSmart.X + 12, _btnSmart.Y + 12, 5, 5);
            TC(g, L.T("智能", "Smart"), fBadge, _smart ? C.Violet : C.TextSoft, new Rectangle(_btnSmart.X + 10, _btnSmart.Y, _btnSmart.Width - 8, _btnSmart.Height));
        }
        void DrawFanCard(Graphics g, Metrics m)
        {
            bool real = m.FanRpmReal > 0;
            double duty = real ? FanModel.RpmToDuty(m.FanRpmReal) : _fanDuty;
            Color sc = FanModel.StateColor(duty);
            Rectangle bg = new Rectangle(RFan.Right - 58, RFan.Y + 12, 42, 19);
            g.FillPath(Br(Color.FromArgb(44, real ? C.Green : C.Amber)), RPath(bg, 9.5f));
            TC(g, real ? L.T("实测", "Real") : L.T("估算", "Est."), fBadge, real ? C.Green : C.Amber, bg);
            int tx = RFan.X + 98;
            T(g, FanModel.StateName(duty), fFanState, sc, tx, RFan.Y + 42);
            string rpmTxt = real ? (L.T("实测转速  ", "Measured  ") + m.FanRpmReal.ToString() + " RPM") : (L.T("估算转速 ≈ ", "Estimated ≈ ") + FanModel.Rpm(duty).ToString("0", CultureInfo.InvariantCulture) + " RPM");
            T(g, rpmTxt, fBody, C.Text, tx, RFan.Y + 70);
            T(g, L.T("相对风量  ", "Airflow  ") + Fmt(duty, "0") + "%", fSmall, C.TextDim, tx, RFan.Y + 92);
            Rectangle bar = new Rectangle(tx, RFan.Y + 115, 196, 6);
            g.FillPath(Br(C.Track), RPath(bar, 3f));
            if (duty > 1)
            {
                int bw = Math.Max(6, (int)(bar.Width * duty / 100.0));
                using (GraphicsPath p = Round(new Rectangle(bar.X, bar.Y, bw, bar.Height), 3f)) g.FillPath(Br(sc), p);
            }
            string foot;
            if (real)
            {
                string src = m.FanRpmSource == FanReader.SrcLibre ? "LibreHardwareMonitor" : (m.FanRpmSource == FanReader.SrcOhm ? "OpenHardwareMonitor" : m.FanRpmSource);
                foot = L.T("来源 ", "Source ") + src;
            }
            else
            {
                string cool = _pm.Cool == 1 ? L.T("主动", "Active") : (_pm.Cool == 0 ? L.T("被动", "Passive") : L.T("默认", "Default"));
                string temp = m.HasTemp ? Fmt(m.TempC, "0") + "℃" : "--";
                foot = L.T("热区 ", "Zone ") + temp + L.T(" · 策略 ", " · Policy ") + cool + L.T(" · 临界 110℃", " · Critical 110°C");
            }
            T(g, foot, fFanNote, C.TextDim, RFan.X + 16, RFan.Y + 160);
            if (_brightness >= 0)
            {
                g.FillPath(Br(C.Track), RPath(_brightTrack, 3f));
                int bw = (int)Math.Round(_brightTrack.Width * _brightness / 100.0);
                if (bw > 2) using (GraphicsPath p = Round(new Rectangle(_brightTrack.X, _brightTrack.Y, bw, _brightTrack.Height), 3f)) g.FillPath(Br(C.Amber), p);
                float kx = _brightTrack.X + bw;
                g.FillEllipse(Br(C.Text), kx - 5, _brightTrack.Y - 2, 10, 10);
                TR(g, _brightness + "%", fSmall, C.TextSoft, new Rectangle(RFan.X + 254, RFan.Y + 131, 42, 22));
            }
        }
        void DrawChart(Graphics g)
        {
            Rectangle pr = ChartPlot();
            int n = Math.Min(60, Monitor.HCount);
            lock (Monitor.HCpu)
            {
                DrawSeries(g, pr, Monitor.HCpu, n, C.Blue);
                DrawSeries(g, pr, Monitor.HTemp, n, C.Orange);
                DrawSeries(g, pr, Monitor.HFan, n, C.Violet, true);
                DrawSeries(g, pr, Monitor.HGpu, n, C.Pink);
            }
        }
        void DrawSeries(Graphics g, Rectangle pr, double[] arr, int count, Color col) { DrawSeries(g, pr, arr, count, col, false); }
        void DrawSeries(Graphics g, Rectangle pr, double[] arr, int count, Color col, bool isRpm)
        {
            if (count < 2) return;
            int start = Monitor.HistLen - count;
            int n = Math.Min(count, 60);
            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                double raw = arr[start + i];
                double v = isRpm ? (raw > 0 ? FanModel.RpmToDuty((int)raw) : 0) : raw;
                if (v < 0) v = 0; if (v > 100) v = 100;
                pts[i] = new PointF(pr.X + (60 - n + i) * (pr.Width / 59f), pr.Bottom - (float)(v / 100.0) * pr.Height);
            }
            g.DrawLines(Pn(col, 2f), pts);
            PointF last = pts[n - 1];
            g.FillEllipse(Br(col), last.X - 3, last.Y - 3, 6, 6);
            g.FillEllipse(Br(C.Card), last.X - 1.2f, last.Y - 1.2f, 2.4f, 2.4f);
        }
        void DrawModes(Graphics g)
        {
            for (int i = 0; i < 3; i++)
            {
                ModeDef m = _modes[i];
                Rectangle r = _modeRects[i];
                bool active = _activeMode == i;
                bool applying = _applying && _applyingIdx == i;
                bool hover = _hoverMode == i;
                Color accent = m.Accent;
                GraphicsPath p = RPath(r, 14f);
                Color fill = active ? Mix(C.Card, accent, 0.13) : (hover ? C.CardHover : C.Card);
                g.FillPath(Br(fill), p);
                g.DrawPath(Pn(active ? accent : (hover ? C.BorderLight : C.Border), active ? 1.8f : 1f), p);
                int ix = r.X + 36, iy = r.Y + 44;
                g.FillEllipse(Br(Color.FromArgb(active ? 60 : 34, accent)), ix - 20, iy - 20, 40, 40);
                g.DrawString(m.Icon, fIcon, Br(accent), new RectangleF(ix - 20, iy - 21, 40, 40), _sfCenter);
                T(g, m.Name, fCardTitle, active ? C.Text : C.TextSoft, r.X + 68, r.Y + 17);
                T(g, m.LineA, fCardBody, C.TextDim, r.X + 68, r.Y + 50);
                T(g, m.LineB, fCardBody, C.TextDim, r.X + 68, r.Y + 70);
                Color warnCol = i == 0 ? C.Orange : (i == 1 ? C.Green : C.TextDim);
                if (!active) warnCol = Color.FromArgb(150, warnCol);
                T(g, (i == 0 ? "▲ " : "") + m.Warn, fCardWarn, warnCol, r.X + 68, r.Y + 98);
                Rectangle br = new Rectangle(r.Right - 66, r.Y + 14, 52, 21);
                if (applying)
                {
                    g.FillPath(Br(Color.FromArgb(60, accent)), RPath(br, 10.5f));
                    TC(g, L.T("应用中…", "Applying…"), fBadge, accent, br);
                }
                else if (active)
                {
                    g.FillPath(Br(accent), RPath(br, 10.5f));
                    TC(g, L.T("使用中", "Active"), fBadge, Color.FromArgb(18, 22, 30), br);
                }
            }
            for (int i = 0; i < _logs.Count && i < 4; i++) T(g, _logs[i], fLog, C.TextDim, 26, 766 + i * 18);
        }
        void DrawRingValue(Graphics g, float cx, float cy, float r, float stroke, double pct, Color col, string val)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            if (pct > 0.6)
            {
                float sweep = (float)(pct / 100.0 * 360.0);
                if (sweep > 359.5f) sweep = 359.5f;
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(cx - r, cy - r, r * 2, r * 2, -90, sweep);
                    g.DrawPath(Pn(col, stroke), path);
                }
            }
            g.DrawString(val, fRingVal, Br(C.Text), new RectangleF(cx - r, cy - 2, r * 2, 26), _sfCenter);
        }
        void DrawGauges(Graphics g, Metrics m)
        {
            float cy = 148f, r = 40f, stroke = 7f, cellW = 656f / 6f;
            Color tc = !m.HasTemp ? C.Track : (m.TempC >= 80 ? C.Red : (m.TempC >= 65 ? C.Amber : C.Green));
            DrawRingValue(g, 360f + cellW * 0 + cellW / 2f, cy, r, stroke, _disp[0], C.Blue, Fmt(m.CpuPct, "0") + "%");
            DrawRingValue(g, 360f + cellW * 1 + cellW / 2f, cy, r, stroke, _disp[1], C.Violet, Fmt(m.FreqMHz / 1000.0, "0.00") + "GHz");
            DrawRingValue(g, 360f + cellW * 2 + cellW / 2f, cy, r, stroke, _disp[2], tc, m.HasTemp ? Fmt(m.TempC, "0") + "°C" : "--");
            DrawRingValue(g, 360f + cellW * 3 + cellW / 2f, cy, r, stroke, _disp[3], C.Green, Fmt(m.MemPct, "0") + "%");
            DrawRingValue(g, 360f + cellW * 4 + cellW / 2f, cy, r, stroke, _disp[4], C.Pink, m.HasGpu ? Fmt(m.GpuPct, "0") + "%" : "--");
            DrawRingValue(g, 360f + cellW * 5 + cellW / 2f, cy, r, stroke, _disp[5], C.Cyan, Fmt(m.DiskPct, "0") + "%");
        }
        void InfoRow(Graphics g, int y, string val)
        {
            TR(g, val, fPlc, C.Text, new Rectangle(RInfo.X + 86, y - 3, RInfo.Width - 102, 24));
        }
        void DrawInfo(Graphics g, Metrics m, SysInfo sys)
        {
            int y = RInfo.Y + 46, step = 25;
            if (sys == null)
            {
                T(g, L.T("正在读取硬件信息…", "Loading hardware info…"), fBody, C.TextDim, RInfo.X + 16, y);
                return;
            }
            if (Monitor.LastError != "" && !_errLogged) { _errLogged = true; Log(L.T("监控：", "Monitor: ") + Monitor.LastError); }
            string cpu = sys.Cpu + " · " + sys.Cores + L.T("核", "C/") + sys.Threads + L.T("线程", "T");
            string bat;
            if (!sys.HasBattery && m.BatPct < 0) bat = L.T("无电池（台式机）", "No battery (desktop)");
            else
            {
                bat = (m.BatPct >= 0 ? m.BatPct + "%" : L.T("未知", "?")) + (m.OnAc ? (m.BatCharging ? L.T(" · 充电中", " · Charging") : L.T(" · 已接通电源", " · On AC")) : L.T(" · 电池供电", " · On battery"));
                if (!m.OnAc && m.BatSec > 0) bat += " · " + (m.BatSec / 3600) + "h " + (m.BatSec % 3600 / 60) + "m";
                if (sys.BatteryHealth > 0) bat += " · " + L.T("健康 ", "Health ") + sys.BatteryHealth + "%";
                else if (sys.BatteryCap != "") bat += " · " + sys.BatteryCap;
            }
            string net = "↓ " + Fmt(m.NetDownKB, "0.0") + " KB/s   ↑ " + Fmt(m.NetUpKB, "0.0") + " KB/s";
            ulong upSec = Native.GetTickCount64() / 1000;
            string uptime = (upSec / 86400) + L.T("天 ", "d ") + (upSec % 86400 / 3600) + L.T("小时 ", "h ") + (upSec % 3600 / 60) + "m";
            InfoRow(g, y, sys.Model); y += step;
            InfoRow(g, y, cpu); y += step;
            InfoRow(g, y, sys.Gpu); y += step;
            InfoRow(g, y, Fmt(sys.RamGB, "0.0") + " GB · " + Fmt(m.MemUsedGB, "0.0") + " GB " + L.T("已用", "used")); y += step;
            InfoRow(g, y, bat); y += step;
            InfoRow(g, y, sys.Screen); y += step;
            InfoRow(g, y, net); y += step;
            InfoRow(g, y, uptime);
        }
        bool _errLogged;
        void DrawSwitch(Graphics g, int x, int y, bool on, Color accent)
        {
            Rectangle pr = new Rectangle(x, y, 44, 22);
            g.FillPath(Br(on ? accent : Color.FromArgb(44, 54, 70)), RPath(pr, 11f));
            int kx = on ? x + 44 - 17 : x + 6;
            g.FillEllipse(Br(on ? Color.White : Color.FromArgb(150, 163, 183)), kx, y + 4, 14, 14);
        }
        void DrawFeatures(Graphics g, bool hasBattery)
        {
            bool[] states = { _gameMode, _transparency, _anim };
            int y0 = RFeat.Y + 42;
            for (int i = 0; i < 3; i++)
            {
                int y = y0 + i * 30;
                Rectangle row = new Rectangle(RFeat.X + 10, y - 4, RFeat.Width - 20, 30);
                _togRects[i] = row;
                if (_hoverTog == i) g.FillPath(Br(C.CardHover), RPath(row, 8f));
                TR(g, states[i] ? L.T("已开启", "On") : L.T("已关闭", "Off"), fSmall, states[i] ? C.Green : C.TextDim, new Rectangle(row.Right - 112, y + 2, 56, 20));
                DrawSwitch(g, row.Right - 46, y, states[i], i == 1 ? C.Blue : C.Green);
            }
            if (_hoverRr) g.FillPath(Br(C.CardHover), RPath(_rrRect, 8f));
            List<int> rr = RefreshRate.Available();
            int cur = RefreshRate.Current();
            string rrTxt = cur > 0 ? cur + "Hz" : "--";
            if (rr.Count > 1) rrTxt += "  ▾";
            TR(g, rrTxt, fPlc, rr.Count > 1 ? C.Blue : C.Text, new Rectangle(RFeat.X + 150, RFeat.Y + 136, RFeat.Width - 166, 26));
            int pmin = _pm.Min < 0 ? 5 : _pm.Min, pmax = _pm.Max < 0 ? 100 : _pm.Max;
            string minTxt = pmin + "%", maxTxt = pmax + "%";
            if (hasBattery && _pm.MinDc >= 0 && _pm.MinDc != pmin) minTxt = "AC " + pmin + "% · DC " + _pm.MinDc + "%";
            if (hasBattery && _pm.MaxDc >= 0 && _pm.MaxDc != pmax) maxTxt = "AC " + pmax + "% · DC " + _pm.MaxDc + "%";
            TR(g, minTxt + "  ·  " + maxTxt, fSmall, pmin >= 80 ? C.Orange : C.Text, new Rectangle(RFeat.X + 150, RFeat.Y + 184, RFeat.Width - 166, 20));
            Color boostC = _pm.Boost == 2 ? C.Orange : (_pm.Boost == 0 ? C.TextDim : C.Text);
            Color coolC = _pm.Cool == 1 ? C.Orange : C.Text;
            TR(g, ModeDef.BoostName(_pm.Boost) + "  ·  " + (_pm.Cool == 0 ? L.T("被动（优先降频）", "Passive") : (_pm.Cool == 1 ? L.T("主动（优先风扇）", "Active") : L.T("默认", "Default"))), fSmall, boostC, new Rectangle(RFeat.X + 150, RFeat.Y + 202, RFeat.Width - 166, 20));
            string ovT = L.T("平衡", "Balanced");
            if (_pm.Overlay == PowerManager.OverlayPerf) ovT = L.T("最佳性能", "Best performance");
            else if (_pm.Overlay == PowerManager.OverlaySave) ovT = L.T("最佳能效", "Best efficiency");
            else if (!string.IsNullOrEmpty(_pm.Overlay)) ovT = L.T("自定义", "Custom");
            TR(g, ovT, fSmall, C.Text, new Rectangle(RFeat.X + 150, RFeat.Y + 220, RFeat.Width - 166, 20));
        }
        void DrawProcs(Graphics g, Metrics m)
        {
            if (m.Top == null || m.Top.Count == 0)
            {
                T(g, L.T("采样中…", "Sampling…"), fSmall, C.TextDim, RProc.X + 16, RProc.Y + 46);
                for (int i = 0; i < 5; i++) _procRects[i] = Rectangle.Empty;
                return;
            }
            int y = RProc.Y + 42, step = 18;
            for (int i = 0; i < 5; i++)
            {
                _procRects[i] = i < m.Top.Count ? new Rectangle(RProc.X + 10, y - 4, RProc.Width - 20, step) : Rectangle.Empty;
                if (i >= m.Top.Count) continue;
                ProcInfo p = m.Top[i];
                if (_hoverProc == i) g.FillPath(Br(C.CardHover), RPath(_procRects[i], 6f));
                Color rc = i == 0 ? C.Orange : (i == 1 ? C.Amber : C.TextDim);
                T(g, (i + 1).ToString(CultureInfo.InvariantCulture), fSmall, rc, RProc.X + 16, y);
                T(g, p.Name, fProc, C.Text, RProc.X + 36, y - 1);
                string rt = Fmt(p.CpuPct, "0.0") + "%  ·  " + Fmt(p.MemMB, "0") + " MB";
                TR(g, rt, fSmall, C.TextSoft, new Rectangle(RProc.Right - 220, y - 1, 204, 20));
                float barW = 200f * (float)Math.Min(1.0, p.CpuPct / 100.0);
                if (barW > 0.5f) g.FillRectangle(Br(Color.FromArgb(70, C.Blue)), RProc.X + 36, y + 16, barW, 1.5f);
                y += step;
            }
        }
    }
    class ModeEditForm : Form
    {
        readonly ModeDef[] _modes;
        readonly ComboBox _sel = new ComboBox();
        readonly NumericUpDown _min = new NumericUpDown(), _max = new NumericUpDown();
        readonly ComboBox _boost = new ComboBox(), _cool = new ComboBox();
        readonly int[] _boostVals = { 0, 1, 2, 3, 4 }, _coolVals = { 0, 1 };
        public ModeEditForm(ModeDef[] modes)
        {
            _modes = modes;
            Text = L.T("自定义模式参数", "Custom mode settings");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = C.Card; ForeColor = C.Text;
            ClientSize = new Size(380, 272);
            Font = new Font("Microsoft YaHei UI", 9f);
            int y = 16;
            Controls.Add(MakeLabel(L.T("模式", "Mode"), 20, y + 3));
            _sel.SetBounds(140, y, 220, 24); _sel.DropDownStyle = ComboBoxStyle.DropDownList; _sel.BackColor = C.Bg; _sel.ForeColor = C.Text;
            for (int i = 0; i < 3; i++) _sel.Items.Add(L.ModeName(i));
            _sel.SelectedIndexChanged += delegate { LoadValues(); };
            Controls.Add(_sel); y += 40;
            Controls.Add(MakeLabel(L.T("最小处理器状态 (%)", "Min processor state (%)"), 20, y + 3));
            _min.SetBounds(140, y, 100, 24); _min.Minimum = 0; _min.Maximum = 100; _min.BackColor = C.Bg; _min.ForeColor = C.Text; Controls.Add(_min); y += 36;
            Controls.Add(MakeLabel(L.T("最大处理器状态 (%)", "Max processor state (%)"), 20, y + 3));
            _max.SetBounds(140, y, 100, 24); _max.Minimum = 5; _max.Maximum = 100; _max.BackColor = C.Bg; _max.ForeColor = C.Text; Controls.Add(_max); y += 36;
            Controls.Add(MakeLabel(L.T("处理器加速模式", "Processor boost"), 20, y + 3));
            _boost.SetBounds(140, y, 220, 24); _boost.DropDownStyle = ComboBoxStyle.DropDownList; _boost.BackColor = C.Bg; _boost.ForeColor = C.Text;
            for (int i = 0; i < _boostVals.Length; i++) _boost.Items.Add(ModeDef.BoostName(_boostVals[i]));
            Controls.Add(_boost); y += 36;
            Controls.Add(MakeLabel(L.T("系统散热方式", "System cooling"), 20, y + 3));
            _cool.SetBounds(140, y, 220, 24); _cool.DropDownStyle = ComboBoxStyle.DropDownList; _cool.BackColor = C.Bg; _cool.ForeColor = C.Text;
            for (int i = 0; i < _coolVals.Length; i++) _cool.Items.Add(ModeDef.CoolName(_coolVals[i]));
            Controls.Add(_cool); y += 48;
            Button reset = new Button { Text = L.T("恢复默认", "Defaults"), Bounds = new Rectangle(20, y, 90, 30), FlatStyle = FlatStyle.Flat, BackColor = C.Bg, ForeColor = C.Text };
            reset.Click += delegate
            {
                int i = _sel.SelectedIndex; if (i < 0) return;
                ModeDef d = DefaultMode(i);
                _modes[i].Min = d.Min; _modes[i].Max = d.Max; _modes[i].Boost = d.Boost; _modes[i].Cool = d.Cool;
                LoadValues();
            };
            Controls.Add(reset);
            Button ok = new Button { Text = L.T("保存", "Save"), Bounds = new Rectangle(200, y, 76, 30), FlatStyle = FlatStyle.Flat, BackColor = C.Blue, ForeColor = Color.White };
            ok.Click += delegate { Store(); DialogResult = DialogResult.OK; };
            Controls.Add(ok);
            Button cancel = new Button { Text = L.T("取消", "Cancel"), Bounds = new Rectangle(284, y, 76, 30), FlatStyle = FlatStyle.Flat, BackColor = C.Bg, ForeColor = C.Text };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel);
            AcceptButton = ok;
            _sel.SelectedIndex = 0;
        }
        static ModeDef DefaultMode(int i)
        {
            if (i == 0) return new ModeDef { Min = 100, Max = 100, Boost = 2, Cool = 1 };
            if (i == 1) return new ModeDef { Min = 5, Max = 100, Boost = 1, Cool = 0 };
            return new ModeDef { Min = 5, Max = 55, Boost = 0, Cool = 0 };
        }
        Label MakeLabel(string s, int x, int y)
        {
            Label l = new Label { Text = s, Bounds = new Rectangle(x, y, 118, 20), ForeColor = C.TextSoft };
            return l;
        }
        void LoadValues()
        {
            int i = _sel.SelectedIndex; if (i < 0) return;
            ModeDef m = _modes[i];
            _min.Value = Math.Max(_min.Minimum, Math.Min(_min.Maximum, m.Min));
            _max.Value = Math.Max(_max.Minimum, Math.Min(_max.Maximum, m.Max));
            _boost.SelectedIndex = Math.Max(0, Array.IndexOf(_boostVals, m.Boost));
            _cool.SelectedIndex = Math.Max(0, Array.IndexOf(_coolVals, m.Cool));
        }
        void Store()
        {
            int i = _sel.SelectedIndex; if (i < 0) return;
            ModeDef m = _modes[i];
            m.Min = (int)_min.Value; m.Max = (int)_max.Value;
            if (m.Min > m.Max) m.Min = m.Max;
            m.Boost = _boostVals[Math.Max(0, _boost.SelectedIndex)];
            m.Cool = _coolVals[Math.Max(0, _cool.SelectedIndex)];
        }
    }
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            bool selftest = false, minimized = false;
            if (args != null) foreach (string a in args) { if (a == "--selftest") selftest = true; if (a == "--minimized") minimized = true; }
            if (selftest) { RunSelfTest(); return; }
            bool createdNew;
            Mutex mutex = new Mutex(true, "PowerPilot_SingleInstance_312zhang", out createdNew);
            if (!createdNew)
            {
                try
                {
                    Process cur = Process.GetCurrentProcess();
                    foreach (Process p in Process.GetProcessesByName(cur.ProcessName))
                    {
                        if (p.Id != cur.Id && p.MainWindowHandle != IntPtr.Zero)
                        {
                            Native.ShowWindow(p.MainWindowHandle, 9);
                            Native.SetForegroundWindow(p.MainWindowHandle);
                            break;
                        }
                    }
                }
                catch { }
                return;
            }
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(minimized));
            }
            finally { try { mutex.ReleaseMutex(); } catch { } mutex.Dispose(); }
        }
        static void RunSelfTest()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest.txt");
            try
            {
                Monitor mon = new Monitor();
                mon.Start();
                Thread.Sleep(8500);
                Metrics m = Monitor.Current;
                PowerManager pm = new PowerManager(); pm.Refresh();
                SysInfo s = SysInfo.Load();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("== Monitor ==");
                sb.AppendLine("PdhInitError='" + mon.InitError + "' LastError='" + Monitor.LastError + "'");
                sb.AppendLine("CpuPct=" + m.CpuPct.ToString("0.0", CultureInfo.InvariantCulture));
                sb.AppendLine("FreqMHz=" + m.FreqMHz.ToString("0", CultureInfo.InvariantCulture));
                sb.AppendLine("TempC=" + (m.HasTemp ? m.TempC.ToString("0.0", CultureInfo.InvariantCulture) : "N/A"));
                sb.AppendLine("MemPct=" + m.MemPct + " Used=" + m.MemUsedGB.ToString("0.0", CultureInfo.InvariantCulture) + "GB Total=" + m.MemTotalGB.ToString("0.0", CultureInfo.InvariantCulture) + "GB");
                sb.AppendLine("GpuPct=" + (m.HasGpu ? m.GpuPct.ToString("0.0", CultureInfo.InvariantCulture) : "N/A"));
                sb.AppendLine("DiskPct=" + m.DiskPct.ToString("0.0", CultureInfo.InvariantCulture));
                sb.AppendLine("NetDownKB=" + m.NetDownKB.ToString("0.0", CultureInfo.InvariantCulture) + " NetUpKB=" + m.NetUpKB.ToString("0.0", CultureInfo.InvariantCulture));
                sb.AppendLine("BatPct=" + m.BatPct + " OnAc=" + m.OnAc + " Charging=" + m.BatCharging + " BatSec=" + m.BatSec);
                sb.AppendLine("FanRealSource='" + m.FanRpmSource + "' FanRpmReal=" + m.FanRpmReal);
                sb.AppendLine("TopProcs=" + m.Top.Count);
                foreach (ProcInfo p in m.Top) sb.AppendLine("   " + p.Name + "  " + p.CpuPct.ToString("0.0", CultureInfo.InvariantCulture) + "%  " + p.MemMB.ToString("0", CultureInfo.InvariantCulture) + "MB  pids=" + p.Pids.Count);
                sb.AppendLine("History=" + Monitor.HCount + " samples");
                sb.AppendLine("== Power (powrprof API) ==");
                sb.AppendLine("Scheme=" + pm.ActiveScheme);
                sb.AppendLine("Min=" + pm.Min + " Max=" + pm.Max + " Boost=" + pm.Boost + " Cool=" + pm.Cool + " Overlay='" + pm.Overlay + "'");
                sb.AppendLine("MinDc=" + pm.MinDc + " MaxDc=" + pm.MaxDc + " BoostDc=" + pm.BoostDc + " CoolDc=" + pm.CoolDc);
                ModeDef cur = new ModeDef { Min = Math.Max(5, pm.Min < 0 ? 5 : pm.Min), Max = pm.Max < 0 ? 100 : pm.Max, Boost = pm.Boost < 0 ? 1 : pm.Boost, Cool = pm.Cool < 0 ? 0 : pm.Cool, Overlay = pm.Overlay, Accent = C.Blue };
                Stopwatch sw = Stopwatch.StartNew();
                string err = pm.Apply(cur);
                sw.Stop();
                sb.AppendLine("ApplySameMode ms=" + sw.ElapsedMilliseconds + " err='" + err + "' OverlayApplied=" + pm.OverlayApplied);
                sb.AppendLine("== Display ==");
                sb.AppendLine("RefreshCurrent=" + RefreshRate.Current() + " Available=" + string.Join(",", RefreshRate.Available().ConvertAll(x => x.ToString(CultureInfo.InvariantCulture)).ToArray()));
                sb.AppendLine("BrightnessSupported=" + Brightness.Supported() + " Value=" + Brightness.Get());
                sb.AppendLine("== FanModel(estimates) ==");
                double fd = FanModel.TargetDuty(m.HasTemp ? m.TempC : 0, m.HasTemp, m.CpuPct, pm.Cool, 1);
                sb.AppendLine("Duty=" + fd.ToString("0.0", CultureInfo.InvariantCulture) + "% Rpm=" + FanModel.Rpm(fd) + " State=" + FanModel.StateName(fd));
                sb.AppendLine("== SysInfo ==");
                sb.AppendLine("Model=" + s.Model);
                sb.AppendLine("Cpu=" + s.Cpu + " Cores=" + s.Cores + " Threads=" + s.Threads + " MaxMHz=" + s.MaxClockMHz);
                sb.AppendLine("Gpu=" + s.Gpu);
                sb.AppendLine("Screen=" + s.Screen);
                sb.AppendLine("BatteryCap=" + s.BatteryCap + " Health=" + s.BatteryHealth + "% RamGB=" + s.RamGB.ToString("0.0", CultureInfo.InvariantCulture) + " HasBattery=" + s.HasBattery);
                mon.Stop();
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                File.WriteAllText(path, "ERROR: " + ex.ToString());
            }
        }
    }
}
