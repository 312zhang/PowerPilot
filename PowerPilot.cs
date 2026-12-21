using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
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
        [StructLayout(LayoutKind.Sequential)]
        public struct PDH_VAL { public uint CStatus; public uint pad; public double d; }
        [StructLayout(LayoutKind.Sequential)]
        public struct PDH_ITEM { public IntPtr szName; public PDH_VAL val; }
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern uint PdhOpenQuery(string src, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")] public static extern uint PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")] public static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint fmt, out uint type, out PDH_VAL val);
        [DllImport("pdh.dll")] public static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint fmt, out uint size, out uint count, IntPtr buf);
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
    class PdhSet : IDisposable
    {
        IntPtr _q;
        readonly Dictionary<string, IntPtr> _c = new Dictionary<string, IntPtr>();
        public PdhSet()
        {
            IntPtr q;
            if (Native.PdhOpenQuery(null, IntPtr.Zero, out q) == 0) _q = q;
        }
        public void Add(string key, string path)
        {
            if (_q == IntPtr.Zero) return;
            IntPtr c;
            if (Native.PdhAddEnglishCounter(_q, path, IntPtr.Zero, out c) == 0) _c[key] = c;
        }
        public void Collect() { if (_q != IntPtr.Zero) Native.PdhCollectQueryData(_q); }
        public bool Get(string key, out double v)
        {
            v = 0; IntPtr c;
            if (!_c.TryGetValue(key, out c)) return false;
            Native.PDH_VAL val; uint t;
            if (Native.PdhGetFormattedCounterValue(c, 0x200, out t, out val) != 0) return false;
            if (val.CStatus != 0 && val.CStatus != 1) return false;
            v = val.d; return true;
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
                int itemSize = Marshal.SizeOf(typeof(Native.PDH_ITEM));
                double[] arr = new double[count];
                for (int i = 0; i < count; i++)
                {
                    Native.PDH_ITEM it = (Native.PDH_ITEM)Marshal.PtrToStructure(new IntPtr(buf.ToInt64() + i * itemSize), typeof(Native.PDH_ITEM));
                    arr[i] = (it.val.CStatus == 0 || it.val.CStatus == 1) ? it.val.d : -1;
                }
                return arr;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        public void Dispose() { if (_q != IntPtr.Zero) { Native.PdhCloseQuery(_q); _q = IntPtr.Zero; } }
    }
    class ProcInfo { public string Name; public double CpuPct; public double MemMB; }
    class Metrics
    {
        public double CpuPct, FreqMHz, TempC, MemPct, MemUsedGB, MemTotalGB, GpuPct, DiskPct, NetDownKB, NetUpKB;
        public int BatPct; public bool OnAc;
        public bool HasTemp, HasGpu;
        public int FanRpmReal = -1;
        public string FanRpmSource = "";
        public List<ProcInfo> Top = new List<ProcInfo>();
    }
    class ModeDef
    {
        public string Name, Icon, LineA, LineB, Warn;
        public int Min, Max, Boost, Cool;
        public string Overlay;
        public Color Accent;
    }
    class SysInfo
    {
        public string Model = "", Cpu = "", Gpu = "", Screen = "", BatteryCap = "";
        public int Cores, Threads;
        public double RamGB, MaxClockMHz = 3000;
        public bool HasBattery;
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
            s.Cores = s.Threads / 2;
            if (s.Cores < 1) s.Cores = 1;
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
                s.Gpu = gpus.Count > 0 ? string.Join(" / ", gpus.ToArray()) : "未识别";
                s.Screen = pb.Width + "×" + pb.Height + refresh;
                int mc = System.Windows.Forms.Screen.AllScreens.Length;
                if (mc > 1) s.Screen += " · " + mc + " 屏";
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
                double w0; if (double.TryParse(fc, out w0) && w0 > 0) s.BatteryCap = (w0 / 1000.0).ToString("0.0") + "Wh";
            }
            catch { }
            try
            {
                Native.MEMORYSTATUSEX ms = new Native.MEMORYSTATUSEX();
                ms.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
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
    class PowerManager
    {
        public const string SubProc = "54533251-82be-4824-96c1-47b60b740d00";
        public const string GuidMin = "893dee8e-2bef-41e0-89c6-b55d0929964c";
        public const string GuidMax = "bc5038f7-23e0-4960-96da-33abaf5935ec";
        public const string GuidBoost = "be337238-0d82-4146-a960-4f3749d470c7";
        public const string GuidCool = "94d3a615-a899-4ac5-ae2b-e4d8f634367f";
        public const string OverlayPerf = "ded574b5-45a0-4f42-8737-46345c09c238";
        public const string OverlaySave = "961cc777-2547-4f9d-8174-7d86181b8a7a";
        public string ActiveScheme = "";
        public int Min = -1, Max = -1, Boost = -1, Cool = -1;
        public int MinDc = -1, MaxDc = -1, BoostDc = -1, CoolDc = -1;
        public string Overlay = "";
        public bool OverlayApplied = true;
        static readonly string PowerCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "powercfg.exe");
        public static string Run(string file, string args)
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo(file, args);
                si.CreateNoWindow = true;
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                using (Process p = Process.Start(si))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(8000);
                    return o;
                }
            }
            catch { return ""; }
        }
        public void Refresh()
        {
            string o = Run(PowerCfg, "/getactivescheme");
            Match mm = Regex.Match(o, @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
            ActiveScheme = mm.Success ? mm.Value : "";
            Min = ReadReg(GuidMin); Max = ReadReg(GuidMax); Boost = ReadReg(GuidBoost); Cool = ReadReg(GuidCool);
            MinDc = ReadRegDc(GuidMin); MaxDc = ReadRegDc(GuidMax); BoostDc = ReadRegDc(GuidBoost); CoolDc = ReadRegDc(GuidCool);
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes"))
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
        int ReadReg(string settingGuid)
        {
            return ReadRegValue(settingGuid, "ACSettingIndex");
        }
        int ReadRegDc(string settingGuid)
        {
            return ReadRegValue(settingGuid, "DCSettingIndex");
        }
        int ReadRegValue(string settingGuid, string valueName)
        {
            try
            {
                string path = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes\" + ActiveScheme + @"\" + SubProc + @"\" + settingGuid;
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
        public bool Apply(ModeDef m)
        {
            Run(PowerCfg, "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidMin + " " + m.Min);
            Run(PowerCfg, "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidMin + " " + m.Min);
            Run(PowerCfg, "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidMax + " " + m.Max);
            Run(PowerCfg, "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidMax + " " + m.Max);
            Run(PowerCfg, "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidBoost + " " + m.Boost);
            Run(PowerCfg, "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidBoost + " " + m.Boost);
            Run(PowerCfg, "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidCool + " " + m.Cool);
            Run(PowerCfg, "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR " + GuidCool + " " + m.Cool);
            Run(PowerCfg, "/setactive SCHEME_CURRENT");
            bool overlayOk = true;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes", true))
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
            return true;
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
                        if (!double.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) continue;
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
        public static volatile Metrics Current = new Metrics();
        readonly PdhSet _pdh = new PdhSet();
        Thread _th; volatile bool _stop;
        NetworkInterface[] _nics = new NetworkInterface[0];
        long _lastRx, _lastTx; DateTime _lastNet = DateTime.MinValue;
        Dictionary<int, TimeSpan> _prevCpu = new Dictionary<int, TimeSpan>();
        DateTime _prevProcTime = DateTime.MinValue;
        List<ProcInfo> _top = new List<ProcInfo>();
        int _tick;
        string _fanSrc = "";
        int _realRpm = -1;
        int _fanRound;
        static readonly string[] SkipProcs = { "Idle", "System", "Registry", "Memory Compression", "Secure System", "smss", "csrss", "wininit" };
        public Monitor()
        {
            _pdh.Add("cpu", @"\Processor(_Total)\% Processor Time");
            _pdh.Add("freq", @"\Processor Information(_Total)\Processor Frequency");
            _pdh.Add("disk", @"\PhysicalDisk(_Total)\% Disk Time");
            _pdh.Add("temp", @"\Thermal Zone Information(*)\Temperature");
            _pdh.Add("gpu", @"\GPU Engine(*)\Utilization Percentage");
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
            _pdh.Collect();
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
                try { Sample(); _tick++; if (_tick % 3 == 0) SampleProcs(); } catch { }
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
            _pdh.Collect();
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
                ms.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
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
                    m.OnAc = sp.ACLineStatus == 1;
                    m.BatPct = sp.BatteryLifePercent == 255 ? -1 : sp.BatteryLifePercent;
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
            Current = m;
        }
        void SampleProcs()
        {
            DateTime now = DateTime.UtcNow;
            Process[] ps;
            try { ps = Process.GetProcesses(); } catch { return; }
            Dictionary<int, TimeSpan> cur = new Dictionary<int, TimeSpan>();
            List<ProcInfo> list = new List<ProcInfo>();
            double totalMs = (now - _prevProcTime).TotalMilliseconds;
            int cores = Environment.ProcessorCount;
            foreach (Process p in ps)
            {
                string pname = "";
                bool skip = false;
                try { pname = p.ProcessName; skip = Array.IndexOf(SkipProcs, pname) >= 0; } catch { skip = true; }
                if (skip) { try { p.Dispose(); } catch { } continue; }
                try
                {
                    TimeSpan ct = p.TotalProcessorTime;
                    cur[p.Id] = ct;
                    double pct = 0;
                    TimeSpan old;
                    if (_prevProcTime != DateTime.MinValue && totalMs > 100 && _prevCpu.TryGetValue(p.Id, out old))
                    {
                        double d = (ct - old).TotalMilliseconds;
                        if (d > 0) pct = d / (totalMs * cores) * 100;
                    }
                    list.Add(new ProcInfo { Name = pname, CpuPct = pct, MemMB = p.WorkingSet64 / 1048576.0 });
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            _prevCpu = cur; _prevProcTime = now;
            List<ProcInfo> top = new List<ProcInfo>();
            foreach (var g in list.GroupBy(x => x.Name).OrderByDescending(g => g.Sum(x => x.CpuPct)).ThenByDescending(g => g.Sum(x => x.MemMB)).Take(5))
            {
                top.Add(new ProcInfo { Name = g.Key, CpuPct = g.Sum(x => x.CpuPct), MemMB = g.Sum(x => x.MemMB) });
            }
            _top = top;
            if (!string.IsNullOrEmpty(_fanSrc))
            {
                _fanRound++;
                if ((_fanRound & 1) == 1) { try { _realRpm = FanReader.Read(_fanSrc); } catch { } }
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
        public static double RpmToDuty(int rpm)
        {
            return Math.Max(0, Math.Min(100, (rpm - 1000) / 3500.0 * 100.0));
        }
        public static string StateName(double duty)
        {
            if (duty < 12) return "停转 / 怠速";
            if (duty < 35) return "低速静音";
            if (duty < 60) return "中速运行";
            if (duty < 80) return "高速运行";
            return "全速运转";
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
            _t.Interval = 120;
            _t.Tick += delegate { Form pf = Parent as Form; if (Duty >= 3 && Visible && pf != null && pf.WindowState != FormWindowState.Minimized) { _angle += 1.4 + Duty * 0.11; if (_angle >= 360) _angle -= 360; Invalidate(); } };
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
        Rectangle _btnMin, _btnClose;
        int _hoverMode = -1, _hoverTog = -1;
        bool _hoverMin, _hoverClose;
        bool _applying;
        readonly List<string> _logs = new List<string>();
        bool _gameMode = true, _transparency = true, _anim = true;
        double[] _disp = new double[6];
        bool _dispInit;
        string _fam = "Microsoft YaHei UI";
        const int W = 1040, H = 840;
        Rectangle RLeft = new Rectangle(24, 102, 312, 136);
        Rectangle RFan = new Rectangle(24, 546, 312, 162);
        Rectangle RChart = new Rectangle(360, 244, 656, 172);
        Rectangle RInfo = new Rectangle(360, 426, 322, 250);
        Rectangle RFeat = new Rectangle(694, 426, 322, 250);
        Rectangle RProc = new Rectangle(360, 686, 656, 134);
        FanWheel _fanWheel;
        double _fanDuty = 25;
        double[] hCpu = new double[60], hTemp = new double[60], hFan = new double[60], hGpu = new double[60];
        int hCount = 0;
        float _scale = 1f;
        Bitmap _back;
        Font fTitle, fTag, fSection, fCardTitle, fIcon, fCardBody, fCardWarn, fRingVal, fRingCap, fBody, fSmall, fLog, fBadge, fPlc, fProc, fFanState, fFanNote;
        FontFamily _ff;
        readonly Dictionary<int, SolidBrush> _brCache = new Dictionary<int, SolidBrush>();
        readonly Dictionary<long, Pen> _pnCache = new Dictionary<long, Pen>();
        readonly Dictionary<string, GraphicsPath> _pathCache = new Dictionary<string, GraphicsPath>();
        readonly double[] _target = new double[6];
        readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        LinearGradientBrush _gradBrush;
        Graphics _backG;
        int _titleW = -1;
        int[] _legendW;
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
            if (_pathCache.Count < 96) _pathCache[k] = p;
            return p;
        }
        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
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
                            if (v != null && float.TryParse(v.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) && d >= 96f && d <= 480f) sysDpi = d;
                        }
                    }
                }
                catch { }
                float want = sysDpi / 96f;
                if (want < 1f) want = 1f;
                if (want > 2f) want = 2f;
                float sc = want;
                float fit = Math.Min((wa.Width - 16f) / W, (wa.Height - 16f) / H);
                if (fit < sc) sc = fit;
                string env = Environment.GetEnvironmentVariable("POWERPILOT_SCALE");
                float ev;
                if (!string.IsNullOrEmpty(env) && float.TryParse(env, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ev) && ev >= 0.5f && ev <= 2f) sc = ev;
                if (sc < 0.5f) sc = 0.5f;
                if (sc > 2f) sc = 2f;
                _scale = sc;
            }
            catch { _scale = 1f; }
            ClientSize = new Size((int)(W * _scale), (int)(H * _scale));
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Text = "PowerPilot 性能控制台";
            BackColor = C.Bg;
            try { _ff = new FontFamily(_fam); } catch { _ff = new FontFamily("Microsoft YaHei"); }
            fTitle = new Font(_ff, 15f, FontStyle.Bold);
            fTag = new Font(_ff, 8.5f);
            fSection = new Font(_ff, 9.5f, FontStyle.Bold);
            fCardTitle = new Font(_ff, 12.5f, FontStyle.Bold);
            fIcon = new Font(_ff, 13f, FontStyle.Bold);
            fCardBody = new Font(_ff, 8.5f);
            fCardWarn = new Font(_ff, 8f);
            fRingVal = new Font(_ff, 9.5f, FontStyle.Bold);
            fRingCap = new Font(_ff, 8f);
            fBody = new Font(_ff, 9f);
            fSmall = new Font(_ff, 8f);
            fLog = new Font(_ff, 8f);
            fBadge = new Font(_ff, 7.5f, FontStyle.Bold);
            fPlc = new Font(_ff, 8.5f);
            fProc = new Font(_ff, 8.5f);
            fFanState = new Font(_ff, 11.5f, FontStyle.Bold);
            fFanNote = new Font(_ff, 7.5f);
            BuildModes();
            for (int i = 0; i < 3; i++) _modeRects[i] = new Rectangle(24, 102 + i * 148, 312, 136);
            _btnMin = new Rectangle(W - 88, 12, 38, 28);
            _btnClose = new Rectangle(W - 46, 12, 38, 28);
            _fanWheel = new FanWheel();
            _fanWheel.Location = new Point((int)((RFan.X + 14) * _scale), (int)((RFan.Y + 46) * _scale));
            _fanWheel.Size = new Size(Math.Max(24, (int)(72 * _scale)), Math.Max(24, (int)(72 * _scale)));
            Controls.Add(_fanWheel);
            _fanWheel.Invalidate();
            try { using (GraphicsPath p = Round(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), 16f * _scale)) Region = new Region(p); } catch { }
            _pm.Refresh();
            _activeMode = ClassifyMode();
            LoadFeatures();
            _mon = new Monitor();
            _mon.Start();
            ThreadPool.QueueUserWorkItem(delegate { _sys = SysInfo.Load(); try { BeginInvoke(new Action(delegate { Invalidate(); })); } catch { } });
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += delegate { OnTick(); };
            _timer.Start();
            Log("程序已启动");
        }
        void OnTick()
        {
            Metrics m = Monitor.Current;
            double td = FanModel.TargetDuty(m.HasTemp ? m.TempC : 0, m.HasTemp, m.CpuPct, _pm.Cool, _activeMode);
            _fanDuty += (td - _fanDuty) * 0.12;
            if (_fanDuty < 0) _fanDuty = 0; else if (_fanDuty > 100) _fanDuty = 100;
            double dispDuty = m.FanRpmReal > 0 ? FanModel.RpmToDuty(m.FanRpmReal) : _fanDuty;
            _fanWheel.Duty = dispDuty;
            Array.Copy(hCpu, 1, hCpu, 0, 59); hCpu[59] = Math.Max(0, Math.Min(100, m.CpuPct));
            Array.Copy(hTemp, 1, hTemp, 0, 59); hTemp[59] = m.HasTemp ? Math.Max(0, Math.Min(100, m.TempC)) : 0;
            Array.Copy(hFan, 1, hFan, 0, 59); hFan[59] = dispDuty;
            Array.Copy(hGpu, 1, hGpu, 0, 59); hGpu[59] = Math.Max(0, Math.Min(100, m.GpuPct));
            if (hCount < 60) hCount++;
            if (WindowState != FormWindowState.Minimized) Invalidate();
        }
        void BuildModes()
        {
            _modes = new ModeDef[3];
            _modes[0] = new ModeDef { Name = "性能模式", Icon = "性", LineA = "最小 100%  ·  最大 100%", LineB = "加速激进  ·  散热主动", Warn = "持续高频，风扇会明显变响", Min = 100, Max = 100, Boost = 2, Cool = 1, Overlay = PowerManager.OverlayPerf, Accent = C.Orange };
            _modes[1] = new ModeDef { Name = "平衡模式", Icon = "平", LineA = "最小 5%  ·  最大 100%", LineB = "加速启用  ·  被动散热", Warn = "日常推荐", Min = 5, Max = 100, Boost = 1, Cool = 0, Overlay = "", Accent = C.Blue };
            _modes[2] = new ModeDef { Name = "节能模式", Icon = "节", LineA = "最小 5%  ·  最大 55%", LineB = "加速关闭  ·  被动散热", Warn = "续航优先，性能受限", Min = 5, Max = 55, Boost = 0, Cool = 0, Overlay = PowerManager.OverlaySave, Accent = C.Green };
        }
        int ClassifyMode()
        {
            if (_pm.Overlay == PowerManager.OverlayPerf) return 0;
            if (_pm.Overlay == PowerManager.OverlaySave) return 2;
            if (_pm.Min >= 80) return 0;
            if (_pm.Max > 0 && _pm.Max <= 70) return 2;
            return 1;
        }
        void Log(string s)
        {
            _logs.Insert(0, DateTime.Now.ToString("HH:mm") + "  " + s);
            if (_logs.Count > 4) _logs.RemoveAt(_logs.Count - 1);
        }
        static int RegGetInt(RegistryKey root, string path, string name, int def)
        {
            try { using (RegistryKey k = root.OpenSubKey(path)) { if (k != null) { object v = k.GetValue(name); if (v != null) return Convert.ToInt32(v); } } } catch { }
            return def;
        }
        static string RegGetStr(RegistryKey root, string path, string name, string def)
        {
            try { using (RegistryKey k = root.OpenSubKey(path)) { if (k != null) { object v = k.GetValue(name); if (v != null) return v.ToString(); } } } catch { }
            return def;
        }
        void LoadFeatures()
        {
            _gameMode = RegGetInt(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1) != 0;
            _transparency = RegGetInt(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) != 0;
            _anim = RegGetStr(Registry.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "1") != "0";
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
                    Log((_gameMode ? "开启" : "关闭") + " 游戏模式");
                }
                else if (i == 1)
                {
                    _transparency = !_transparency;
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                        k.SetValue("EnableTransparency", _transparency ? 1 : 0, RegistryValueKind.DWord);
                    IntPtr res;
                    Native.SendMessageTimeout(new IntPtr(0xffff), 0x001A, IntPtr.Zero, "ImmersiveColorSet", 2, 300, out res);
                    Log((_transparency ? "开启" : "关闭") + " 透明效果");
                }
                else
                {
                    _anim = !_anim;
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop\WindowMetrics"))
                        k.SetValue("MinAnimate", _anim ? "1" : "0", RegistryValueKind.String);
                    Log((_anim ? "开启" : "关闭") + " 窗口动画（重登生效）");
                }
                return true;
            }
            catch (Exception ex)
            {
                Log("写入失败：" + ex.GetType().Name);
                LoadFeatures();
                return false;
            }
        }
        Point ToLogical(Point p)
        {
            if (_scale >= 0.999f) return p;
            return new Point((int)(p.X / _scale), (int)(p.Y / _scale));
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point pt = ToLogical(e.Location);
            int hm = -1, ht = -1; bool hmin = _btnMin.Contains(pt), hclose = _btnClose.Contains(pt);
            for (int i = 0; i < 3; i++) if (_modeRects[i].Contains(pt)) hm = i;
            for (int i = 0; i < 3; i++) if (_togRects[i].Contains(pt)) ht = i;
            if (hm != _hoverMode || ht != _hoverTog || hmin != _hoverMin || hclose != _hoverClose)
            {
                _hoverMode = hm; _hoverTog = ht; _hoverMin = hmin; _hoverClose = hclose;
                Cursor = (hm >= 0 || ht >= 0 || hmin || hclose) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverMode != -1 || _hoverTog != -1 || _hoverMin || _hoverClose)
            { _hoverMode = -1; _hoverTog = -1; _hoverMin = false; _hoverClose = false; Invalidate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Point pt = ToLogical(e.Location);
            if (_btnClose.Contains(pt)) { Close(); return; }
            if (_btnMin.Contains(pt)) { WindowState = FormWindowState.Minimized; return; }
            for (int i = 0; i < 3; i++)
            {
                if (_modeRects[i].Contains(pt)) { ApplyMode(i); return; }
            }
            for (int i = 0; i < 3; i++)
            {
                if (_togRects[i].Contains(pt)) { ToggleFeature(i); Invalidate(); return; }
            }
            if (pt.Y < 60)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
            }
        }
        void ApplyMode(int idx)
        {
            if (_applying) return;
            _applying = true;
            ModeDef m = _modes[idx];
            Log("正在切换 " + m.Name + " …");
            Invalidate();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err = "";
                bool ok = false;
                try { _pm.Apply(m); ok = true; }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        _applying = false;
                        if (ok)
                        {
                            _activeMode = idx;
                            string extra = "";
                            if (!string.IsNullOrEmpty(m.Overlay) && !_pm.OverlayApplied) extra = "（叠加层需管理员）";
                            Log("切换为 " + m.Name + extra);
                        }
                        else Log("切换失败：" + err);
                        Invalidate();
                    }));
                }
                catch { _applying = false; }
            });
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try
            {
                _timer.Stop(); _mon.Stop();
                if (_backG != null) { _backG.Dispose(); _backG = null; }
                if (_back != null) { _back.Dispose(); _back = null; }
                foreach (SolidBrush b in _brCache.Values) b.Dispose(); _brCache.Clear();
                foreach (Pen p in _pnCache.Values) p.Dispose(); _pnCache.Clear();
                foreach (GraphicsPath gp in _pathCache.Values) gp.Dispose(); _pathCache.Clear();
                if (_gradBrush != null) { _gradBrush.Dispose(); _gradBrush = null; }
                if (_sfCenter != null) { _sfCenter.Dispose(); }
                foreach (Font f in new Font[] { fTitle, fTag, fSection, fCardTitle, fIcon, fCardBody, fCardWarn, fRingVal, fRingCap, fBody, fSmall, fLog, fBadge, fPlc, fProc, fFanState, fFanNote }) if (f != null) f.Dispose();
            }
            catch { }
            base.OnFormClosed(e);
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
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        void T(Graphics g, string s, Font f, Color c, float x, float y)
        {
            TextRenderer.DrawText(g, s, f, new Point((int)x, (int)y), c, TextFormatFlags.NoPadding);
        }
        void TR(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPadding | TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        void TC(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        void Card(Graphics g, Rectangle r, float rad)
        {
            GraphicsPath p = RPath(r, rad);
            g.FillPath(Br(C.Card), p);
            g.DrawPath(Pn(C.Border, 1f), p);
        }
        static string Fmt(double v, string fmt) { return v.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture); }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (_scale >= 0.999f && _scale <= 1.001f) { Render(e.Graphics); return; }
            if (_back == null) _back = new Bitmap(W, H);
            if (_backG == null) _backG = Graphics.FromImage(_back);
            Render(_backG);
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(_back, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), new Rectangle(0, 0, W, H), GraphicsUnit.Pixel);
        }
        void Render(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(C.Bg);
            if (_gradBrush == null) _gradBrush = new LinearGradientBrush(new Rectangle(0, 0, W, 150), Color.FromArgb(26, 33, 47), C.Bg, 90f);
            g.FillRectangle(_gradBrush, 0, 0, W, 150);
            Metrics m = Monitor.Current;
            SysInfo sys = _sys;
            double[] target = _target;
            target[0] = m.CpuPct;
            target[1] = sys != null && sys.MaxClockMHz > 0 ? Math.Min(100.0, m.FreqMHz / sys.MaxClockMHz * 100.0) : 0;
            target[2] = m.HasTemp ? Math.Max(0, Math.Min(100.0, m.TempC)) : 0;
            target[3] = m.MemPct;
            target[4] = m.GpuPct;
            target[5] = m.DiskPct;
            for (int i = 0; i < 6; i++)
            {
                if (!_dispInit) _disp[i] = target[i];
                else _disp[i] += (target[i] - _disp[i]) * 0.35;
            }
            _dispInit = true;
            DrawHeader(g);
            DrawModes(g);
            DrawFanCard(g, m);
            DrawGauges(g, m, sys);
            DrawChart(g);
            DrawInfo(g, m, sys);
            DrawFeatures(g, sys != null && sys.HasBattery);
            DrawProcs(g, m);
        }
        void DrawFanCard(Graphics g, Metrics m)
        {
            Card(g, RFan, 14f);
            T(g, "风扇与散热", fSection, C.TextSoft, RFan.X + 16, RFan.Y + 13);
            bool real = m.FanRpmReal > 0;
            double duty = real ? FanModel.RpmToDuty(m.FanRpmReal) : _fanDuty;
            Color sc = FanModel.StateColor(duty);
            Rectangle bg = new Rectangle(RFan.Right - 58, RFan.Y + 12, 42, 19);
            g.FillPath(Br(Color.FromArgb(44, real ? C.Green : C.Amber)), RPath(bg, 9.5f));
            TC(g, real ? "实测" : "估算", fBadge, real ? C.Green : C.Amber, bg);
            int tx = RFan.X + 98;
            T(g, FanModel.StateName(duty), fFanState, sc, tx, RFan.Y + 42);
            string rpmTxt = real ? ("实测转速  " + m.FanRpmReal.ToString() + " RPM") : ("估算转速 ≈ " + FanModel.Rpm(duty).ToString("0") + " RPM");
            T(g, rpmTxt, fBody, C.Text, tx, RFan.Y + 70);
            T(g, "相对风量  " + duty.ToString("0") + "%", fSmall, C.TextDim, tx, RFan.Y + 92);
            Rectangle bar = new Rectangle(tx, RFan.Y + 115, 196, 6);
            g.FillPath(Br(C.Track), RPath(bar, 3f));
            if (duty > 1)
            {
                int bw = Math.Max(6, (int)(bar.Width * duty / 100.0));
                Rectangle fill = new Rectangle(bar.X, bar.Y, bw, bar.Height);
                using (GraphicsPath p = Round(fill, 3f))
                    g.FillPath(Br(sc), p);
            }
            string foot;
            if (real)
            {
                string src = m.FanRpmSource == FanReader.SrcLibre ? "LibreHardwareMonitor" : (m.FanRpmSource == FanReader.SrcOhm ? "OpenHardwareMonitor" : m.FanRpmSource);
                foot = "来源 " + src;
            }
            else
            {
                string cool = _pm.Cool == 1 ? "主动" : (_pm.Cool == 0 ? "被动" : "默认");
                string temp = m.HasTemp ? m.TempC.ToString("0") + "℃" : "--";
                foot = "热区 " + temp + " · 策略 " + cool + " · 临界 110℃";
            }
            T(g, foot, fFanNote, C.TextDim, RFan.X + 16, RFan.Y + 140);
        }
        void DrawChart(Graphics g)
        {
            Card(g, RChart, 14f);
            T(g, "实时曲线 · 最近 60 秒", fSection, C.TextSoft, RChart.X + 16, RChart.Y + 12);
            string[] names = { "CPU", "温度", "风扇", "GPU" };
            Color[] cols = { C.Blue, C.Orange, C.Violet, C.Pink };
            if (_legendW == null)
            {
                _legendW = new int[4];
                for (int i = 0; i < 4; i++) _legendW[i] = TextRenderer.MeasureText(g, names[i], fSmall, new Size(200, 20), TextFormatFlags.NoPadding).Width;
            }
            float lx = RChart.Right - 16;
            for (int i = 3; i >= 0; i--)
            {
                int tw = _legendW[i];
                lx -= tw;
                T(g, names[i], fSmall, C.TextDim, lx, RChart.Y + 15);
                lx -= 16;
                g.DrawLine(Pn(cols[i], 2.2f), lx, RChart.Y + 24, lx + 12, RChart.Y + 24);
                lx -= 12;
            }
            Rectangle pr = new Rectangle(RChart.X + 44, RChart.Y + 46, RChart.Width - 62, RChart.Height - 72);
            Pen gp = Pn(Color.FromArgb(30, 38, 52), 1f);
            {
                for (int i = 0; i <= 4; i++)
                {
                    float yy = (float)Math.Round(pr.Y + pr.Height * i / 4f) + 0.5f;
                    g.DrawLine(gp, pr.X, yy, pr.Right, yy);
                    TC(g, (100 - i * 25).ToString(), fRingCap, C.TextDim, new Rectangle(RChart.X + 2, (int)yy - 10, 36, 20));
                }
            }
            DrawSeries(g, pr, hCpu, C.Blue, hCount);
            DrawSeries(g, pr, hTemp, C.Orange, hCount);
            DrawSeries(g, pr, hFan, C.Violet, hCount);
            DrawSeries(g, pr, hGpu, C.Pink, hCount);
            T(g, "60 秒前", fRingCap, C.TextDim, pr.X, pr.Bottom + 5);
            TR(g, "现在", fRingCap, C.TextDim, new Rectangle(pr.Right - 50, pr.Bottom + 2, 50, 18));
        }
        void DrawSeries(Graphics g, Rectangle pr, double[] arr, Color col, int count)
        {
            if (count < 2) return;
            int start = 60 - count;
            PointF[] pts = new PointF[count];
            for (int i = 0; i < count; i++)
            {
                double v = Math.Max(0, Math.Min(100, arr[start + i]));
                float x = pr.X + (60 - count + i) * (pr.Width / 59f);
                float y = pr.Bottom - (float)(v / 100.0) * pr.Height;
                pts[i] = new PointF(x, y);
            }
            g.DrawLines(Pn(col, 2f), pts);
            PointF last = pts[pts.Length - 1];
            g.FillEllipse(Br(col), last.X - 3, last.Y - 3, 6, 6);
            g.FillEllipse(Br(C.Card), last.X - 1.2f, last.Y - 1.2f, 2.4f, 2.4f);
        }
        void DrawHeader(Graphics g)
        {
            T(g, "PowerPilot", fTitle, C.Text, 26, 14);
            if (_titleW < 0) _titleW = TextRenderer.MeasureText(g, "PowerPilot", fTitle, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
            int tw = _titleW;
            T(g, "性能控制台", fTitle, C.Blue, 26 + tw + 10, 14);
            T(g, "一键切换电源模式 · 硬件状态实时监控", fTag, C.TextDim, 28, 44);
            GraphicsPath pmin = RPath(_btnMin, 8f);
            if (_hoverMin) g.FillPath(Br(C.CardHover), pmin);
            g.FillRectangle(Br(_hoverMin ? C.Text : C.TextDim), _btnMin.X + 14, _btnMin.Y + 13, 11, 1.6f);
            GraphicsPath pclose = RPath(_btnClose, 8f);
            if (_hoverClose) g.FillPath(Br(Color.FromArgb(232, 17, 35)), pclose);
            Pen penClose = Pn(_hoverClose ? Color.White : C.TextDim, 1.5f);
            {
                int cx = _btnClose.X + 19, cy = _btnClose.Y + 14;
                g.DrawLine(penClose, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(penClose, cx + 5, cy - 5, cx - 5, cy + 5);
            }
        }
        void DrawModes(Graphics g)
        {
            T(g, "运行模式", fSection, C.TextSoft, 26, 78);
            T(g, "点击卡片立即生效", fSmall, C.TextDim, 250, 80);
            for (int i = 0; i < 3; i++)
            {
                ModeDef m = _modes[i];
                Rectangle r = _modeRects[i];
                bool active = _activeMode == i;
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
                if (active)
                {
                    Rectangle br = new Rectangle(r.Right - 66, r.Y + 14, 52, 21);
                    g.FillPath(Br(accent), RPath(br, 10.5f));
                    TC(g, "使用中", fBadge, Color.FromArgb(18, 22, 30), br);
                }
            }
            T(g, "操作日志", fSection, C.TextSoft, 26, 718);
            for (int i = 0; i < _logs.Count && i < 4; i++)
                T(g, _logs[i], fLog, C.TextDim, 26, 742 + i * 18);
        }
        void DrawRing(Graphics g, float cx, float cy, float r, float stroke, double pct, Color col, string val, string cap)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            g.DrawEllipse(Pn(C.Track, stroke), cx - r, cy - r, r * 2, r * 2);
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
            TC(g, cap, fRingCap, C.TextDim, new Rectangle((int)(cx - 52), (int)(cy + r + 8), 104, 20));
        }
        void DrawGauges(Graphics g, Metrics m, SysInfo sys)
        {
            float cy = 148f, r = 40f, stroke = 7f;
            float cellW = 656f / 6f;
            for (int i = 0; i < 6; i++)
            {
                float cx = 360f + cellW * i + cellW / 2f;
                switch (i)
                {
                    case 0:
                        DrawRing(g, cx, cy, r, stroke, _disp[0], C.Blue, Fmt(m.CpuPct, "0") + "%", "CPU 使用率");
                        break;
                    case 1:
                        DrawRing(g, cx, cy, r, stroke, _disp[1], C.Violet, Fmt(m.FreqMHz / 1000.0, "0.00") + "GHz", "CPU 频率");
                        break;
                    case 2:
                        {
                            Color tc = !m.HasTemp ? C.Track : (m.TempC >= 80 ? C.Red : (m.TempC >= 65 ? C.Amber : C.Green));
                            DrawRing(g, cx, cy, r, stroke, _disp[2], tc, m.HasTemp ? Fmt(m.TempC, "0") + "°C" : "--", "CPU 温度");
                        }
                        break;
                    case 3:
                        DrawRing(g, cx, cy, r, stroke, _disp[3], C.Green, Fmt(m.MemPct, "0") + "%", "内存占用");
                        break;
                    case 4:
                        DrawRing(g, cx, cy, r, stroke, _disp[4], C.Pink, m.HasGpu ? Fmt(m.GpuPct, "0") + "%" : "--", "GPU 使用率");
                        break;
                    case 5:
                        DrawRing(g, cx, cy, r, stroke, _disp[5], C.Cyan, Fmt(m.DiskPct, "0") + "%", "磁盘活动");
                        break;
                }
            }
        }
        void InfoRow(Graphics g, Rectangle card, int y, string label, string val)
        {
            T(g, label, fBody, C.TextDim, card.X + 16, y);
            TR(g, val, fPlc, C.Text, new Rectangle(card.X + 86, y - 3, card.Width - 102, 24));
        }
        void DrawInfo(Graphics g, Metrics m, SysInfo sys)
        {
            Card(g, RInfo, 14f);
            T(g, "硬件与系统", fSection, C.TextSoft, RInfo.X + 16, RInfo.Y + 13);
            int y = RInfo.Y + 46, step = 25;
            if (sys == null)
            {
                T(g, "正在读取硬件信息…", fBody, C.TextDim, RInfo.X + 16, y);
                return;
            }
            string cpu = sys.Cpu + " · " + sys.Cores + "核" + sys.Threads + "线程";
            string bat;
            if (!sys.HasBattery && m.BatPct < 0) bat = "无电池（台式机）";
            else bat = (m.BatPct >= 0 ? m.BatPct + "%" : "未知") + (m.OnAc ? " · 已接通电源" : " · 电池供电") + (sys.BatteryCap != "" ? " · " + sys.BatteryCap : "");
            string net = "↓ " + Fmt(m.NetDownKB, "0.0") + " KB/s   ↑ " + Fmt(m.NetUpKB, "0.0") + " KB/s";
            ulong upSec = Native.GetTickCount64() / 1000;
            string uptime = (upSec / 86400) + "天 " + (upSec % 86400 / 3600) + "小时 " + (upSec % 3600 / 60) + "分";
            InfoRow(g, RInfo, y, "机型", sys.Model); y += step;
            InfoRow(g, RInfo, y, "处理器", cpu); y += step;
            InfoRow(g, RInfo, y, "显卡", sys.Gpu); y += step;
            InfoRow(g, RInfo, y, "内存", Fmt(sys.RamGB, "0.0") + " GB"); y += step;
            InfoRow(g, RInfo, y, "电池", bat); y += step;
            InfoRow(g, RInfo, y, "屏幕", sys.Screen); y += step;
            InfoRow(g, RInfo, y, "网络", net); y += step;
            InfoRow(g, RInfo, y, "运行时长", uptime);
        }
        void DrawSwitch(Graphics g, int x, int y, bool on, Color accent)
        {
            Rectangle pr = new Rectangle(x, y, 44, 22);
            g.FillPath(Br(on ? accent : Color.FromArgb(44, 54, 70)), RPath(pr, 11f));
            int kx = on ? x + 44 - 17 : x + 6;
            g.FillEllipse(Br(on ? Color.White : Color.FromArgb(150, 163, 183)), kx, y + 4, 14, 14);
        }
        void DrawFeatures(Graphics g, bool hasBattery)
        {
            Card(g, RFeat, 14f);
            T(g, "功能开关与电源参数", fSection, C.TextSoft, RFeat.X + 16, RFeat.Y + 13);
            string[] names = { "游戏模式", "透明效果", "窗口动画" };
            bool[] states = { _gameMode, _transparency, _anim };
            int y0 = RFeat.Y + 42;
            for (int i = 0; i < 3; i++)
            {
                int y = y0 + i * 30;
                Rectangle row = new Rectangle(RFeat.X + 10, y - 4, RFeat.Width - 20, 30);
                _togRects[i] = row;
                if (_hoverTog == i) g.FillPath(Br(C.CardHover), RPath(row, 8f));
                T(g, names[i], fBody, C.Text, row.X + 6, y + 2);
                TR(g, states[i] ? "已开启" : "已关闭", fSmall, states[i] ? C.Green : C.TextDim, new Rectangle(row.Right - 112, y + 2, 56, 20));
                DrawSwitch(g, row.Right - 46, y, states[i], i == 1 ? C.Blue : C.Green);
            }
            g.DrawLine(Pn(C.Border, 1f), RFeat.X + 16, y0 + 94, RFeat.Right - 16, y0 + 94);
            int py = y0 + 102, ps = 20;
            int pmin = _pm.Min < 0 ? 5 : _pm.Min, pmax = _pm.Max < 0 ? 100 : _pm.Max;
            string boostT; Color boostC;
            switch (_pm.Boost)
            {
                case 0: boostT = "已关闭"; boostC = C.TextDim; break;
                case 1: boostT = "已启用"; boostC = C.Text; break;
                case 2: boostT = "激进"; boostC = C.Orange; break;
                case 3: boostT = "高效启用"; boostC = C.Text; break;
                case 4: boostT = "高效激进"; boostC = C.Text; break;
                default: boostT = "默认"; boostC = C.TextDim; break;
            }
            string coolT = _pm.Cool == 0 ? "被动（优先降频）" : (_pm.Cool == 1 ? "主动（优先风扇）" : "默认");
            Color coolC = _pm.Cool == 1 ? C.Orange : C.Text;
            string ovT = "平衡";
            if (_pm.Overlay == PowerManager.OverlayPerf) ovT = "最佳性能";
            else if (_pm.Overlay == PowerManager.OverlaySave) ovT = "最佳能效";
            else if (!string.IsNullOrEmpty(_pm.Overlay)) ovT = "自定义";
            string minTxt = pmin + "%", maxTxt = pmax + "%";
            if (hasBattery && _pm.MinDc >= 0 && _pm.MinDc != pmin) minTxt = "AC " + pmin + "% · DC " + _pm.MinDc + "%";
            if (hasBattery && _pm.MaxDc >= 0 && _pm.MaxDc != pmax) maxTxt = "AC " + pmax + "% · DC " + _pm.MaxDc + "%";
            ParamRow(g, py, "最小处理器状态", minTxt, pmin >= 80 ? C.Orange : C.Text); py += ps;
            ParamRow(g, py, "最大处理器状态", maxTxt, pmax <= 70 ? C.Green : C.Text); py += ps;
            ParamRow(g, py, "处理器加速模式", boostT, boostC); py += ps;
            ParamRow(g, py, "系统散热方式", coolT, coolC); py += ps;
            ParamRow(g, py, "Windows 电源模式", ovT, C.Text);
        }
        void ParamRow(Graphics g, int y, string label, string val, Color vc)
        {
            T(g, label, fSmall, C.TextDim, RFeat.X + 16, y);
            TR(g, val, fSmall, vc, new Rectangle(RFeat.X + 150, y - 2, RFeat.Width - 166, 20));
        }
        void DrawProcs(Graphics g, Metrics m)
        {
            Card(g, RProc, 14f);
            T(g, "实时资源占用  Top 5 进程", fSection, C.TextSoft, RProc.X + 16, RProc.Y + 12);
            TR(g, "每 3 秒采样", fSmall, C.TextDim, new Rectangle(RProc.Right - 110, RProc.Y + 12, 94, 20));
            if (m.Top == null || m.Top.Count == 0)
            {
                T(g, "采样中…", fSmall, C.TextDim, RProc.X + 16, RProc.Y + 46);
                return;
            }
            int y = RProc.Y + 42, step = 18;
            for (int i = 0; i < m.Top.Count && i < 5; i++)
            {
                ProcInfo p = m.Top[i];
                Color rc = i == 0 ? C.Orange : (i == 1 ? C.Amber : C.TextDim);
                T(g, (i + 1) + "", fSmall, rc, RProc.X + 16, y);
                T(g, p.Name, fProc, C.Text, RProc.X + 36, y - 1);
                string rt = Fmt(p.CpuPct, "0.0") + "%  ·  " + Fmt(p.MemMB, "0") + " MB";
                TR(g, rt, fSmall, C.TextSoft, new Rectangle(RProc.Right - 220, y - 1, 204, 20));
                float barW = 200f * (float)Math.Min(1.0, p.CpuPct / 100.0);
                if (barW > 0.5f) g.FillRectangle(Br(Color.FromArgb(70, C.Blue)), RProc.X + 36, y + 16, barW, 1.5f);
                y += step;
            }
        }
    }
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            if (args != null && args.Length > 0 && args[0] == "--selftest")
            {
                RunSelfTest();
                return;
            }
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
                Application.Run(new MainForm());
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
                sb.AppendLine("== Metrics ==");
                sb.AppendLine("CpuPct=" + m.CpuPct.ToString("0.0"));
                sb.AppendLine("FreqMHz=" + m.FreqMHz.ToString("0"));
                sb.AppendLine("TempC=" + (m.HasTemp ? m.TempC.ToString("0.0") : "N/A"));
                sb.AppendLine("MemPct=" + m.MemPct + " Used=" + m.MemUsedGB.ToString("0.0") + "GB Total=" + m.MemTotalGB.ToString("0.0") + "GB");
                sb.AppendLine("GpuPct=" + (m.HasGpu ? m.GpuPct.ToString("0.0") : "N/A"));
                sb.AppendLine("DiskPct=" + m.DiskPct.ToString("0.0"));
                sb.AppendLine("NetDownKB=" + m.NetDownKB.ToString("0.0") + " NetUpKB=" + m.NetUpKB.ToString("0.0"));
                sb.AppendLine("BatPct=" + m.BatPct + " OnAc=" + m.OnAc);
                sb.AppendLine("FanRealSource='" + m.FanRpmSource + "' FanRpmReal=" + m.FanRpmReal);
                sb.AppendLine("TopProcs=" + m.Top.Count);
                foreach (ProcInfo p in m.Top) sb.AppendLine("   " + p.Name + "  " + p.CpuPct.ToString("0.0") + "%  " + p.MemMB.ToString("0") + "MB");
                sb.AppendLine("== Power ==");
                sb.AppendLine("Scheme=" + pm.ActiveScheme);
                sb.AppendLine("Min=" + pm.Min + " Max=" + pm.Max + " Boost=" + pm.Boost + " Cool=" + pm.Cool + " Overlay='" + pm.Overlay + "'");
                sb.AppendLine("MinDc=" + pm.MinDc + " MaxDc=" + pm.MaxDc + " BoostDc=" + pm.BoostDc + " CoolDc=" + pm.CoolDc);
                sb.AppendLine("== FanModel(estimates) ==");
                double fd = FanModel.TargetDuty(m.HasTemp ? m.TempC : 0, m.HasTemp, m.CpuPct, pm.Cool, 1);
                sb.AppendLine("Duty=" + fd.ToString("0.0") + "% Rpm=" + FanModel.Rpm(fd) + " State=" + FanModel.StateName(fd));
                sb.AppendLine("== SysInfo ==");
                sb.AppendLine("Model=" + s.Model);
                sb.AppendLine("Cpu=" + s.Cpu + " Cores=" + s.Cores + " Threads=" + s.Threads + " MaxMHz=" + s.MaxClockMHz);
                sb.AppendLine("Gpu=" + s.Gpu);
                sb.AppendLine("Screen=" + s.Screen);
                sb.AppendLine("BatteryCap=" + s.BatteryCap + " RamGB=" + s.RamGB.ToString("0.0") + " HasBattery=" + s.HasBattery);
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