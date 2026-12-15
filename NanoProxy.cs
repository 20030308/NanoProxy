using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NanoProxy
{
    // ======================= API client =======================
    static class Api
    {
        public const string Base = "http://127.0.0.1:9090";
        public const string Token = "dsh-local";
        public const string SelGroup = "\U0001F680 节点选择";
        public const string TestUrl = "http://www.apple.com/library/test/success.html";
        // 订阅链接运行时保存在 %LOCALAPPDATA%\NanoProxy\subscription.txt（不写死在 exe 里）
        public static string SubUrl { get { return Sub.Url; } }
        static JavaScriptSerializer js = new JavaScriptSerializer();

        public static string Call(string method, string path, string body)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Base + path);
            req.Method = method;
            req.Proxy = null;
            req.Timeout = 8000;
            req.ReadWriteTimeout = 8000;
            req.Headers["Authorization"] = "Bearer " + Token;
            if (body != null)
            {
                req.ContentType = "application/json";
                byte[] data = Encoding.UTF8.GetBytes(body);
                req.ContentLength = data.Length;
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        public static Dictionary<string, object> Get(string path)
        {
            return js.Deserialize<Dictionary<string, object>>(Call("GET", path, null));
        }

        public static void Put(string path, string body) { Call("PUT", path, body); }

        public static Dictionary<string, object> AsDict(object o)
        {
            return o as Dictionary<string, object>;
        }

        public static IList AsList(object o) { return o as IList; }

        public static string Esc(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        // 读取订阅响应头里的流量信息：upload=..; download=..; total=..; expire=..
        public static string FetchSubInfo()
        {
            string u = SubUrl;
            if (string.IsNullOrEmpty(u)) return null;
            string info, home;
            Sub.Download(u, out info, out home);
            return info;
        }

        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsHighSurrogate(c)) { i++; continue; }
                if (c == '\uFE0F' || c == '\u200D' || c == '\u20E3') continue;
                if (c == '\u2747' || c == '\u267B') continue;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        public static int DelayOf(Dictionary<string, object> p)
        {
            if (p == null) return -1;
            IList h = AsList(p.ContainsKey("history") ? p["history"] : null);
            if (h == null || h.Count == 0) return -1;
            Dictionary<string, object> last = AsDict(h[h.Count - 1]);
            if (last == null || !last.ContainsKey("delay")) return -1;
            try { int d = Convert.ToInt32(last["delay"]); return d > 0 ? d : -1; }
            catch { return -1; }
        }

        public static string Fmt(long bytes)
        {
            double gb = bytes / 1073741824.0;
            if (gb >= 1) return gb.ToString("0.00") + " GB";
            double mb = bytes / 1048576.0;
            if (mb >= 1) return mb.ToString("0.0") + " MB";
            return (bytes / 1024.0).ToString("0.0") + " KB";
        }
    }

    // ======================= Program =======================
    static class Program
    {
        public const int MixedPort = 7892;
        const string DashUrl = "http://127.0.0.1:9090/ui/";
        public static string AppDir;
        public static string CfgPath;
        public static string LogPath;
        static string corePath;
        public static string CorePath { get { return corePath; } }
        static Process core;
        static NotifyIcon tray;
        static Mutex mutex;
        static ControlForm form;
        static bool proxyOk;
#if TESTUI
        const string MutexName = "NanoProxy_SingleInstance_Test";
#else
        const string MutexName = "NanoProxy_SingleInstance";
#endif
        static readonly object logLock = new object();

        [STAThread]
        static void Main()
        {
            bool createdNew;
            mutex = new Mutex(true, MutexName, out createdNew);
            for (int i = 0; i < 25 && !createdNew; i++)
            {
                Thread.Sleep(200);
                mutex = new Mutex(true, MutexName, out createdNew);
            }
            if (!createdNew) { return; }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                AppDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "NanoProxy");
                Directory.CreateDirectory(AppDir);
                ProbeWrite(AppDir);
            }
            catch
            {
                AppDir = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "nanoproxy-data");
                Directory.CreateDirectory(AppDir);
            }
            LogPath = Path.Combine(AppDir, "launcher.log");
            Log("=== NanoProxy launcher start (pid " + Process.GetCurrentProcess().Id + ") ===");

#if !TESTUI
            KillStaleCore();
#endif
            ExtractAll();
            ResolveConfig();

            if (TunEnabledInConfig() && !IsAdmin())
            {
                WriteTunConfig(false);
                Log("tun disabled: not administrator");
            }

            // 复用外部启动的内核会让 TUN / 配置与当前进程的权限不一致（TUN 必须由管理员进程拉起内核），
            // 所以启动时统一清掉旧内核，由本进程自己起
#if !TESTUI
            KillCore();
            StartCore();

            proxyOk = SetSystemProxy(true);
#endif

#if !TESTUI
            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Shield;
            tray.Text = "NanoProxy - " + MixedPort;
            tray.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("显示主窗口", null, delegate { ShowForm(); });
            menu.Items.Add("打开网页面板（备用）", null, delegate { OpenDash(); });
            menu.Items.Add("重启内核", null, delegate { RestartCore(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("日志文件夹", null, delegate { TryOpen(AppDir); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { Application.Exit(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowForm(); };
#endif

            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Log("fatal: " + e.ExceptionObject);
            };
            try { form = new ControlForm(); }
            catch (Exception ex) { Log("form ctor failed: " + ex.ToString()); return; }
            Log("form ready");
            form.RealExitRequested += delegate { Application.Exit(); };
#if !TESTUI
            Application.ApplicationExit += delegate { Cleanup(); };
            if (!proxyOk)
            {
                form.Shown += delegate
                {
                    form.WarnProxy();
                };
            }
#endif

#if !TESTUI
            tray.ShowBalloonTip(2500, "NanoProxy", "代理已就绪 127.0.0.1:" + MixedPort, ToolTipIcon.Info);
#endif
            Application.Run(form);
        }

        static void ShowForm()
        {
            if (form == null) return;
            form.Show();
            form.WindowState = FormWindowState.Normal;
            form.Activate();
        }

        // ---------- extraction ----------
        static void ProbeWrite(string dir)
        {
            string p = Path.Combine(dir, ".probe");
            File.WriteAllText(p, "ok");
            File.Delete(p);
        }

        static void ExtractAll()
        {
            ExtractRes("core.exe", Path.Combine(AppDir, "core.exe"));
            // 订阅链接里的配置会写进 AppDir\nano.yaml，因此只在首次运行时释放模板，绝不覆盖已有配置
            string cfgDst = Path.Combine(AppDir, "nano.yaml");
            if (!File.Exists(cfgDst) && ResourceSize("nano.yaml") > 0) ExtractRes("nano.yaml", cfgDst);

            string tgz = Path.Combine(AppDir, "ui.tgz");
            long want = ResourceSize("ui.tgz");
            long have = MarkerSize(AppDir, "ui.size");
            bool needUi = !File.Exists(Path.Combine(AppDir, "ui", "index.html")) || want != have;
            if (needUi)
            {
                ExtractRes("ui.tgz", tgz);
                string uiDir = Path.Combine(AppDir, "ui");
                Directory.CreateDirectory(uiDir);
                ProcessStartInfo psi = new ProcessStartInfo("tar.exe", "-xzf ui.tgz -C \"" + uiDir + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = AppDir;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(120000);
                    Log("tar extract exit " + p.ExitCode);
                }
                File.WriteAllText(Path.Combine(AppDir, "ui.size"), want.ToString());
            }

            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            // geoip/geosite 已嵌入 exe，单文件即可独立运行；老版本同目录散文件仍作兜底
            if (ResourceSize("geoip.metadb") > 0) ExtractRes("geoip.metadb", Path.Combine(AppDir, "geoip.metadb"));
            if (ResourceSize("GeoSite.dat") > 0) ExtractRes("GeoSite.dat", Path.Combine(AppDir, "GeoSite.dat"));
            CopyIfMissing(exeDir, AppDir, "ASN.mmdb");

            corePath = Path.Combine(AppDir, "core.exe");
        }

        static void ExtractRes(string resId, string target)
        {
            byte[] data = ReadRes(resId);
            string marker = target + ".size";
            long have = MarkerSize(Path.GetDirectoryName(target), Path.GetFileName(target) + ".size");
            // 长度一致就认为已经释放过（旧版本没有 .size 标记，或文件被内核占用时也不会重复写）
            if (File.Exists(target) && new FileInfo(target).Length == data.Length)
            {
                if (have != data.Length) { try { File.WriteAllText(marker, data.Length.ToString()); } catch { } }
                return;
            }
            try
            {
                File.WriteAllBytes(target, data);
                File.WriteAllText(marker, data.Length.ToString());
                Log("extracted " + resId + " -> " + target + " (" + data.Length + " bytes)");
            }
            catch (Exception ex)
            {
                Log("extract " + resId + " failed: " + ex.Message);
                if (!File.Exists(target)) throw;
            }
        }

        static byte[] ReadRes(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidOperationException("missing resource " + name);
                byte[] b = new byte[s.Length];
                s.Read(b, 0, b.Length);
                return b;
            }
        }

        static long ResourceSize(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                return s == null ? -1 : s.Length;
        }

        static long MarkerSize(string dir, string file)
        {
            try { return long.Parse(File.ReadAllText(Path.Combine(dir, file))); }
            catch { return -1; }
        }

        static void CopyIfMissing(string fromDir, string toDir, string file)
        {
            try
            {
                string src = Path.Combine(fromDir, file);
                if (File.Exists(src) && !File.Exists(Path.Combine(toDir, file))) File.Copy(src, Path.Combine(toDir, file));
            }
            catch (Exception ex) { Log("copy " + file + ": " + ex.Message); }
        }

        static void ResolveConfig()
        {
            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            string side = Path.Combine(exeDir, "nano.yaml");
            CfgPath = File.Exists(side) ? side : Path.Combine(AppDir, "nano.yaml");
            Log("config = " + CfgPath);
        }

        // ---------- core ----------
        static void StartCore()
        {
            ProcessStartInfo psi = new ProcessStartInfo(corePath, "-d \"" + AppDir + "\" -f \"" + CfgPath + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            core = Process.Start(psi);
            core.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { AppendCoreLog(e.Data); };
            core.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { AppendCoreLog(e.Data); };
            core.BeginOutputReadLine();
            core.BeginErrorReadLine();
            File.WriteAllText(Path.Combine(AppDir, "core.pid"), core.Id.ToString());
            Log("core pid " + core.Id);

            for (int i = 0; i < 40; i++)
            {
                if (PortOpen(MixedPort)) { Log("core listening on " + MixedPort); return; }
                if (core.HasExited) break;
                Thread.Sleep(250);
            }
            Log("core NOT listening (exited=" + (core.HasExited ? core.ExitCode.ToString() : "no") + ")");
        }

        static void AppendCoreLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            lock (logLock)
            {
                try { File.AppendAllText(Path.Combine(AppDir, "core.log"), line + "\r\n"); }
                catch { }
            }
        }

        public static void RestartCore()
        {
            KillCore();
            StartCore();
            if (tray != null) tray.ShowBalloonTip(2000, "NanoProxy", "内核已重启", ToolTipIcon.Info);
            Log("core restarted by user");
        }

        static void KillCore()
        {
            if (core != null && !core.HasExited)
            {
                try { core.Kill(); core.WaitForExit(5000); }
                catch { }
            }
            core = null;
            // 兜底：内核可能不是本进程启动的（端口被占时旧版本会复用旧内核），
            // 按进程名再杀一遍，否则新配置 / TUN 需要的权限都落不到新内核上
            try
            {
                foreach (Process p in Process.GetProcessesByName("core"))
                {
                    try { p.Kill(); p.WaitForExit(3000); Log("killed core pid " + p.Id); }
                    catch (Exception ex) { Log("kill core " + p.Id + ": " + ex.Message); }
                }
            }
            catch { }
            Thread.Sleep(800);
        }

        public static string CoreLogTail(int n)
        {
            try
            {
                string[] lines = File.ReadAllLines(Path.Combine(AppDir, "core.log"));
                int start = Math.Max(0, lines.Length - n);
                StringBuilder sb = new StringBuilder();
                for (int i = start; i < lines.Length; i++) sb.AppendLine(lines[i]);
                return sb.ToString();
            }
            catch (Exception ex) { return "(读取日志失败: " + ex.Message + ")"; }
        }

        static void KillStaleCore()
        {
            try
            {
                string pidFile = Path.Combine(AppDir, "core.pid");
                if (!File.Exists(pidFile)) return;
                int pid = int.Parse(File.ReadAllText(pidFile).Trim());
                Process p = Process.GetProcessById(pid);
                if (p != null && p.ProcessName == "core")
                {
                    p.Kill();
                    Log("killed stale core pid " + pid);
                }
            }
            catch { }
        }

        // ---------- proxy / autostart ----------
        public static bool SetSystemProxy(bool on)
        {
            string err = null;
            try
            {
                RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", true);
                k.SetValue("ProxyEnable", on ? 1 : 0, RegistryValueKind.DWord);
                if (on) k.SetValue("ProxyServer", "127.0.0.1:" + MixedPort, RegistryValueKind.String);
                k.Close();
                InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
                InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);
                Log("system proxy " + (on ? "on" : "off"));
                return true;
            }
            catch (Exception ex) { err = ex.Message; }

            if (RegExeProxy(on)) { Log("system proxy " + (on ? "on" : "off") + " (reg.exe)"); return true; }

            Log("proxy registry: " + err);
            return false;
        }

        // 低完整性（沙箱目录）下 .NET 打开 HKCU 写权限会被拒，退一步用 reg.exe 写
        static bool RegExeProxy(bool on)
        {
            try
            {
                string key = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings";
                if (!RunReg("add \"" + key + "\" /v ProxyEnable /t REG_DWORD /d " + (on ? "1" : "0") + " /f")) return false;
                if (on && !RunReg("add \"" + key + "\" /v ProxyServer /t REG_SZ /d 127.0.0.1:" + MixedPort + " /f")) return false;
                InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
                InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);
                return true;
            }
            catch { return false; }
        }

        static bool RunReg(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("reg.exe", args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                Process p = Process.Start(psi);
                p.WaitForExit(4000);
                return p.ExitCode == 0;
            }
            catch { return false; }
        }

        public static string SystemProxyServer()
        {
            try
            {
                RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", false);
                object v = k.GetValue("ProxyServer");
                k.Close();
                return v as string;
            }
            catch { return null; }
        }

        public static bool SystemProxyIsOurs()
        {
            string s = SystemProxyServer();
            return s != null && s.Trim() == "127.0.0.1:" + MixedPort;
        }

        public static bool RegWritable()
        {
            try
            {
                RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", true);
                k.Close();
                return true;
            }
            catch { return false; }
        }

        static bool relaunchAfterExit;

        public static void RelaunchElevated()
        {
            relaunchAfterExit = true;
            Log("relaunch elevated requested");
            try
            {
                if (form != null) form.RealExit();
                else Application.Exit();
            }
            catch { try { Application.Exit(); } catch { } }
        }

        public static bool IsAdmin()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal pr = new WindowsPrincipal(id);
                return pr.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static bool TunEnabledInConfig()
        {
            try
            {
                bool inTun = false;
                foreach (string l in File.ReadAllLines(CfgPath, Encoding.UTF8))
                {
                    string t = l.TrimEnd();
                    if (t.Length == 0) continue;
                    if (!char.IsWhiteSpace(t[0])) { inTun = t.StartsWith("tun:"); continue; }
                    if (inTun && t.TrimStart().StartsWith("enable:"))
                        return t.TrimStart().Substring(7).Trim() == "true";
                }
            }
            catch { }
            return false;
        }

        // 在 nano.yaml 顶层写/改 tun 段（enable 由参数决定），其余内容不动
        public static bool WriteTunConfig(bool on)
        {
            try
            {
                List<string> lines = new List<string>(File.ReadAllLines(CfgPath, Encoding.UTF8));
                int start = -1;
                for (int i = 0; i < lines.Count; i++)
                {
                    string t = lines[i].TrimEnd();
                    if (t.Length > 0 && !char.IsWhiteSpace(t[0]) && t.StartsWith("tun:")) { start = i; break; }
                }
                string val = "    enable: " + (on ? "true" : "false");
                if (start < 0)
                {
                    int ins = lines.Count;
                    for (int i = 0; i < lines.Count; i++)
                    {
                        string t = lines[i];
                        if (t.Length > 0 && !char.IsWhiteSpace(t[0]) &&
                            (t.StartsWith("proxies:") || t.StartsWith("proxy-groups:") || t.StartsWith("rules:")))
                        { ins = i; break; }
                    }
                    string[] block = new string[]
                    {
                        "tun:",
                        val,
                        "    stack: mixed",
                        "    auto-route: true",
                        "    auto-detect-interface: true",
                        "    dns-hijack: [\"any:53\"]",
                        ""
                    };
                    lines.InsertRange(ins, block);
                }
                else
                {
                    int end = lines.Count;
                    for (int i = start + 1; i < lines.Count; i++)
                    {
                        string t = lines[i];
                        if (t.Length > 0 && !char.IsWhiteSpace(t[0]) && !t.StartsWith("#")) { end = i; break; }
                    }
                    bool found = false;
                    for (int i = start + 1; i < end; i++)
                    {
                        string t = lines[i];
                        string tt = t.TrimStart();
                        if (tt.StartsWith("enable:"))
                        {
                            // 保留原有缩进，避免把块内缩进改乱导致 YAML 解析失败
                            lines[i] = t.Substring(0, t.Length - tt.Length) + "enable: " + (on ? "true" : "false");
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        string ind = "    ";
                        for (int i = start + 1; i < end; i++)
                        {
                            string t = lines[i];
                            if (t.Trim().Length > 0) { ind = t.Substring(0, t.Length - t.TrimStart().Length); break; }
                        }
                        lines.Insert(start + 1, ind + "enable: " + (on ? "true" : "false"));
                    }
                }
                File.WriteAllLines(CfgPath, lines.ToArray(), new UTF8Encoding(false));
                Log("tun config -> " + (on ? "on" : "off"));
                return true;
            }
            catch (Exception ex) { Log("tun config: " + ex.Message); return false; }
        }

        public static bool SystemProxyEnabled()
        {
            try
            {
                RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", false);
                object v = k.GetValue("ProxyEnable");
                k.Close();
                return v != null && Convert.ToInt32(v) == 1;
            }
            catch { return false; }
        }

        [DllImport("wininet.dll", SetLastError = true)]
        static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);

        public static bool AutoStartEnabled()
        {
            try
            {
                RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", false);
                if (k == null) return false;
                object v = k.GetValue("NanoProxy");
                k.Close();
                return v != null;
            }
            catch { return false; }
        }

        public static void SetAutoStart(bool on)
        {
            try
            {
                RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (k == null) return;
                if (on) k.SetValue("NanoProxy", "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue("NanoProxy", false);
                k.Close();
                Log("autostart " + (on ? "on" : "off"));
            }
            catch (Exception ex) { Log("autostart: " + ex.Message); }
        }

        public static void OpenDash() { TryStart(DashUrl); }
        public static void OpenProfile() { string hp = Sub.Home; if (!string.IsNullOrEmpty(hp)) TryStart(hp); }
        public static void TryOpen(string path) { TryStart(path); }

        static void TryStart(string target)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(target);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex) { Log("open " + target + ": " + ex.Message); }
        }

        public static bool PortOpen(int port)
        {
            try
            {
                using (TcpClient c = new TcpClient())
                {
                    c.Connect("127.0.0.1", port);
                    return true;
                }
            }
            catch { return false; }
        }

        public static void Log(string line)
        {
            lock (logLock)
            {
                try { File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + line + "\r\n"); }
                catch { }
            }
        }

        static void Cleanup()
        {
            KillCore();
            SetSystemProxy(false);
            if (tray != null) tray.Visible = false;
            Log("clean exit");
            if (relaunchAfterExit)
            {
                try
                {
                    Thread.Sleep(1500);
                    ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    Process.Start(psi);
                }
                catch (Exception ex) { Log("elevate: " + ex.Message); }
            }
        }
    }
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }
}