using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GTA6Hub
{
    public class HubConfig
    {
        public string GameDir { get; set; }
        public string CacheDir { get; set; }
        public string DataDir { get; set; }
        public string SelectedKernel { get; set; }
        public string Preset { get; set; }
        public string Console { get; set; }
        public int SRes { get; set; }
        public string Dlss { get; set; }
        public int FrameGen { get; set; }
        public int FpsCap { get; set; }
        public bool MirrorMode { get; set; }

        public static string DetectDefaultGameDir(string launcherDir)
        {
            try
            {
                if (File.Exists(Path.Combine(launcherDir, "game_scarlett_master.exe")))
                {
                    return launcherDir;
                }
                string subGame = Path.Combine(launcherDir, "game");
                if (File.Exists(Path.Combine(subGame, "game_scarlett_master.exe")))
                {
                    return subGame;
                }
                DirectoryInfo parent = Directory.GetParent(launcherDir);
                if (parent != null)
                {
                    string siblingGame = Path.Combine(parent.FullName, "game");
                    if (File.Exists(Path.Combine(siblingGame, "game_scarlett_master.exe")))
                    {
                        return siblingGame;
                    }
                    if (File.Exists(Path.Combine(parent.FullName, "game_scarlett_master.exe")))
                    {
                        return parent.FullName;
                    }
                }
            }
            catch { }
            return "";
        }

        public static HubConfig CreateDefault(string launcherDir)
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            HubConfig cfg = new HubConfig();
            cfg.GameDir = DetectDefaultGameDir(launcherDir);
            cfg.CacheDir = Path.Combine(localApp, @"VIctory\cache-pareto");
            cfg.DataDir = Path.Combine(localApp, @"victory\data");
            cfg.SelectedKernel = File.Exists(Path.Combine(launcherDir, "victory.exe"))
                ? Path.Combine(launcherDir, "victory.exe")
                : "";
            cfg.Preset = "smooth";
            cfg.Console = "series-s";
            cfg.SRes = 360;
            cfg.Dlss = "ultraperformance";
            cfg.FrameGen = 3;
            cfg.FpsCap = 1000;
            cfg.MirrorMode = false;
            return cfg;
        }

        public static HubConfig Load(string path, string launcherDir)
        {
            HubConfig def = CreateDefault(launcherDir);
            try
            {
                if (!File.Exists(path)) return def;
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                HubConfig loaded = ser.Deserialize<HubConfig>(json);
                if (loaded == null) return def;
                if (loaded.GameDir == null) loaded.GameDir = def.GameDir;
                if (string.IsNullOrWhiteSpace(loaded.CacheDir)) loaded.CacheDir = def.CacheDir;
                if (string.IsNullOrWhiteSpace(loaded.DataDir)) loaded.DataDir = def.DataDir;
                if (loaded.SelectedKernel == null) loaded.SelectedKernel = def.SelectedKernel;
                if (string.IsNullOrWhiteSpace(loaded.Preset)) loaded.Preset = def.Preset;
                if (string.IsNullOrWhiteSpace(loaded.Console)) loaded.Console = def.Console;
                if (loaded.SRes <= 0) loaded.SRes = def.SRes;
                if (string.IsNullOrWhiteSpace(loaded.Dlss)) loaded.Dlss = def.Dlss;
                if (loaded.FrameGen < 0 || loaded.FrameGen > 6) loaded.FrameGen = def.FrameGen;
                if (loaded.FpsCap <= 0) loaded.FpsCap = def.FpsCap;
                return loaded;
            }
            catch
            {
                return def;
            }
        }

        public void Save(string path)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            string json = ser.Serialize(this);
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }
    }

    public class GpuStatus
    {
        public bool Available { get; set; }
        public string Name { get; set; }
        public int UsedMB { get; set; }
        public int TotalMB { get; set; }
        public int TempC { get; set; }
        public int UtilPct { get; set; }
        public int ClockMHz { get; set; }
        public int TdrDelay { get; set; }
        public double PipelineCacheMB { get; set; }
        public string Error { get; set; }
    }

    public class KernelInfo
    {
        public string Name { get; set; }
        public string ExePath { get; set; }
        public double SizeMB { get; set; }
        public DateTime Modified { get; set; }
        public bool SupportsPlay { get; set; }
        public string SourceTag { get; set; }

        public override string ToString()
        {
            string mode = SupportsPlay ? "play+DLSS" : "legacy";
            return string.Format("{0}  [{1}]  ({2:F1} MB, {3:MM-dd HH:mm})", Name, mode, SizeMB, Modified);
        }
    }

    public class BgProcessItem
    {
        public int Pid { get; set; }
        public string Name { get; set; }
        public double MemoryMB { get; set; }
        public bool UsesGpu { get; set; }
        public string ExecutablePath { get; set; }
        public bool Recommended { get; set; }
    }

    public class RaceProject
    {
        public string Name { get; set; }
        public string Repo { get; set; }
        public int Stage { get; set; }
        public string Kind { get; set; }
        public string Status { get; set; }
        public string TestedGpu { get; set; }
        public double SpeedLow { get; set; }
        public double SpeedHigh { get; set; }
        public string SpeedText { get; set; }
        public int StabilityMin { get; set; }
        public string StabilityText { get; set; }
        public int PictureStep { get; set; }
        public string PictureText { get; set; }
        public bool IsNvidia { get; set; }
        public bool Is8GbFriendly { get; set; }
        public double Score { get; set; }
    }

    public class LogReport
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public DateTime Modified { get; set; }
        public double SizeMB { get; set; }
        public string ConsoleMode { get; set; }
        public string DlssMode { get; set; }
        public string FrameGen { get; set; }
        public string SRes { get; set; }
        public int SampleCount { get; set; }
        public double AvgFps { get; set; }
        public double MinFps { get; set; }
        public double MaxFps { get; set; }
        public double AvgGpuMs { get; set; }
        public double AvgCpuMs { get; set; }
        public int VramExceededCount { get; set; }
        public int Over100MsCount { get; set; }
        public int SkippedPresentCount { get; set; }
        public int OutOfMemCount { get; set; }
        public string Verdict { get; set; }
        public string TailLines { get; set; }
    }

    public static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll")]
        public static extern bool AttachConsole(int dwProcessId);
    }

    public static class CoreServices
    {
        private static readonly HashSet<string> ProtectedProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system", "idle", "registry", "smss", "csrss", "wininit", "services", "lsass", "svchost",
            "winlogon", "fontdrvhost", "dwm", "sihost", "ctfmon", "taskhostw", "explorer",
            "startmenuexperiencehost", "shellexperiencehost", "searchhost", "textinputhost",
            "runtimebroker", "applicationframehost", "lockapp", "crossdeviceresume", "shellhost",
            "gta6-hub", "victory", "nvcontainer", "nvdisplay.container", "nvrla",
            "radeonsoftware", "amdrssrcext", "audiodg", "spoolsv", "wudfhost", "conhost",
            "cmd", "powershell", "pwsh", "msmpeng", "nissrv", "securityhealthservice", "securityhealthsystray"
        };

        public static bool IsProtectedProcess(string procName)
        {
            if (string.IsNullOrWhiteSpace(procName)) return true;
            string n = procName.Trim();
            if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                n = n.Substring(0, n.Length - 4);
            }
            return ProtectedProcessNames.Contains(n);
        }

        public static string ExtractNvidiaAdapterShortName(string fullGpuName)
        {
            if (string.IsNullOrWhiteSpace(fullGpuName)) return "";
            if (fullGpuName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) < 0) return "";
            string s = Regex.Replace(fullGpuName, @"^NVIDIA\s+GeForce\s+", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+GPU$", "", RegexOptions.IgnoreCase);
            return s.Trim();
        }

        public static int GetVramWarningThresholdMB(int totalVramMB)
        {
            if (totalVramMB <= 0) return 1500;
            return Math.Max(1500, totalVramMB / 4);
        }

        public static int ComputeWarmJobs(int totalVramMB, int logicalCores)
        {
            int cpuCap = Math.Max(2, logicalCores / 4);
            int vramCap = (totalVramMB > 0 && totalVramMB <= 9000) ? 6 : 8;
            return Math.Max(2, Math.Min(cpuCap, vramCap));
        }

        public static string FindStreamlineDir(string kernelDir, string launcherDir)
        {
            string[] bases = new string[] { kernelDir, launcherDir };
            foreach (string b in bases)
            {
                if (string.IsNullOrWhiteSpace(b) || !Directory.Exists(b)) continue;
                string exact = Path.Combine(b, "NVIDIA-Streamline-2.14.16");
                if (File.Exists(Path.Combine(exact, "sl.interposer.dll"))) return exact;
                try
                {
                    string[] dirs = Directory.GetDirectories(b, "NVIDIA-Streamline*");
                    Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                    foreach (string d in dirs)
                    {
                        if (File.Exists(Path.Combine(d, "sl.interposer.dll"))) return d;
                    }
                }
                catch { }
            }
            return "";
        }

        public static string RunProcessCapture(string fileName, string arguments, int timeoutMs)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;

            using (Process p = Process.Start(psi))
            {
                StringBuilder sb = new StringBuilder();
                p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data != null) sb.AppendLine(e.Data);
                };
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data != null) sb.AppendLine(e.Data);
                };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                }
                else
                {
                    p.WaitForExit();
                }
                return sb.ToString();
            }
        }

        public static GpuStatus QueryGpuStatus(string cacheDir)
        {
            GpuStatus st = new GpuStatus();
            st.Name = "未检测到 NVIDIA GPU (或 nvidia-smi 不可用)";
            st.TdrDelay = ReadTdrDelay();
            st.PipelineCacheMB = GetPipelineCacheMB(cacheDir);

            try
            {
                string raw = RunProcessCapture(
                    "nvidia-smi",
                    "--query-gpu=name,memory.used,memory.total,temperature.gpu,utilization.gpu,clocks.gr --format=csv,noheader,nounits",
                    4000);
                string[] lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length > 0)
                {
                    string[] parts = lines[0].Split(',');
                    if (parts.Length >= 6)
                    {
                        st.Available = true;
                        st.Name = parts[0].Trim();
                        int tmp;
                        if (int.TryParse(parts[1].Trim(), out tmp)) st.UsedMB = tmp;
                        if (int.TryParse(parts[2].Trim(), out tmp)) st.TotalMB = tmp;
                        double dTmp;
                        if (double.TryParse(parts[3].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out dTmp)) st.TempC = (int)Math.Round(dTmp);
                        if (int.TryParse(parts[4].Trim(), out tmp)) st.UtilPct = tmp;
                        if (int.TryParse(parts[5].Trim(), out tmp)) st.ClockMHz = tmp;
                    }
                }
            }
            catch (Exception ex)
            {
                st.Error = ex.Message;
            }
            return st;
        }

        public static int ReadTdrDelay()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("TdrDelay");
                        if (v != null) return Convert.ToInt32(v);
                    }
                }
            }
            catch { }
            return 0;
        }

        public static double GetPipelineCacheMB(string cacheDir)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(cacheDir)) return 0;
                string adapters = Path.Combine(cacheDir, @"pipelines\adapters");
                if (!Directory.Exists(adapters)) return 0;
                string[] bins = Directory.GetFiles(adapters, "host-pipelines.bin", SearchOption.AllDirectories);
                long maxLen = 0;
                foreach (string b in bins)
                {
                    FileInfo fi = new FileInfo(b);
                    if (fi.Length > maxLen) maxLen = fi.Length;
                }
                return Math.Round(maxLen / (1024.0 * 1024.0), 1);
            }
            catch
            {
                return 0;
            }
        }

        public static bool ProbeSupportsPlay(string exePath)
        {
            try
            {
                string help = RunProcessCapture(exePath, "--help", 4000);
                return Regex.IsMatch(help, @"(?m)^\s{1,6}play\b");
            }
            catch
            {
                return false;
            }
        }

        public static List<KernelInfo> ScanKernels(string launcherDir)
        {
            List<KernelInfo> list = new List<KernelInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string, string, string> addFile = delegate(string path, string name, string tag)
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
                string full = Path.GetFullPath(path);
                if (seen.Contains(full)) return;
                seen.Add(full);
                FileInfo fi = new FileInfo(full);
                KernelInfo ki = new KernelInfo();
                ki.Name = name;
                ki.ExePath = full;
                ki.SizeMB = Math.Round(fi.Length / (1024.0 * 1024.0), 1);
                ki.Modified = fi.LastWriteTime;
                ki.SourceTag = tag;
                ki.SupportsPlay = ProbeSupportsPlay(full);
                list.Add(ki);
            };

            addFile(Path.Combine(launcherDir, "victory.exe"), "默认内核 (victory.exe)", "builtin");

            string kernelsDir = Path.Combine(launcherDir, "kernels");
            if (Directory.Exists(kernelsDir))
            {
                string[] exes = Directory.GetFiles(kernelsDir, "victory*.exe", SearchOption.AllDirectories);
                Array.Sort(exes, StringComparer.OrdinalIgnoreCase);
                foreach (string exe in exes)
                {
                    string parentName = Path.GetFileName(Path.GetDirectoryName(exe));
                    string fileName = Path.GetFileName(exe);
                    string display = string.IsNullOrWhiteSpace(parentName) ? fileName : (parentName + "/" + fileName);
                    addFile(exe, display, "kernels");
                }
            }
            return list;
        }

        public static List<BgProcessItem> GetCleanableProcesses()
        {
            HashSet<int> gpuPids = new HashSet<int>();
            try
            {
                string raw = RunProcessCapture(
                    "nvidia-smi",
                    "--query-compute-apps=pid,process_name --format=csv,noheader",
                    4000);
                string[] lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string[] parts = line.Split(',');
                    int pid;
                    if (parts.Length >= 1 && int.TryParse(parts[0].Trim(), out pid))
                    {
                        gpuPids.Add(pid);
                    }
                }
            }
            catch { }

            List<BgProcessItem> result = new List<BgProcessItem>();
            int selfPid = Process.GetCurrentProcess().Id;
            Process[] procs = Process.GetProcesses();
            foreach (Process p in procs)
            {
                try
                {
                    if (p.Id <= 4 || p.Id == selfPid) continue;
                    if (IsProtectedProcess(p.ProcessName)) continue;
                    double memMB = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                    bool usesGpu = gpuPids.Contains(p.Id);
                    if (!usesGpu && memMB < 120.0) continue;

                    string exePath = "";
                    try { exePath = p.MainModule != null ? p.MainModule.FileName : ""; } catch { }

                    BgProcessItem item = new BgProcessItem();
                    item.Pid = p.Id;
                    item.Name = p.ProcessName;
                    item.MemoryMB = memMB;
                    item.UsesGpu = usesGpu;
                    item.ExecutablePath = exePath;
                    string lower = p.ProcessName.ToLowerInvariant();
                    item.Recommended = usesGpu && (lower.Contains("edge") || lower.Contains("chrome") || lower.Contains("firefox") || lower.Contains("discord") || lower.Contains("obs") || lower.Contains("steam"));
                    result.Add(item);
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }

            result.Sort(delegate(BgProcessItem a, BgProcessItem b)
            {
                int cmp = b.UsesGpu.CompareTo(a.UsesGpu);
                if (cmp != 0) return cmp;
                return b.MemoryMB.CompareTo(a.MemoryMB);
            });
            return result;
        }

        private static string GetStr(IDictionary dict, string key)
        {
            if (dict == null || !dict.Contains(key) || dict[key] == null) return "";
            return Convert.ToString(dict[key]);
        }

        private static int GetInt(IDictionary dict, string key)
        {
            if (dict == null || !dict.Contains(key) || dict[key] == null) return 0;
            int v;
            if (int.TryParse(Convert.ToString(dict[key]), out v)) return v;
            double d;
            if (double.TryParse(Convert.ToString(dict[key]), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) return (int)Math.Round(d);
            return 0;
        }

        private static double GetDouble(IDictionary dict, string key)
        {
            if (dict == null || !dict.Contains(key) || dict[key] == null) return 0;
            double d;
            if (double.TryParse(Convert.ToString(dict[key]), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) return d;
            return 0;
        }

        public static List<RaceProject> ParseRaceProjectsFromJson(string json)
        {
            List<RaceProject> list = new List<RaceProject>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = 16 * 1024 * 1024;
            object rootObj = ser.DeserializeObject(json);
            IDictionary root = rootObj as IDictionary;
            if (root == null || !root.Contains("projects")) return list;
            IEnumerable arr = root["projects"] as IEnumerable;
            if (arr == null) return list;

            foreach (object obj in arr)
            {
                IDictionary d = obj as IDictionary;
                if (d == null) continue;
                RaceProject rp = new RaceProject();
                rp.Name = GetStr(d, "name");
                rp.Repo = GetStr(d, "repo");
                rp.Stage = GetInt(d, "stage");
                rp.Kind = GetStr(d, "kind");
                rp.Status = GetStr(d, "status");

                IDictionary tested = d.Contains("tested") ? (d["tested"] as IDictionary) : null;
                List<string> gpus = new List<string>();
                if (tested != null && tested.Contains("gpu"))
                {
                    IEnumerable gpuArr = tested["gpu"] as IEnumerable;
                    if (gpuArr != null)
                    {
                        foreach (object g in gpuArr)
                        {
                            string gs = Convert.ToString(g);
                            if (!string.IsNullOrWhiteSpace(gs)) gpus.Add(gs);
                        }
                    }
                }
                rp.TestedGpu = string.Join("/", gpus.ToArray());
                rp.IsNvidia = rp.TestedGpu.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0;

                IDictionary lanes = d.Contains("lanes") ? (d["lanes"] as IDictionary) : null;
                if (lanes != null)
                {
                    IDictionary speed = lanes.Contains("speed") ? (lanes["speed"] as IDictionary) : null;
                    if (speed != null)
                    {
                        rp.SpeedLow = GetDouble(speed, "low");
                        rp.SpeedHigh = GetDouble(speed, "high");
                        rp.SpeedText = GetStr(speed, "text");
                    }
                    IDictionary stab = lanes.Contains("stability") ? (lanes["stability"] as IDictionary) : null;
                    if (stab != null)
                    {
                        rp.StabilityMin = GetInt(stab, "minutes");
                        rp.StabilityText = GetStr(stab, "text");
                    }
                    IDictionary pic = lanes.Contains("picture") ? (lanes["picture"] as IDictionary) : null;
                    if (pic != null)
                    {
                        rp.PictureStep = GetInt(pic, "step");
                        rp.PictureText = GetStr(pic, "text");
                    }
                }

                string combined = (rp.Kind + " " + rp.Status);
                rp.Is8GbFriendly = Regex.IsMatch(combined, @"\b8\s*GB\b|4060|5060|3060|3070|4070", RegexOptions.IgnoreCase);

                double score = rp.Stage * 10.0;
                if (rp.IsNvidia) score += 20.0;
                if (rp.Is8GbFriendly) score += 8.0;
                score += rp.SpeedLow * 1.2;
                score += Math.Min(rp.StabilityMin, 60) * 0.15;
                score += rp.PictureStep * 2.0;
                rp.Score = Math.Round(score, 1);
                list.Add(rp);
            }

            list.Sort(delegate(RaceProject a, RaceProject b)
            {
                return b.Score.CompareTo(a.Score);
            });
            return list;
        }

        public static List<RaceProject> ParseRaceProjects(string jsonPath)
        {
            if (!File.Exists(jsonPath)) return new List<RaceProject>();
            return ParseRaceProjectsFromJson(File.ReadAllText(jsonPath, Encoding.UTF8));
        }

        public static LogReport AnalyzeLog(string logPath)
        {
            LogReport rep = new LogReport();
            rep.FilePath = logPath;
            rep.FileName = Path.GetFileName(logPath);
            FileInfo fi = new FileInfo(logPath);
            rep.Modified = fi.LastWriteTime;
            rep.SizeMB = Math.Round(fi.Length / (1024.0 * 1024.0), 2);
            rep.ConsoleMode = "未知";
            rep.DlssMode = "未知";
            rep.FrameGen = "未知";
            rep.SRes = "默认";

            double sumFps = 0;
            double minFps = double.MaxValue;
            double maxFps = 0;
            double sumGpu = 0;
            double sumCpu = 0;
            int gpuSamples = 0;
            List<string> tail = new List<string>();
            int lineIndex = 0;

            using (FileStream fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    lineIndex++;
                    if (lineIndex <= 5 && line.Contains("switches:"))
                    {
                        Match m;
                        m = Regex.Match(line, @"console=(\S+)");
                        if (m.Success) rep.ConsoleMode = m.Groups[1].Value;
                        m = Regex.Match(line, @"VICTORY_DLSS_MODE=(\S+)");
                        if (m.Success) rep.DlssMode = m.Groups[1].Value;
                        m = Regex.Match(line, @"VICTORY_FRAMEGEN_X=(\d+)");
                        if (m.Success) rep.FrameGen = m.Groups[1].Value + "X";
                        m = Regex.Match(line, @"VICTORY_MENU_S_RES=(\d+)");
                        if (m.Success) rep.SRes = m.Groups[1].Value + "p";
                    }

                    if (line.Contains("Exceeded VRAM budget")) rep.VramExceededCount++;
                    else if (line.Contains("Frame rate over 100.00ms")) rep.Over100MsCount++;
                    else if (line.Contains("will skip the present")) rep.SkippedPresentCount++;
                    else if (line.Contains("E_OUTOFMEMORY")) rep.OutOfMemCount++;

                    if (line.Contains(" fps,") && line.Contains("draws/frame"))
                    {
                        Match mf = Regex.Match(line, @"(\d+\.\d+)\s+fps,\s+(\d+\.\d+)\s+ms/frame\s+\((\d+\.\d+)\s+preparing:.*?;\s+(\d+\.\d+)\s+on the GPU;.*?(\d+)\s+draws/frame");
                        if (mf.Success)
                        {
                            double fps = double.Parse(mf.Groups[1].Value, CultureInfo.InvariantCulture);
                            double cpu = double.Parse(mf.Groups[3].Value, CultureInfo.InvariantCulture);
                            double gpu = double.Parse(mf.Groups[4].Value, CultureInfo.InvariantCulture);
                            int draws = int.Parse(mf.Groups[5].Value, CultureInfo.InvariantCulture);
                            if (draws > 300)
                            {
                                rep.SampleCount++;
                                sumFps += fps;
                                if (fps < minFps) minFps = fps;
                                if (fps > maxFps) maxFps = fps;
                                sumCpu += cpu;
                                sumGpu += gpu;
                                gpuSamples++;
                            }
                        }
                    }

                    if (tail.Count >= 18) tail.RemoveAt(0);
                    tail.Add(line);
                }
            }

            if (rep.SampleCount > 0)
            {
                rep.AvgFps = Math.Round(sumFps / rep.SampleCount, 1);
                rep.MinFps = Math.Round(minFps, 1);
                rep.MaxFps = Math.Round(maxFps, 1);
            }
            if (gpuSamples > 0)
            {
                rep.AvgCpuMs = Math.Round(sumCpu / gpuSamples, 1);
                rep.AvgGpuMs = Math.Round(sumGpu / gpuSamples, 1);
            }

            if (rep.OutOfMemCount > 0 || rep.VramExceededCount > 50)
            {
                rep.Verdict = "显存吃紧/频繁超预算：建议先到「显存腾空」关闭浏览器/后台进程，或改用 360p 档位。";
            }
            else if (rep.Over100MsCount > 10)
            {
                rep.Verdict = "帧生成偶发掉出 100ms 阈值：建议先点「管线预热」或降低后台负载。";
            }
            else
            {
                rep.Verdict = "运行健康：未发现明显爆显存或掉帧告警。";
            }
            rep.TailLines = string.Join(Environment.NewLine, tail.ToArray());
            return rep;
        }

        public static void CleanMenuOverridesInVictorySettings()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string vsPath = Path.Combine(localApp, @"victory\victory-settings.txt");
            if (!File.Exists(vsPath)) return;

            string[] lines = File.ReadAllLines(vsPath, Encoding.UTF8);
            List<string> kept = new List<string>();
            foreach (string raw in lines)
            {
                string t = raw.Trim();
                if (t.StartsWith("VICTORY_MENU_DLSS=", StringComparison.OrdinalIgnoreCase) ||
                    t.StartsWith("VICTORY_MENU_S_RES=", StringComparison.OrdinalIgnoreCase) ||
                    t.StartsWith("VICTORY_MENU_FRAMEGEN=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                kept.Add(raw);
            }
            File.WriteAllLines(vsPath, kept.ToArray(), new UTF8Encoding(false));
        }

        public static string MakeSafeFolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "kernel";
            string s = Regex.Replace(name.Trim(), @"[^A-Za-z0-9._-]", "_");
            if (string.IsNullOrWhiteSpace(s)) return "kernel";
            return s;
        }
    }

    public class HubForm : Form
    {
        private readonly string _launcherDir;
        private readonly string _configPath;
        private HubConfig _cfg;
        private List<KernelInfo> _kernels = new List<KernelInfo>();
        private List<RaceProject> _allRace = new List<RaceProject>();
        private List<RaceProject> _filteredRace = new List<RaceProject>();
        private List<BgProcessItem> _bgProcs = new List<BgProcessItem>();
        private GpuStatus _lastGpu = new GpuStatus();

        private Process _gameProc;
        private Process _warmProc;
        private System.Windows.Forms.Timer _gpuTimer;

        // Top dashboard
        private Label _lblGpuName;
        private Label _lblVramText;
        private ProgressBar _pbVram;
        private Label _lblGpuDetail;
        private Label _lblTdrCache;
        private Label _lblTabCtrlNote;

        // Tab 1
        private ComboBox _cbKernel;
        private TextBox _tbGameDir;
        private TextBox _tbCacheDir;
        private TextBox _tbDataDir;
        private RadioButton _rbSmooth;
        private RadioButton _rbQuality;
        private RadioButton _rbCustom;
        private ComboBox _cbConsole;
        private ComboBox _cbSRes;
        private ComboBox _cbDlss;
        private ComboBox _cbFg;
        private ComboBox _cbFpsCap;
        private Button _btnLaunch;
        private Button _btnWarm;
        private Button _btnStopWarm;
        private Button _btnBackupSave;
        private Button _btnFixTdr;
        private TextBox _tbLog;

        // Tab 2
        private ListView _lvProcs;
        private Label _lblProcSummary;

        // Tab 3
        private ComboBox _cbRaceFilter;
        private ComboBox _cbRaceSource;
        private ListView _lvRace;
        private TextBox _tbRaceDetail;
        private Button _btnPullRelease;

        // Tab 4
        private ListBox _lbLogs;
        private TextBox _tbLogReport;
        private TabControl _tabs;

        private static readonly Color BgDark = Color.FromArgb(22, 25, 32);
        private static readonly Color CardBg = Color.FromArgb(32, 37, 47);
        private static readonly Color InputBg = Color.FromArgb(42, 48, 60);
        private static readonly Color AccentGreen = Color.FromArgb(34, 160, 96);
        private static readonly Color AccentBlue = Color.FromArgb(52, 120, 216);
        private static readonly Color AccentAmber = Color.FromArgb(215, 145, 35);
        private static readonly Color TextMain = Color.FromArgb(236, 240, 246);
        private static readonly Color TextMuted = Color.FromArgb(164, 174, 190);

        public HubForm(string launcherDir)
        {
            _launcherDir = launcherDir;
            _configPath = Path.Combine(_launcherDir, "hub-config.json");
            _cfg = HubConfig.Load(_configPath, _launcherDir);

            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            InitializeUi();
            LoadInitialData();
        }

        private Font MakeFont(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", size, style);
        }

        private Button MakeButton(string text, int x, int y, int w, int h, Color bg)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = bg;
            b.ForeColor = Color.White;
            b.Font = MakeFont(9.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, Color fg, float size, FontStyle style)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.ForeColor = fg;
            l.Font = MakeFont(size, style);
            return l;
        }

        private void InitializeUi()
        {
            Text = "GTA6-Hub · VIctory 开源桌面启动器";
            ClientSize = new Size(1080, 760);
            MinimumSize = new Size(1020, 720);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextMain;
            Font = MakeFont(9.5f, FontStyle.Regular);

            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = 96;
            topPanel.BackColor = CardBg;
            topPanel.Padding = new Padding(14, 10, 14, 10);
            Controls.Add(topPanel);

            _lblGpuName = MakeLabel("显卡检测中...", 16, 10, 520, 24, TextMain, 11f, FontStyle.Bold);
            topPanel.Controls.Add(_lblGpuName);

            _lblGpuDetail = MakeLabel("温度: --  |  占用: --  |  核心频率: --", 16, 38, 520, 20, TextMuted, 9f, FontStyle.Regular);
            topPanel.Controls.Add(_lblGpuDetail);

            _lblTdrCache = MakeLabel("TDR 超时: --  |  预热管线库: --", 16, 62, 560, 20, TextMuted, 9f, FontStyle.Regular);
            topPanel.Controls.Add(_lblTdrCache);

            _lblVramText = MakeLabel("显存占用: -- / -- MB", 590, 12, 470, 22, TextMain, 9.5f, FontStyle.Bold);
            topPanel.Controls.Add(_lblVramText);

            _pbVram = new ProgressBar();
            _pbVram.Location = new Point(590, 40);
            _pbVram.Size = new Size(466, 18);
            _pbVram.Maximum = 8192;
            topPanel.Controls.Add(_pbVram);

            _lblTabCtrlNote = MakeLabel("提示: 启动前建议保持充裕显存余量以减少 PCIe 换页卡顿", 590, 64, 466, 20, TextMuted, 8.5f, FontStyle.Regular);
            topPanel.Controls.Add(_lblTabCtrlNote);

            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Font = MakeFont(10f, FontStyle.Regular);
            Controls.Add(_tabs);
            _tabs.BringToFront();

            TabPage tLaunch = new TabPage("① 启动与调优");
            tLaunch.BackColor = BgDark;
            tLaunch.Padding = new Padding(12);
            BuildLaunchTab(tLaunch);
            _tabs.TabPages.Add(tLaunch);

            TabPage tVram = new TabPage("② 显存腾空 (后台清理)");
            tVram.BackColor = BgDark;
            tVram.Padding = new Padding(12);
            BuildVramTab(tVram);
            _tabs.TabPages.Add(tVram);

            TabPage tRace = new TabPage("③ 社区高分内核榜单");
            tRace.BackColor = BgDark;
            tRace.Padding = new Padding(12);
            BuildRaceTab(tRace);
            _tabs.TabPages.Add(tRace);

            TabPage tDiag = new TabPage("④ 帧率诊断与日志");
            tDiag.BackColor = BgDark;
            tDiag.Padding = new Padding(12);
            BuildDiagTab(tDiag);
            _tabs.TabPages.Add(tDiag);

            _gpuTimer = new System.Windows.Forms.Timer();
            _gpuTimer.Interval = 2500;
            _gpuTimer.Tick += delegate { RefreshGpuAsync(); };
            _gpuTimer.Start();

            FormClosing += delegate
            {
                try { SaveDirsFromUi(); _cfg.Save(_configPath); } catch { }
                try { _gpuTimer.Stop(); } catch { }
            };
        }

        private TextBox AddDirRow(GroupBox gb, string label, int y, string initialVal, string dialogDesc)
        {
            gb.Controls.Add(MakeLabel(label, 14, y + 3, 74, 22, TextMuted, 9f, FontStyle.Regular));
            TextBox tb = new TextBox();
            tb.Text = initialVal;
            tb.Location = new Point(92, y);
            tb.Size = new Size(832, 24);
            tb.BackColor = InputBg;
            tb.ForeColor = TextMain;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Leave += delegate { SaveDirsFromUi(); RefreshGpuAsync(); };
            gb.Controls.Add(tb);

            Button btn = MakeButton("浏览...", 934, y - 1, 80, 26, InputBg);
            btn.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.Description = dialogDesc;
                    if (!string.IsNullOrWhiteSpace(tb.Text) && Directory.Exists(tb.Text))
                    {
                        fbd.SelectedPath = tb.Text;
                    }
                    if (fbd.ShowDialog() == DialogResult.OK)
                    {
                        tb.Text = fbd.SelectedPath;
                        SaveDirsFromUi();
                        RefreshGpuAsync();
                    }
                }
            };
            gb.Controls.Add(btn);
            return tb;
        }

        private void SaveDirsFromUi()
        {
            if (_tbGameDir != null) _cfg.GameDir = _tbGameDir.Text.Trim();
            if (_tbCacheDir != null) _cfg.CacheDir = _tbCacheDir.Text.Trim();
            if (_tbDataDir != null) _cfg.DataDir = _tbDataDir.Text.Trim();
            _cfg.Save(_configPath);
        }

        private void BuildLaunchTab(TabPage page)
        {
            // 1. Kernel Box
            GroupBox gbKernel = new GroupBox();
            gbKernel.Text = "1. 选择运行内核 (victory.exe)";
            gbKernel.ForeColor = TextMain;
            gbKernel.BackColor = CardBg;
            gbKernel.Location = new Point(14, 8);
            gbKernel.Size = new Size(1030, 74);
            page.Controls.Add(gbKernel);

            _cbKernel = new ComboBox();
            _cbKernel.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbKernel.Location = new Point(16, 28);
            _cbKernel.Size = new Size(640, 28);
            _cbKernel.BackColor = InputBg;
            _cbKernel.ForeColor = TextMain;
            _cbKernel.SelectedIndexChanged += delegate
            {
                KernelInfo ki = _cbKernel.SelectedItem as KernelInfo;
                if (ki != null)
                {
                    _cfg.SelectedKernel = ki.ExePath;
                    _cfg.Save(_configPath);
                }
            };
            gbKernel.Controls.Add(_cbKernel);

            Button btnRefKernel = MakeButton("刷新列表", 670, 26, 100, 30, InputBg);
            btnRefKernel.Click += delegate { RefreshKernelsAsync(); };
            gbKernel.Controls.Add(btnRefKernel);

            Button btnImportKernel = MakeButton("导入本地 EXE", 780, 26, 118, 30, AccentBlue);
            btnImportKernel.Click += delegate { ImportLocalKernel(); };
            gbKernel.Controls.Add(btnImportKernel);

            Button btnOpenKernels = MakeButton("内核目录", 908, 26, 104, 30, InputBg);
            btnOpenKernels.Click += delegate
            {
                string kd = Path.Combine(_launcherDir, "kernels");
                Directory.CreateDirectory(kd);
                Process.Start("explorer.exe", kd);
            };
            gbKernel.Controls.Add(btnOpenKernels);

            // 2. Dirs Box
            GroupBox gbDirs = new GroupBox();
            gbDirs.Text = "2. 目录路径设置 (自动保存)";
            gbDirs.ForeColor = TextMain;
            gbDirs.BackColor = CardBg;
            gbDirs.Location = new Point(14, 88);
            gbDirs.Size = new Size(1030, 118);
            page.Controls.Add(gbDirs);

            _tbGameDir = AddDirRow(gbDirs, "游戏目录:", 24, _cfg.GameDir, "选择包含 game_scarlett_master.exe 的游戏目录");
            _tbCacheDir = AddDirRow(gbDirs, "缓存目录:", 54, _cfg.CacheDir, "选择着色器与管线缓存目录");
            _tbDataDir = AddDirRow(gbDirs, "存档目录:", 84, _cfg.DataDir, "选择游戏存档与设置数据目录");

            // 3. Preset Box
            GroupBox gbPreset = new GroupBox();
            gbPreset.Text = "3. 画面与帧生成预设 (使用官方零花屏默认渲染管线)";
            gbPreset.ForeColor = TextMain;
            gbPreset.BackColor = CardBg;
            gbPreset.Location = new Point(14, 212);
            gbPreset.Size = new Size(1030, 126);
            page.Controls.Add(gbPreset);

            _rbSmooth = new RadioButton();
            _rbSmooth.Text = "流畅优先（推荐）：Series S 360p + DLSS UltraPerformance + 3X 帧生成（零花屏高流畅）";
            _rbSmooth.Location = new Point(18, 26);
            _rbSmooth.Size = new Size(990, 24);
            _rbSmooth.ForeColor = Color.FromArgb(130, 235, 175);
            _rbSmooth.CheckedChanged += delegate { if (_rbSmooth.Checked) ApplyPresetToControls("smooth"); };
            gbPreset.Controls.Add(_rbSmooth);

            _rbQuality = new RadioButton();
            _rbQuality.Text = "清晰画质：Series S 540p + DLSS Performance + 2X 帧生成（画面更清晰）";
            _rbQuality.Location = new Point(18, 54);
            _rbQuality.Size = new Size(990, 24);
            _rbQuality.ForeColor = TextMain;
            _rbQuality.CheckedChanged += delegate { if (_rbQuality.Checked) ApplyPresetToControls("quality"); };
            gbPreset.Controls.Add(_rbQuality);

            _rbCustom = new RadioButton();
            _rbCustom.Text = "自定义参数：";
            _rbCustom.Location = new Point(18, 84);
            _rbCustom.Size = new Size(115, 24);
            _rbCustom.ForeColor = TextMain;
            _rbCustom.CheckedChanged += delegate { ToggleCustomControls(); };
            gbPreset.Controls.Add(_rbCustom);

            gbPreset.Controls.Add(MakeLabel("主机:", 140, 87, 44, 20, TextMuted, 9f, FontStyle.Regular));
            _cbConsole = new ComboBox();
            _cbConsole.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbConsole.Items.AddRange(new object[] { "series-s", "series-x" });
            _cbConsole.Location = new Point(185, 84);
            _cbConsole.Size = new Size(105, 26);
            gbPreset.Controls.Add(_cbConsole);

            gbPreset.Controls.Add(MakeLabel("内部分辨率:", 302, 87, 80, 20, TextMuted, 9f, FontStyle.Regular));
            _cbSRes = new ComboBox();
            _cbSRes.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbSRes.Items.AddRange(new object[] { "360", "540", "720" });
            _cbSRes.Location = new Point(385, 84);
            _cbSRes.Size = new Size(76, 26);
            gbPreset.Controls.Add(_cbSRes);

            gbPreset.Controls.Add(MakeLabel("DLSS:", 474, 87, 46, 20, TextMuted, 9f, FontStyle.Regular));
            _cbDlss = new ComboBox();
            _cbDlss.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbDlss.Items.AddRange(new object[] { "ultraperformance", "performance", "balanced", "quality", "off" });
            _cbDlss.Location = new Point(522, 84);
            _cbDlss.Size = new Size(148, 26);
            gbPreset.Controls.Add(_cbDlss);

            gbPreset.Controls.Add(MakeLabel("帧生成:", 682, 87, 54, 20, TextMuted, 9f, FontStyle.Regular));
            _cbFg = new ComboBox();
            _cbFg.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbFg.Items.AddRange(new object[] { "0 (关)", "2X", "3X", "4X", "5X", "6X" });
            _cbFg.Location = new Point(738, 84);
            _cbFg.Size = new Size(86, 26);
            gbPreset.Controls.Add(_cbFg);

            gbPreset.Controls.Add(MakeLabel("帧率上限:", 834, 87, 68, 20, TextMuted, 9f, FontStyle.Regular));
            _cbFpsCap = new ComboBox();
            _cbFpsCap.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbFpsCap.Items.AddRange(new object[] { "1000", "60", "30" });
            _cbFpsCap.Location = new Point(904, 84);
            _cbFpsCap.Size = new Size(80, 26);
            gbPreset.Controls.Add(_cbFpsCap);

            // Action Bar
            _btnLaunch = MakeButton("▶ 启动游戏", 14, 348, 220, 42, AccentGreen);
            _btnLaunch.Font = MakeFont(11f, FontStyle.Bold);
            _btnLaunch.Click += delegate { LaunchGame(); };
            page.Controls.Add(_btnLaunch);

            _btnWarm = MakeButton("⚡ 管线预热", 248, 348, 175, 42, AccentBlue);
            _btnWarm.Click += delegate { StartWarm(); };
            page.Controls.Add(_btnWarm);

            _btnStopWarm = MakeButton("停止预热", 432, 348, 96, 42, InputBg);
            _btnStopWarm.Enabled = false;
            _btnStopWarm.Click += delegate { StopWarm(); };
            page.Controls.Add(_btnStopWarm);

            _btnBackupSave = MakeButton("💾 一键备份存档", 542, 348, 150, 42, InputBg);
            _btnBackupSave.Click += delegate { BackupSaves(); };
            page.Controls.Add(_btnBackupSave);

            _btnFixTdr = MakeButton("🛡 修复 TDR(60s)", 706, 348, 155, 42, AccentAmber);
            _btnFixTdr.Click += delegate { FixTdrDelay(); };
            page.Controls.Add(_btnFixTdr);

            Button btnOpenDir = MakeButton("打开所在目录", 875, 348, 169, 42, InputBg);
            btnOpenDir.Click += delegate { Process.Start("explorer.exe", _launcherDir); };
            page.Controls.Add(btnOpenDir);

            // Log Box
            _tbLog = new TextBox();
            _tbLog.Multiline = true;
            _tbLog.ReadOnly = true;
            _tbLog.ScrollBars = ScrollBars.Vertical;
            _tbLog.BackColor = Color.FromArgb(16, 18, 24);
            _tbLog.ForeColor = Color.FromArgb(205, 220, 235);
            _tbLog.Font = new Font("Consolas", 9.5f);
            _tbLog.Location = new Point(14, 400);
            _tbLog.Size = new Size(1030, 208);
            _tbLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            page.Controls.Add(_tbLog);
        }

        private void BuildVramTab(TabPage page)
        {
            _lblProcSummary = MakeLabel("正在扫描占用显存与高内存的后台进程（系统核心进程与当前启动器受白名单保护）...", 14, 14, 580, 24, TextMain, 9.5f, FontStyle.Bold);
            page.Controls.Add(_lblProcSummary);

            Button btnRefresh = MakeButton("刷新进程", 600, 10, 110, 32, InputBg);
            btnRefresh.Click += delegate { RefreshProcsAsync(); };
            page.Controls.Add(btnRefresh);

            Button btnRecCheck = MakeButton("勾选推荐清理", 720, 10, 130, 32, AccentBlue);
            btnRecCheck.Click += delegate
            {
                foreach (ListViewItem lvi in _lvProcs.Items)
                {
                    BgProcessItem bp = lvi.Tag as BgProcessItem;
                    if (bp != null) lvi.Checked = bp.Recommended;
                }
            };
            page.Controls.Add(btnRecCheck);

            Button btnKill = MakeButton("结束选中释放显存", 860, 10, 184, 32, Color.FromArgb(190, 58, 58));
            btnKill.Click += delegate { KillSelectedProcs(); };
            page.Controls.Add(btnKill);

            _lvProcs = new ListView();
            _lvProcs.Location = new Point(14, 52);
            _lvProcs.Size = new Size(1030, 556);
            _lvProcs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _lvProcs.View = View.Details;
            _lvProcs.FullRowSelect = true;
            _lvProcs.CheckBoxes = true;
            _lvProcs.BackColor = CardBg;
            _lvProcs.ForeColor = TextMain;
            _lvProcs.Columns.Add("进程名", 210);
            _lvProcs.Columns.Add("PID", 75);
            _lvProcs.Columns.Add("GPU 占用", 95);
            _lvProcs.Columns.Add("内存 (MB)", 95);
            _lvProcs.Columns.Add("建议", 120);
            _lvProcs.Columns.Add("路径", 415);
            page.Controls.Add(_lvProcs);
        }

        private void BuildRaceTab(TabPage page)
        {
            page.Controls.Add(MakeLabel("筛选:", 14, 16, 46, 22, TextMuted, 9.5f, FontStyle.Regular));
            _cbRaceFilter = new ComboBox();
            _cbRaceFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbRaceFilter.Items.AddRange(new object[] { "仅 NVIDIA 已测 (推荐)", "NVIDIA 8GB·中端优先", "全部社区项目" });
            _cbRaceFilter.SelectedIndex = 0;
            _cbRaceFilter.Location = new Point(62, 12);
            _cbRaceFilter.Size = new Size(190, 28);
            _cbRaceFilter.SelectedIndexChanged += delegate { ApplyRaceFilter(); };
            page.Controls.Add(_cbRaceFilter);

            page.Controls.Add(MakeLabel("下载源:", 264, 16, 56, 22, TextMuted, 9.5f, FontStyle.Regular));
            _cbRaceSource = new ComboBox();
            _cbRaceSource.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbRaceSource.Items.AddRange(new object[] { "GitHub 官方", "GTA HUB 镜像 (git.gtahub.st)" });
            _cbRaceSource.SelectedIndex = _cfg.MirrorMode ? 1 : 0;
            _cbRaceSource.Location = new Point(322, 12);
            _cbRaceSource.Size = new Size(215, 28);
            _cbRaceSource.SelectedIndexChanged += delegate { _cfg.MirrorMode = (_cbRaceSource.SelectedIndex == 1); _cfg.Save(_configPath); };
            page.Controls.Add(_cbRaceSource);

            Button btnOnline = MakeButton("在线刷新榜单", 550, 10, 128, 32, InputBg);
            btnOnline.Click += delegate { RefreshRaceOnlineAsync(); };
            page.Controls.Add(btnOnline);

            _btnPullRelease = MakeButton("一键拉取预编译内核", 688, 10, 180, 32, AccentGreen);
            _btnPullRelease.Click += delegate { PullSelectedReleaseAsync(); };
            page.Controls.Add(_btnPullRelease);

            Button btnOpenRepo = MakeButton("打开 GitHub 仓库", 878, 10, 166, 32, AccentBlue);
            btnOpenRepo.Click += delegate { OpenSelectedRepo(false); };
            page.Controls.Add(btnOpenRepo);

            _lvRace = new ListView();
            _lvRace.Location = new Point(14, 52);
            _lvRace.Size = new Size(1030, 352);
            _lvRace.View = View.Details;
            _lvRace.FullRowSelect = true;
            _lvRace.BackColor = CardBg;
            _lvRace.ForeColor = TextMain;
            _lvRace.Columns.Add("适配分", 68);
            _lvRace.Columns.Add("Stage", 60);
            _lvRace.Columns.Add("项目名", 160);
            _lvRace.Columns.Add("仓库", 240);
            _lvRace.Columns.Add("实测硬件", 100);
            _lvRace.Columns.Add("实测帧率", 130);
            _lvRace.Columns.Add("稳定性", 80);
            _lvRace.Columns.Add("画面阶段", 160);
            _lvRace.SelectedIndexChanged += delegate { ShowSelectedRaceDetail(); };
            page.Controls.Add(_lvRace);

            _tbRaceDetail = new TextBox();
            _tbRaceDetail.Multiline = true;
            _tbRaceDetail.ReadOnly = true;
            _tbRaceDetail.ScrollBars = ScrollBars.Vertical;
            _tbRaceDetail.BackColor = Color.FromArgb(16, 18, 24);
            _tbRaceDetail.ForeColor = TextMain;
            _tbRaceDetail.Location = new Point(14, 414);
            _tbRaceDetail.Size = new Size(1030, 194);
            _tbRaceDetail.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            page.Controls.Add(_tbRaceDetail);
        }

        private void BuildDiagTab(TabPage page)
        {
            Button btnRefLogs = MakeButton("刷新最近日志", 14, 10, 130, 32, AccentBlue);
            btnRefLogs.Click += delegate { RefreshDiagLogsAsync(); };
            page.Controls.Add(btnRefLogs);

            Button btnOpenLogFile = MakeButton("用记事本打开选中日志", 156, 10, 175, 32, InputBg);
            btnOpenLogFile.Click += delegate
            {
                LogReport rep = _lbLogs.SelectedItem as LogReport;
                if (rep != null && File.Exists(rep.FilePath)) Process.Start("notepad.exe", rep.FilePath);
            };
            page.Controls.Add(btnOpenLogFile);

            Button btnOpenLogDir = MakeButton("打开日志目录", 342, 10, 130, 32, InputBg);
            btnOpenLogDir.Click += delegate
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"victory\logs");
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            };
            page.Controls.Add(btnOpenLogDir);

            _lbLogs = new ListBox();
            _lbLogs.Location = new Point(14, 52);
            _lbLogs.Size = new Size(340, 556);
            _lbLogs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            _lbLogs.BackColor = CardBg;
            _lbLogs.ForeColor = TextMain;
            _lbLogs.DisplayMember = "FileName";
            _lbLogs.SelectedIndexChanged += delegate { ShowSelectedLogReport(); };
            page.Controls.Add(_lbLogs);

            _tbLogReport = new TextBox();
            _tbLogReport.Multiline = true;
            _tbLogReport.ReadOnly = true;
            _tbLogReport.ScrollBars = ScrollBars.Both;
            _tbLogReport.BackColor = Color.FromArgb(16, 18, 24);
            _tbLogReport.ForeColor = Color.FromArgb(205, 225, 240);
            _tbLogReport.Font = new Font("Consolas", 9.5f);
            _tbLogReport.Location = new Point(366, 52);
            _tbLogReport.Size = new Size(678, 556);
            _tbLogReport.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            page.Controls.Add(_tbLogReport);
        }

        private void AppendLog(string msg)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), msg);
                return;
            }
            string line = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, msg);
            _tbLog.AppendText(line + Environment.NewLine);
        }

        private void LoadInitialData()
        {
            if (_cfg.Preset == "quality") _rbQuality.Checked = true;
            else if (_cfg.Preset == "custom") _rbCustom.Checked = true;
            else _rbSmooth.Checked = true;

            SelectComboItem(_cbConsole, _cfg.Console);
            SelectComboItem(_cbSRes, _cfg.SRes.ToString());
            SelectComboItem(_cbDlss, _cfg.Dlss);
            SelectComboItem(_cbFg, _cfg.FrameGen == 0 ? "0 (关)" : (_cfg.FrameGen + "X"));
            SelectComboItem(_cbFpsCap, _cfg.FpsCap.ToString());
            ToggleCustomControls();

            AppendLog(string.Format("GTA6-Hub 已就绪 (CPU 逻辑核心: {0})。", Environment.ProcessorCount));
            AppendLog("提示: 游戏中按 F1 打开实时设置菜单 (支持调整 DLSS 与帧生成倍率)，按 F3 查看帧率监控。");

            RefreshGpuAsync();
            RefreshKernelsAsync();
            RefreshProcsAsync();
            LoadLocalRace();
            RefreshDiagLogsAsync();
        }

        private void SelectComboItem(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (string.Equals(Convert.ToString(cb.Items[i]), val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void ApplyPresetToControls(string preset)
        {
            _cfg.Preset = preset;
            if (preset == "smooth")
            {
                SelectComboItem(_cbConsole, "series-s");
                SelectComboItem(_cbSRes, "360");
                SelectComboItem(_cbDlss, "ultraperformance");
                SelectComboItem(_cbFg, "3X");
                SelectComboItem(_cbFpsCap, "1000");
            }
            else if (preset == "quality")
            {
                SelectComboItem(_cbConsole, "series-s");
                SelectComboItem(_cbSRes, "540");
                SelectComboItem(_cbDlss, "performance");
                SelectComboItem(_cbFg, "2X");
                SelectComboItem(_cbFpsCap, "1000");
            }
            ToggleCustomControls();
            _cfg.Save(_configPath);
        }

        private void ToggleCustomControls()
        {
            bool en = _rbCustom.Checked;
            if (en) _cfg.Preset = "custom";
            _cbConsole.Enabled = en;
            _cbSRes.Enabled = en;
            _cbDlss.Enabled = en;
            _cbFg.Enabled = en;
            _cbFpsCap.Enabled = en;
        }

        private void RefreshGpuAsync()
        {
            string cacheDir = _tbCacheDir != null ? _tbCacheDir.Text.Trim() : _cfg.CacheDir;
            ThreadPool.QueueUserWorkItem(delegate
            {
                GpuStatus st = CoreServices.QueryGpuStatus(cacheDir);
                _lastGpu = st;
                if (IsDisposed) return;
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (st.Available)
                        {
                            _lblGpuName.Text = st.Name;
                            _lblGpuDetail.Text = string.Format("温度: {0}°C   |   GPU 利用率: {1}%   |   核心频率: {2} MHz", st.TempC, st.UtilPct, st.ClockMHz);
                            _lblVramText.Text = string.Format("显存已用: {0} / {1} MB (剩余 {2} MB)", st.UsedMB, st.TotalMB, Math.Max(0, st.TotalMB - st.UsedMB));
                            _pbVram.Maximum = Math.Max(1024, st.TotalMB);
                            _pbVram.Value = Math.Min(_pbVram.Maximum, Math.Max(0, st.UsedMB));
                            int warnMB = CoreServices.GetVramWarningThresholdMB(st.TotalMB);
                            _lblVramText.ForeColor = st.UsedMB > (st.TotalMB * 0.65)
                                ? Color.FromArgb(255, 110, 110)
                                : (st.UsedMB > warnMB ? Color.FromArgb(255, 200, 90) : Color.FromArgb(130, 235, 175));
                        }
                        else
                        {
                            _lblGpuName.Text = st.Name;
                        }
                        string tdrNote = st.TdrDelay >= 60 ? (st.TdrDelay + "s (正常)") : (st.TdrDelay + "s (偏低，建议修复为 60s)");
                        _lblTdrCache.Text = string.Format("TDR 超时: {0}   |   已预热管线库: {1:F1} MB", tdrNote, st.PipelineCacheMB);
                    }));
                }
                catch { }
            });
        }

        private void RefreshKernelsAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<KernelInfo> list = CoreServices.ScanKernels(_launcherDir);
                if (IsDisposed) return;
                BeginInvoke(new Action(delegate
                {
                    _kernels = list;
                    _cbKernel.Items.Clear();
                    int selIdx = 0;
                    for (int i = 0; i < _kernels.Count; i++)
                    {
                        _cbKernel.Items.Add(_kernels[i]);
                        if (string.Equals(_kernels[i].ExePath, _cfg.SelectedKernel, StringComparison.OrdinalIgnoreCase))
                        {
                            selIdx = i;
                        }
                    }
                    if (_cbKernel.Items.Count > 0) _cbKernel.SelectedIndex = selIdx;
                    AppendLog(string.Format("已扫描本地内核 {0} 个 (可将其他社区 victory.exe 放入 kernels 目录或点击导入)。", _kernels.Count));
                }));
            });
        }

        private void ImportLocalKernel()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "victory 可执行文件 (*.exe)|*.exe";
                ofd.Title = "选择 victory.exe 内核文件";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                string folderName = CoreServices.MakeSafeFolderName(Path.GetFileNameWithoutExtension(ofd.FileName) + "_" + DateTime.Now.ToString("MMdd_HHmm"));
                string destDir = Path.Combine(_launcherDir, @"kernels\" + folderName);
                Directory.CreateDirectory(destDir);
                string destExe = Path.Combine(destDir, "victory.exe");
                File.Copy(ofd.FileName, destExe, true);
                _cfg.SelectedKernel = destExe;
                _cfg.Save(_configPath);
                AppendLog("已导入新内核至: " + destExe);
                RefreshKernelsAsync();
            }
        }

        private void LaunchGame()
        {
            SaveDirsFromUi();
            if (_warmProc != null && !_warmProc.HasExited)
            {
                MessageBox.Show("管线预热正在进行中，请先等待预热完成或点击停止。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Process[] existing = Process.GetProcessesByName("victory");
            if (existing.Length > 0)
            {
                MessageBox.Show(string.Format("检测到已有 victory.exe 在运行 (PID={0})，请先关闭后再启动，避免 0x80070005 文件锁冲突。", existing[0].Id), "防多开拦截", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            KernelInfo ki = _cbKernel.SelectedItem as KernelInfo;
            if (ki == null || !File.Exists(ki.ExePath))
            {
                MessageBox.Show("未找到可用的 victory.exe 内核。请把 victory.exe 放到启动器同级目录或 kernels\\ 子目录，或在「③ 社区高分内核榜单」中拉取预编译内核。", "缺少内核", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(_cfg.GameDir) || !File.Exists(Path.Combine(_cfg.GameDir, "game_scarlett_master.exe")))
            {
                MessageBox.Show("请先在「2. 目录路径设置」中选择包含 game_scarlett_master.exe 的游戏目录。", "缺少游戏目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string gameExe = Path.Combine(_cfg.GameDir, "game_scarlett_master.exe");

            if (_lastGpu.Available)
            {
                int warnMB = CoreServices.GetVramWarningThresholdMB(_lastGpu.TotalMB);
                if (_lastGpu.UsedMB > warnMB)
                {
                    DialogResult dr = MessageBox.Show(
                        string.Format("检测到当前开机后台已占用 {0} MB 显存 (显卡总显存 {1} MB，剩余约 {2} MB)。\r\n建议先到「② 显存腾空」清理浏览器/后台软件再启动，以减少显存换页卡顿。\r\n\r\n是否先去清理后台显存？\r\n[是] 去清理显存   [否] 直接启动游戏", _lastGpu.UsedMB, _lastGpu.TotalMB, Math.Max(0, _lastGpu.TotalMB - _lastGpu.UsedMB)),
                        "显存余量提醒", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);
                    if (dr == DialogResult.Yes)
                    {
                        _tabs.SelectedIndex = 1;
                        RefreshProcsAsync();
                        return;
                    }
                    if (dr == DialogResult.Cancel) return;
                }
            }

            _cfg.Console = Convert.ToString(_cbConsole.SelectedItem);
            int sres;
            _cfg.SRes = int.TryParse(Convert.ToString(_cbSRes.SelectedItem), out sres) ? sres : 360;
            _cfg.Dlss = Convert.ToString(_cbDlss.SelectedItem);
            string fgText = Convert.ToString(_cbFg.SelectedItem);
            _cfg.FrameGen = fgText.StartsWith("0") ? 0 : int.Parse(fgText.Substring(0, 1));
            int fpsCap;
            _cfg.FpsCap = int.TryParse(Convert.ToString(_cbFpsCap.SelectedItem), out fpsCap) ? fpsCap : 1000;
            _cfg.Save(_configPath);

            try { CoreServices.CleanMenuOverridesInVictorySettings(); } catch { }

            List<string> args = new List<string>();
            if (ki.SupportsPlay)
            {
                args.Add("play");
                args.Add("\"" + gameExe + "\"");
                if (_cfg.Console == "series-s") args.Add("--series-s");
                args.Add("--dlss");
                args.Add(_cfg.Dlss);
                if (_cfg.FrameGen > 0)
                {
                    args.Add("--framegen");
                    args.Add(_cfg.FrameGen.ToString());
                    args.Add("--fg-type");
                    args.Add("auto");
                }
                args.Add("--fps");
                args.Add(_cfg.FpsCap.ToString());
                if (_cfg.Console == "series-s")
                {
                    args.Add("--set");
                    args.Add("VICTORY_MENU_S_RES=" + _cfg.SRes);
                }
                args.Add("--set");
                args.Add("VICTORY_LOG=warn");
            }
            else
            {
                args.Add("run");
                args.Add("\"" + gameExe + "\"");
                args.Add("--execute");
                args.Add("--console");
                args.Add(_cfg.Console);
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = ki.ExePath;
            psi.Arguments = string.Join(" ", args.ToArray());
            psi.WorkingDirectory = Path.GetDirectoryName(ki.ExePath);
            psi.UseShellExecute = false;
            psi.EnvironmentVariables["VICTORY_GAME_DIR"] = _cfg.GameDir;
            if (!string.IsNullOrWhiteSpace(_cfg.CacheDir)) psi.EnvironmentVariables["VICTORY_CACHE_DIR"] = _cfg.CacheDir;
            if (!string.IsNullOrWhiteSpace(_cfg.DataDir)) psi.EnvironmentVariables["VICTORY_DATA_DIR"] = _cfg.DataDir;

            string slDir = CoreServices.FindStreamlineDir(Path.GetDirectoryName(ki.ExePath), _launcherDir);
            if (!string.IsNullOrEmpty(slDir)) psi.EnvironmentVariables["VICTORY_STREAMLINE_DIR"] = slDir;

            string adapterShort = CoreServices.ExtractNvidiaAdapterShortName(_lastGpu.Available ? _lastGpu.Name : "");
            if (!string.IsNullOrEmpty(adapterShort)) psi.EnvironmentVariables["VICTORY_ADAPTER"] = adapterShort;

            AppendLog("启动内核: " + ki.ExePath);
            AppendLog("启动参数: " + psi.Arguments);

            try
            {
                _gameProc = Process.Start(psi);
                _btnLaunch.Enabled = false;
                _btnLaunch.Text = "游戏运行中...";
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try { _gameProc.WaitForExit(); } catch { }
                    if (IsDisposed) return;
                    BeginInvoke(new Action(delegate
                    {
                        _btnLaunch.Enabled = true;
                        _btnLaunch.Text = "▶ 启动游戏";
                        AppendLog(string.Format("游戏已退出 (退出码 {0})，正在刷新诊断日志...", _gameProc != null ? _gameProc.ExitCode : 0));
                        RefreshDiagLogsAsync();
                    }));
                });
            }
            catch (Exception ex)
            {
                AppendLog("启动失败: " + ex.Message);
                MessageBox.Show("启动失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StartWarm()
        {
            SaveDirsFromUi();
            KernelInfo ki = _cbKernel.SelectedItem as KernelInfo;
            if (ki == null || !File.Exists(ki.ExePath))
            {
                MessageBox.Show("请先选择有效的 victory.exe 内核文件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_warmProc != null && !_warmProc.HasExited) return;

            int jobs = CoreServices.ComputeWarmJobs(_lastGpu.Available ? _lastGpu.TotalMB : 0, Environment.ProcessorCount);

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = ki.ExePath;
            psi.Arguments = string.Format("warm --used --jobs {0}", jobs);
            psi.WorkingDirectory = Path.GetDirectoryName(ki.ExePath);
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;
            if (!string.IsNullOrWhiteSpace(_cfg.GameDir)) psi.EnvironmentVariables["VICTORY_GAME_DIR"] = _cfg.GameDir;
            if (!string.IsNullOrWhiteSpace(_cfg.CacheDir)) psi.EnvironmentVariables["VICTORY_CACHE_DIR"] = _cfg.CacheDir;
            if (!string.IsNullOrWhiteSpace(_cfg.DataDir)) psi.EnvironmentVariables["VICTORY_DATA_DIR"] = _cfg.DataDir;
            string adapterShort = CoreServices.ExtractNvidiaAdapterShortName(_lastGpu.Available ? _lastGpu.Name : "");
            if (!string.IsNullOrEmpty(adapterShort)) psi.EnvironmentVariables["VICTORY_ADAPTER"] = adapterShort;
            psi.EnvironmentVariables["VICTORY_LOG"] = "warn";

            AppendLog(string.Format("开始预热管线缓存 ({0})...", psi.Arguments));
            _btnWarm.Enabled = false;
            _btnStopWarm.Enabled = true;
            _warmProc = new Process();
            _warmProc.StartInfo = psi;
            _warmProc.EnableRaisingEvents = true;
            _warmProc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (!string.IsNullOrWhiteSpace(e.Data)) AppendLog("[warm] " + e.Data); };
            _warmProc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (!string.IsNullOrWhiteSpace(e.Data)) AppendLog("[warm] " + e.Data); };
            _warmProc.Exited += delegate
            {
                if (IsDisposed) return;
                BeginInvoke(new Action(delegate
                {
                    _btnWarm.Enabled = true;
                    _btnStopWarm.Enabled = false;
                    AppendLog("管线缓存预热结束。");
                    RefreshGpuAsync();
                }));
            };
            _warmProc.Start();
            _warmProc.BeginOutputReadLine();
            _warmProc.BeginErrorReadLine();
        }

        private void StopWarm()
        {
            try
            {
                if (_warmProc != null && !_warmProc.HasExited)
                {
                    _warmProc.Kill();
                    AppendLog("已请求停止管线预热。");
                }
            }
            catch { }
        }

        private void BackupSaves()
        {
            SaveDirsFromUi();
            if (string.IsNullOrWhiteSpace(_cfg.DataDir) || !Directory.Exists(_cfg.DataDir))
            {
                MessageBox.Show("找不到存档目录: " + _cfg.DataDir, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string[] saveDirs = Directory.GetDirectories(_cfg.DataDir, "saves", SearchOption.AllDirectories);
            string targetToZip = saveDirs.Length > 0 ? saveDirs[0] : _cfg.DataDir;
            string bakRoot = Path.Combine(_launcherDir, "save-backups");
            Directory.CreateDirectory(bakRoot);
            string zipPath = Path.Combine(bakRoot, "saves-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip");
            ZipFile.CreateFromDirectory(targetToZip, zipPath);
            AppendLog("存档已压缩备份至: " + zipPath);
            MessageBox.Show("存档已安全备份至:\r\n" + zipPath, "备份完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void FixTdrDelay()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "cmd.exe";
                psi.Arguments = "/c reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers\" /v TdrDelay /t REG_DWORD /d 60 /f && reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers\" /v TdrDdiDelay /t REG_DWORD /d 60 /f";
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process p = Process.Start(psi);
                if (p != null) p.WaitForExit();
                RefreshGpuAsync();
                AppendLog("已申请写入 TdrDelay=60 与 TdrDdiDelay=60 (若已确认 UAC 则生效)。");
            }
            catch (Exception ex)
            {
                AppendLog("TDR 修复已取消或失败: " + ex.Message);
            }
        }

        private void RefreshProcsAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<BgProcessItem> list = CoreServices.GetCleanableProcesses();
                if (IsDisposed) return;
                BeginInvoke(new Action(delegate
                {
                    _bgProcs = list;
                    _lvProcs.Items.Clear();
                    int gpuCount = 0;
                    foreach (BgProcessItem bp in _bgProcs)
                    {
                        if (bp.UsesGpu) gpuCount++;
                        ListViewItem lvi = new ListViewItem(bp.Name);
                        lvi.SubItems.Add(bp.Pid.ToString());
                        lvi.SubItems.Add(bp.UsesGpu ? "占用中" : "否");
                        lvi.SubItems.Add(bp.MemoryMB.ToString("F0"));
                        lvi.SubItems.Add(bp.Recommended ? "推荐关闭" : "按需");
                        lvi.SubItems.Add(bp.ExecutablePath);
                        lvi.Tag = bp;
                        lvi.Checked = bp.Recommended;
                        if (bp.UsesGpu) lvi.ForeColor = Color.FromArgb(255, 200, 100);
                        _lvProcs.Items.Add(lvi);
                    }
                    _lblProcSummary.Text = string.Format("共发现 {0} 个可清理后台进程（其中 {1} 个正在占用 NVIDIA 显卡显存）。系统核心进程已自动隐藏保护。", _bgProcs.Count, gpuCount);
                }));
            });
        }

        private void KillSelectedProcs()
        {
            List<BgProcessItem> targets = new List<BgProcessItem>();
            foreach (ListViewItem lvi in _lvProcs.CheckedItems)
            {
                BgProcessItem bp = lvi.Tag as BgProcessItem;
                if (bp != null && !CoreServices.IsProtectedProcess(bp.Name)) targets.Add(bp);
            }
            if (targets.Count == 0)
            {
                MessageBox.Show("请先勾选需要关闭的进程。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(string.Format("确定结束选中的 {0} 个后台进程以释放显存吗？请先保存好其中未保存的工作。", targets.Count), "确认释放显存", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            int killed = 0;
            foreach (BgProcessItem bp in targets)
            {
                try
                {
                    Process p = Process.GetProcessById(bp.Pid);
                    p.Kill();
                    killed++;
                }
                catch { }
            }
            AppendLog(string.Format("已结束 {0}/{1} 个高占用后台进程，正在刷新显存状态...", killed, targets.Count));
            RefreshProcsAsync();
            RefreshGpuAsync();
        }

        private void LoadLocalRace()
        {
            string raceFile = Path.Combine(_launcherDir, "race-cache.json");
            if (File.Exists(raceFile))
            {
                _allRace = CoreServices.ParseRaceProjects(raceFile);
                ApplyRaceFilter();
            }
            else
            {
                RefreshRaceOnlineAsync();
            }
        }

        private void RefreshRaceOnlineAsync()
        {
            AppendLog("正在从社区榜单拉取最新数据...");
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (WebClient wc = new WebClient())
                    {
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString("https://vuyp.github.io/gta6-pc-race/src/data.json");
                        if (!string.IsNullOrWhiteSpace(json) && json.Contains("projects"))
                        {
                            string raceFile = Path.Combine(_launcherDir, "race-cache.json");
                            File.WriteAllText(raceFile, json, Encoding.UTF8);
                            List<RaceProject> parsed = CoreServices.ParseRaceProjectsFromJson(json);
                            if (IsDisposed) return;
                            BeginInvoke(new Action(delegate
                            {
                                _allRace = parsed;
                                ApplyRaceFilter();
                                AppendLog(string.Format("社区榜单刷新成功，共 {0} 个项目。", _allRace.Count));
                            }));
                        }
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("在线刷新榜单失败 (离线环境可忽略): " + ex.Message);
                }
            });
        }

        private void ApplyRaceFilter()
        {
            _filteredRace.Clear();
            int mode = _cbRaceFilter.SelectedIndex;
            foreach (RaceProject rp in _allRace)
            {
                if (mode == 0 && !rp.IsNvidia) continue;
                if (mode == 1 && !(rp.IsNvidia && rp.Is8GbFriendly)) continue;
                _filteredRace.Add(rp);
            }
            _lvRace.Items.Clear();
            foreach (RaceProject rp in _filteredRace)
            {
                ListViewItem lvi = new ListViewItem(rp.Score.ToString("F1"));
                lvi.SubItems.Add("S" + rp.Stage);
                lvi.SubItems.Add(rp.Name);
                lvi.SubItems.Add(rp.Repo);
                lvi.SubItems.Add(string.IsNullOrEmpty(rp.TestedGpu) ? "-" : rp.TestedGpu);
                string fps = rp.SpeedLow > 0 ? string.Format("{0}-{1} fps", rp.SpeedLow, rp.SpeedHigh) : "-";
                lvi.SubItems.Add(fps);
                lvi.SubItems.Add(rp.StabilityMin > 0 ? (rp.StabilityMin + "m") : "-");
                lvi.SubItems.Add(string.IsNullOrEmpty(rp.PictureText) ? "-" : rp.PictureText);
                lvi.Tag = rp;
                if (rp.IsNvidia && rp.Is8GbFriendly) lvi.ForeColor = Color.FromArgb(130, 235, 175);
                _lvRace.Items.Add(lvi);
            }
            if (_lvRace.Items.Count > 0) _lvRace.Items[0].Selected = true;
        }

        private void ShowSelectedRaceDetail()
        {
            if (_lvRace.SelectedItems.Count == 0) return;
            RaceProject rp = _lvRace.SelectedItems[0].Tag as RaceProject;
            if (rp == null) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("项目名称: {0}   |   仓库: {1}   |   Stage {2}   |   综合适配分: {3:F1}", rp.Name, rp.Repo, rp.Stage, rp.Score));
            sb.AppendLine(string.Format("测试显卡: {0}   |   8GB/中端卡实测记录: {1}", rp.TestedGpu, rp.Is8GbFriendly ? "是" : "未明确标注"));
            sb.AppendLine(string.Format("速度表现: {0}", string.IsNullOrEmpty(rp.SpeedText) ? "暂无" : rp.SpeedText));
            sb.AppendLine(string.Format("稳定性: {0}", string.IsNullOrEmpty(rp.StabilityText) ? "暂无" : rp.StabilityText));
            sb.AppendLine(string.Format("画面状态: {0}", string.IsNullOrEmpty(rp.PictureText) ? "暂无" : rp.PictureText));
            sb.AppendLine("项目简介: " + rp.Kind);
            sb.AppendLine("详细说明: " + rp.Status);
            _tbRaceDetail.Text = sb.ToString();
        }

        private void OpenSelectedRepo(bool releases)
        {
            if (_lvRace.SelectedItems.Count == 0) return;
            RaceProject rp = _lvRace.SelectedItems[0].Tag as RaceProject;
            if (rp == null || string.IsNullOrWhiteSpace(rp.Repo))
            {
                MessageBox.Show("该项目未提供公开仓库地址。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string url;
            if (_cbRaceSource.SelectedIndex == 1)
            {
                url = "https://git.gtahub.st/github/" + rp.Repo.Replace("/", "--") + (releases ? "/releases" : "");
            }
            else
            {
                url = "https://github.com/" + rp.Repo + (releases ? "/releases" : "");
            }
            Process.Start(url);
        }

        private void PullSelectedReleaseAsync()
        {
            if (_lvRace.SelectedItems.Count == 0) return;
            RaceProject rp = _lvRace.SelectedItems[0].Tag as RaceProject;
            if (rp == null || string.IsNullOrWhiteSpace(rp.Repo))
            {
                MessageBox.Show("该项目未公开仓库，无法自动拉取。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool useMirror = (_cbRaceSource.SelectedIndex == 1);
            string apiUrl = useMirror
                ? string.Format("https://git.gtahub.st/api/v1/repos/github/{0}/releases/latest", rp.Repo.Replace("/", "--"))
                : string.Format("https://api.github.com/repos/{0}/releases/latest", rp.Repo);

            _btnPullRelease.Enabled = false;
            _btnPullRelease.Text = "正在检查 Release...";
            AppendLog("正在检查最新预编译 Release: " + apiUrl);

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (WebClient wc = new WebClient())
                    {
                        wc.Encoding = Encoding.UTF8;
                        wc.Headers.Add("User-Agent", "GTA6-Hub-Launcher");
                        string json = wc.DownloadString(apiUrl);
                        JavaScriptSerializer ser = new JavaScriptSerializer();
                        IDictionary rel = ser.DeserializeObject(json) as IDictionary;
                        IEnumerable assets = (rel != null && rel.Contains("assets")) ? (rel["assets"] as IEnumerable) : null;

                        string assetUrl = "";
                        string assetName = "";
                        if (assets != null)
                        {
                            foreach (object ao in assets)
                            {
                                IDictionary ad = ao as IDictionary;
                                if (ad == null) continue;
                                string an = Convert.ToString(ad["name"]);
                                string dl = Convert.ToString(ad["browser_download_url"]);
                                if (string.IsNullOrEmpty(an) || string.IsNullOrEmpty(dl)) continue;
                                string lower = an.ToLowerInvariant();
                                if (lower.EndsWith(".zip") || lower.EndsWith(".exe"))
                                {
                                    if (lower.Contains("win") || lower.Contains("x64") || lower.Contains("victory") || string.IsNullOrEmpty(assetUrl))
                                    {
                                        assetUrl = dl;
                                        assetName = an;
                                        if (lower.Contains("win") || lower.Contains("x64")) break;
                                    }
                                }
                            }
                        }

                        if (string.IsNullOrEmpty(assetUrl))
                        {
                            BeginInvoke(new Action(delegate
                            {
                                _btnPullRelease.Enabled = true;
                                _btnPullRelease.Text = "一键拉取预编译内核";
                                if (MessageBox.Show(string.Format("项目 {0} 最新 Release 中没有找到 Windows 预编译 (.zip/.exe) 附件。\r\n\r\n是否打开浏览器查看该项目的 Releases 页面？", rp.Name), "暂无预编译附件", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                                {
                                    OpenSelectedRepo(true);
                                }
                            }));
                            return;
                        }

                        AppendLog("正在下载内核包: " + assetName);
                        string tmpDir = Path.Combine(Path.GetTempPath(), "gta6_pull_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                        Directory.CreateDirectory(tmpDir);
                        string tmpFile = Path.Combine(tmpDir, assetName);
                        wc.DownloadFile(assetUrl, tmpFile);

                        string targetDir = Path.Combine(_launcherDir, @"kernels\" + CoreServices.MakeSafeFolderName(rp.Name));
                        Directory.CreateDirectory(targetDir);

                        if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            File.Copy(tmpFile, Path.Combine(targetDir, "victory.exe"), true);
                        }
                        else
                        {
                            string extDir = Path.Combine(tmpDir, "extract");
                            ZipFile.ExtractToDirectory(tmpFile, extDir);
                            string[] exes = Directory.GetFiles(extDir, "victory*.exe", SearchOption.AllDirectories);
                            if (exes.Length == 0) exes = Directory.GetFiles(extDir, "*.exe", SearchOption.AllDirectories);
                            if (exes.Length == 0) throw new Exception("压缩包内未找到可执行文件 (.exe)");

                            string exeSrcDir = Path.GetDirectoryName(exes[0]);
                            File.Copy(exes[0], Path.Combine(targetDir, "victory.exe"), true);
                            foreach (string dll in Directory.GetFiles(exeSrcDir, "*.dll"))
                            {
                                File.Copy(dll, Path.Combine(targetDir, Path.GetFileName(dll)), true);
                            }
                        }

                        try { Directory.Delete(tmpDir, true); } catch { }

                        BeginInvoke(new Action(delegate
                        {
                            _btnPullRelease.Enabled = true;
                            _btnPullRelease.Text = "一键拉取预编译内核";
                            _cfg.SelectedKernel = Path.Combine(targetDir, "victory.exe");
                            _cfg.Save(_configPath);
                            RefreshKernelsAsync();
                            AppendLog("内核已部署到: " + targetDir);
                            MessageBox.Show("拉取成功！已部署到内核列表并自动选中，可回到「① 启动与调优」直接试跑体验。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }));
                    }
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(delegate
                    {
                        _btnPullRelease.Enabled = true;
                        _btnPullRelease.Text = "一键拉取预编译内核";
                        AppendLog("拉取内核失败: " + ex.Message);
                        if (MessageBox.Show("自动拉取失败: " + ex.Message + "\r\n\r\n是否打开浏览器查看该项目的 Releases 页面手动下载？", "拉取失败", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                        {
                            OpenSelectedRepo(true);
                        }
                    }));
                }
            });
        }

        private void RefreshDiagLogsAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"victory\logs");
                List<LogReport> list = new List<LogReport>();
                if (Directory.Exists(dir))
                {
                    FileInfo[] files = new DirectoryInfo(dir).GetFiles("*.log");
                    Array.Sort(files, delegate(FileInfo a, FileInfo b) { return b.LastWriteTime.CompareTo(a.LastWriteTime); });
                    int count = Math.Min(20, files.Length);
                    for (int i = 0; i < count; i++)
                    {
                        try { list.Add(CoreServices.AnalyzeLog(files[i].FullName)); } catch { }
                    }
                }
                if (IsDisposed) return;
                BeginInvoke(new Action(delegate
                {
                    _lbLogs.Items.Clear();
                    foreach (LogReport r in list) _lbLogs.Items.Add(r);
                    if (_lbLogs.Items.Count > 0) _lbLogs.SelectedIndex = 0;
                }));
            });
        }

        private void ShowSelectedLogReport()
        {
            LogReport r = _lbLogs.SelectedItem as LogReport;
            if (r == null) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("日志文件: " + r.FileName + "  (" + r.SizeMB.ToString("F2") + " MB, " + r.Modified.ToString("yyyy-MM-dd HH:mm:ss") + ")");
            sb.AppendLine(string.Format("运行配置: Console={0}  |  内部分辨率={1}  |  DLSS={2}  |  帧生成={3}", r.ConsoleMode, r.SRes, r.DlssMode, r.FrameGen));
            if (r.SampleCount > 0)
            {
                sb.AppendLine(string.Format("原生基础帧率 ({0} 个局内采样): 平均 {1:F1} FPS  (最低 {2:F1} / 最高 {3:F1})", r.SampleCount, r.AvgFps, r.MinFps, r.MaxFps));
                sb.AppendLine(string.Format("平均耗时分布: CPU 准备 {0:F1} ms  |  GPU 渲染 {1:F1} ms", r.AvgCpuMs, r.AvgGpuMs));
            }
            else
            {
                sb.AppendLine("原生基础帧率: 日志未打印局内帧采样 (或已设为仅 warn 日志级别)");
            }
            sb.AppendLine(string.Format("异常计数: 爆显存={0} 次  |  >100ms 掉帧={1} 次  |  跳过呈现={2} 次  |  OOM={3} 次",
                r.VramExceededCount, r.Over100MsCount, r.SkippedPresentCount, r.OutOfMemCount));
            sb.AppendLine("诊断结论: " + r.Verdict);
            sb.AppendLine(new string('-', 72));
            sb.AppendLine("日志尾部 (最后 18 行):");
            sb.AppendLine(r.TailLines);
            _tbLogReport.Text = sb.ToString();
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            string launcherDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                return RunSelfTest(launcherDir);
            }

            try { NativeMethods.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new HubForm(launcherDir));
            return 0;
        }

        private static int RunSelfTest(string launcherDir)
        {
            try { NativeMethods.AttachConsole(-1); } catch { }
            StringBuilder report = new StringBuilder();
            bool ok = true;

            try
            {
                string tmpDir = Path.Combine(Path.GetTempPath(), "gta6_hub_ci_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(tmpDir);
                string cfgPath = Path.Combine(tmpDir, "hub-config.json");
                HubConfig cfg = HubConfig.Load(cfgPath, launcherDir);
                cfg.Save(cfgPath);
                HubConfig cfgReloaded = HubConfig.Load(cfgPath, launcherDir);
                bool cfgOk = (cfgReloaded.SRes == 360 && cfgReloaded.FrameGen == 3);
                report.AppendLine(string.Format("[{0}] HubConfig Load/Save: SRes={1}, FrameGen={2}", cfgOk ? "PASS" : "FAIL", cfgReloaded.SRes, cfgReloaded.FrameGen));
                if (!cfgOk) ok = false;
                try { Directory.Delete(tmpDir, true); } catch { }

                GpuStatus gpu = CoreServices.QueryGpuStatus(cfg.CacheDir);
                report.AppendLine(string.Format("[PASS] GPU Probe: Available={0}, Name={1}, VRAM={2}/{3} MB, TDR={4}s",
                    gpu.Available, gpu.Name, gpu.UsedMB, gpu.TotalMB, gpu.TdrDelay));

                string adapterShort = CoreServices.ExtractNvidiaAdapterShortName("NVIDIA GeForce RTX 4070 Laptop GPU");
                int warn8g = CoreServices.GetVramWarningThresholdMB(8192);
                int jobs8g = CoreServices.ComputeWarmJobs(8192, 16);
                bool dynOk = (adapterShort == "RTX 4070 Laptop") && (warn8g == 2048) && (jobs8g == 4);
                report.AppendLine(string.Format("[{0}] Dynamic GPU/CPU Rules: Adapter={1}, Warn8G={2}MB, WarmJobs={3}",
                    dynOk ? "PASS" : "FAIL", adapterShort, warn8g, jobs8g));
                if (!dynOk) ok = false;

                string sampleRace = "{\"projects\":[{\"name\":\"SampleNV\",\"repo\":\"owner/repo\",\"stage\":6,\"kind\":\"8GB NVIDIA test\",\"status\":\"runs on 8 GB card\",\"tested\":{\"gpu\":[\"NVIDIA\"]},\"lanes\":{\"speed\":{\"low\":24,\"high\":28,\"text\":\"24-28 fps\"},\"stability\":{\"minutes\":30,\"text\":\"30m\"},\"picture\":{\"step\":3,\"text\":\"clean\"}}}]}";
                List<RaceProject> race = CoreServices.ParseRaceProjectsFromJson(sampleRace);
                bool raceOk = (race.Count == 1 && race[0].IsNvidia && race[0].Is8GbFriendly && race[0].Score > 100);
                report.AppendLine(string.Format("[{0}] Race JSON Parser: Count={1}, Score={2:F1}",
                    raceOk ? "PASS" : "FAIL", race.Count, race.Count > 0 ? race[0].Score : 0));
                if (!raceOk) ok = false;

                bool pProtected = CoreServices.IsProtectedProcess("explorer") && CoreServices.IsProtectedProcess("svchost") && CoreServices.IsProtectedProcess("victory") && CoreServices.IsProtectedProcess("GTA6-Hub");
                bool pCleanable = !CoreServices.IsProtectedProcess("msedge") && !CoreServices.IsProtectedProcess("chrome");
                string safeFolder = CoreServices.MakeSafeFolderName("VI-BR-PORT/test:v1");
                bool secOk = pProtected && pCleanable && (safeFolder == "VI-BR-PORT_test_v1");
                report.AppendLine(string.Format("[{0}] Security & Whitelist: Protected={1}, Cleanable={2}, SafeName={3}",
                    secOk ? "PASS" : "FAIL", pProtected, pCleanable, safeFolder));
                if (!secOk) ok = false;
            }
            catch (Exception ex)
            {
                ok = false;
                report.AppendLine("[FAIL] Exception: " + ex.ToString());
            }

            string resultText = report.ToString();
            string outFile = Path.Combine(Path.GetTempPath(), "gta6_hub_selftest.txt");
            File.WriteAllText(outFile, resultText, Encoding.UTF8);
            Console.WriteLine(resultText);
            return ok ? 0 : 1;
        }
    }
}
