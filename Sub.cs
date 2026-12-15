using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace NanoProxy
{
    // 订阅链接管理：保存 URL、下载订阅、转换成 Clash 配置、校验后写回。
    static class Sub
    {
        public const string TestUrl = "http://www.apple.com/library/test/success.html";

        public static string FilePath
        {
            get { return Path.Combine(Program.AppDir, "subscription.txt"); }
        }

        public static string Url
        {
            get
            {
                try
                {
                    string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                    if (lines.Length > 0) return lines[0].Trim();
                }
                catch { }
                return "";
            }
        }

        public static string Home
        {
            get
            {
                try
                {
                    string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                    if (lines.Length > 1 && lines[1].Trim().Length > 0) return lines[1].Trim();
                }
                catch { }
                string u = Url;
                return OriginOf(u);
            }
        }

        public static void Save(string url, string homepage)
        {
            File.WriteAllLines(FilePath, new string[] { url ?? "", homepage ?? "" }, new UTF8Encoding(false));
        }

        public static string HostOf(string u)
        {
            try { return new Uri(u).Host; } catch { return ""; }
        }

        public static string OriginOf(string u)
        {
            try { Uri x = new Uri(u); return x.Scheme + "://" + x.Authority + "/"; } catch { return ""; }
        }

        // ---------------------------------------------------------------- 下载

        public static string Download(string url, out string userinfo, out string homepage)
        {
            userinfo = null;
            homepage = null;
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
            Exception last = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = "clash-verge/v2.0.3";
                    req.Timeout = 25000;
                    req.ReadWriteTimeout = 25000;
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    if (attempt == 0) req.Proxy = null;
                    else req.Proxy = new WebProxy("http://127.0.0.1:" + Program.MixedPort);
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        userinfo = resp.Headers["subscription-userinfo"];
                        homepage = resp.Headers["profile-web-page-url"];
                        using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                            return sr.ReadToEnd();
                    }
                }
                catch (Exception ex) { last = ex; }
            }
            throw new Exception(last != null ? last.Message : "下载失败");
        }

        // ---------------------------------------------------------------- 应用

        public static string Apply(string url)
        {
            url = (url ?? "").Trim();
            if (url.Length == 0) throw new Exception("订阅链接为空");
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;

            string userinfo, homepage;
            string body = Download(url, out userinfo, out homepage);
            int count;
            string cfg = BuildConfig(body, out count);

            string tmp = Path.Combine(Program.AppDir, "sub.tmp.yaml");
            File.WriteAllText(tmp, cfg, new UTF8Encoding(false));
            string err;
            bool ok = Validate(tmp, out err);
            try { File.Delete(tmp); } catch { }
            if (!ok) throw new Exception(err);

            bool wasTun = false;
            try { wasTun = Program.TunEnabledInConfig(); } catch { }
            try
            {
                if (File.Exists(Program.CfgPath))
                    File.Copy(Program.CfgPath, Program.CfgPath + ".bak", true);
            }
            catch { }
            File.WriteAllText(Program.CfgPath, cfg, new UTF8Encoding(false));
            if (wasTun && Program.IsAdmin())
            {
                try { Program.WriteTunConfig(true); } catch { }
            }
            Save(url, string.IsNullOrEmpty(homepage) ? OriginOf(url) : homepage);
            Program.Log("sub imported: " + count + " nodes from " + HostOf(url));
            return count + " 个节点";
        }

        static bool Validate(string path, out string err)
        {
            err = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Program.CorePath,
                    "-t -d \"" + Program.AppDir + "\" -f \"" + path + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(20000)) { try { p.Kill(); } catch { } }
                    if (p.ExitCode == 0) return true;
                    string t = (o + " " + e).Replace("\r", "").Trim();
                    string[] lines = t.Split('\n');
                    err = "配置校验失败：" + (lines.Length > 0 ? lines[lines.Length - 1].Trim() : ("exit " + p.ExitCode));
                    return false;
                }
            }
            catch (Exception ex) { err = ex.Message; return false; }
        }

        // ------------------------------------------------------------ 配置生成

        static string TemplateText()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("nano.yaml"))
            {
                if (s == null) throw new Exception("找不到内置配置模板");
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                    return sr.ReadToEnd();
            }
        }

        public static string BuildConfig(string body, out int count)
        {
            body = (body ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            string section = ExtractClashProxies(body);
            string rulesText = null;
            List<string> names;
            if (section != null && section.Trim().Length > 0)
            {
                section = Rename(section);
                names = ParseNames(section);
                rulesText = ExtractRules(body);
            }
            else
            {
                string text = body;
                if (text.IndexOf("://", StringComparison.Ordinal) < 0)
                {
                    string dec = TryB64(text);
                    if (dec != null) text = dec.Replace("\r\n", "\n").Replace('\r', '\n');
                }
                section = LinksToYaml(text);
                names = ParseNames(section);
            }
            count = names.Count;
            if (count == 0)
                throw new Exception("订阅里没有找到节点（既不是 Clash 配置，也不是受支持的分享链接）");
            return Compose(names, section, rulesText);
        }

        // 取订阅自带的 rules 段（有就沿用，保持机场原本的分流策略）
        static string ExtractRules(string body)
        {
            string[] lines = body.Split('\n');
            int start = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimEnd().StartsWith("rules:")) { start = i; break; }
            }
            if (start < 0) return null;
            StringBuilder sb = new StringBuilder();
            for (int i = start; i < lines.Length; i++) sb.Append(lines[i]).Append("\n");
            return sb.ToString();
        }

        static string ExtractClashProxies(string body)
        {
            string[] lines = body.Split('\n');
            int start = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimEnd().StartsWith("proxies:")) { start = i + 1; break; }
            }
            if (start < 0) return null;
            StringBuilder sb = new StringBuilder();
            for (int i = start; i < lines.Length; i++)
            {
                string l = lines[i];
                if (l.Length > 0 && l[0] != ' ' && l[0] != '\t' && l[0] != '#' && l[0] != '-')
                    break;
                sb.Append(l).Append("\n");
            }
            return sb.ToString();
        }

        static string Rename(string s)
        {
            s = s.Replace("香江", "香港").Replace("狮城", "新加坡").Replace("西美", "美国西部");
            s = Regex.Replace(s, "(?<!日本)东京", "日本东京");
            s = Regex.Replace(s, @"猎户座-([A-H])\(教育\)", "猎户座-$1·韩国(教育)");
            s = Regex.Replace(s, @"猎户座-([A-H])(?![(·])", "猎户座-$1·香港");
            return s;
        }

        static List<string> ParseNames(string section)
        {
            List<string> names = new List<string>();
            int i = 0;
            while (i < section.Length)
            {
                int k = section.IndexOf("name:", i, StringComparison.Ordinal);
                if (k < 0) break;
                char prev = k == 0 ? '\n' : section[k - 1];
                if (!(char.IsWhiteSpace(prev) || prev == '{' || prev == ',')) { i = k + 5; continue; }
                int p = k + 5;
                while (p < section.Length && (section[p] == ' ' || section[p] == '\t')) p++;
                string val;
                if (p < section.Length && (section[p] == '\'' || section[p] == '"'))
                {
                    char q = section[p];
                    p++;
                    StringBuilder sb = new StringBuilder();
                    while (p < section.Length)
                    {
                        char c = section[p];
                        if (q == '\'' && c == '\'')
                        {
                            if (p + 1 < section.Length && section[p + 1] == '\'') { sb.Append('\''); p += 2; continue; }
                            p++; break;
                        }
                        if (q == '"' && c == '"') { p++; break; }
                        if (q == '"' && c == '\\' && p + 1 < section.Length)
                        {
                            char nx = section[p + 1];
                            if (nx == 'n') sb.Append('\n');
                            else if (nx == 't') sb.Append('\t');
                            else sb.Append(nx);
                            p += 2;
                            continue;
                        }
                        sb.Append(c);
                        p++;
                    }
                    val = sb.ToString();
                }
                else
                {
                    int e = p;
                    while (e < section.Length && section[e] != ',' && section[e] != '}' && section[e] != '\r' && section[e] != '\n') e++;
                    val = section.Substring(p, e - p).Trim();
                }
                if (val.Length > 0) names.Add(val);
                i = p;
            }
            return names;
        }

        static string Q(string s) { return "'" + s.Replace("'", "''") + "'"; }

        static string JoinQ(List<string> list)
        {
            string[] a = new string[list.Count];
            for (int i = 0; i < list.Count; i++) a[i] = Q(list[i]);
            return string.Join(", ", a);
        }

        static string Compose(List<string> names, string section, string rulesText)
        {
            string tpl = TemplateText().Replace("\r\n", "\n").Replace('\r', '\n');
            int p = tpl.IndexOf("\nproxies:");
            if (p < 0) throw new Exception("内置模板缺少 proxies 段");
            string header = tpl.Substring(0, p + 1);

            string[] regs = { "香港", "日本", "新加坡", "美国", "英国", "韩国" };
            List<string> gl = new List<string>();
            List<string> sel = new List<string>();
            List<string> allowed = new List<string>(names);
            allowed.Add("🚀 节点选择");
            allowed.Add("♻️ 自动选择");
            foreach (string reg in regs)
            {
                List<string> mem = new List<string>();
                foreach (string n in names) if (RegionOf(n) == reg) mem.Add(n);
                if (mem.Count == 0) continue;
                string gname = "♻️ " + reg + "自动";
                gl.Add("    - { name: " + Q(gname) + ", type: url-test, proxies: [" + JoinQ(mem) +
                       "], url: '" + TestUrl + "', interval: 300 }");
                sel.Add(gname);
                allowed.Add(gname);
            }
            gl.Add("    - { name: '♻️ 自动选择', type: url-test, proxies: [" + JoinQ(names) +
                   "], url: '" + TestUrl + "', interval: 300 }");
            sel.Add("♻️ 自动选择");
            sel.AddRange(names);
            gl.Add("    - { name: '🚀 节点选择', type: select, proxies: [" + JoinQ(sel) + "] }");

            StringBuilder sb = new StringBuilder();
            sb.Append(header);
            sb.Append("proxies:\n");
            sb.Append(section.TrimEnd()).Append("\n");
            sb.Append("proxy-groups:\n");
            sb.Append(string.Join("\n", gl.ToArray())).Append("\n");
            sb.Append("rules:\n");
            if (rulesText != null && rulesText.Trim().Length > 0)
            {
                sb.Append(FilterRules(rulesText, allowed));
            }
            else
            {
                sb.Append("    - 'DOMAIN-SUFFIX,local,DIRECT'\n");
                sb.Append("    - 'IP-CIDR,127.0.0.0/8,DIRECT,no-resolve'\n");
                sb.Append("    - 'IP-CIDR,10.0.0.0/8,DIRECT,no-resolve'\n");
                sb.Append("    - 'IP-CIDR,172.16.0.0/12,DIRECT,no-resolve'\n");
                sb.Append("    - 'IP-CIDR,192.168.0.0/16,DIRECT,no-resolve'\n");
                sb.Append("    - 'IP-CIDR,100.64.0.0/10,DIRECT,no-resolve'\n");
                sb.Append("    - 'IP-CIDR6,fe80::/10,DIRECT,no-resolve'\n");
                sb.Append("    - 'DOMAIN-SUFFIX,cn,DIRECT'\n");
                sb.Append("    - 'GEOIP,CN,DIRECT'\n");
                sb.Append("    - 'MATCH,🚀 节点选择'\n");
            }
            return sb.ToString();
        }

        // 只保留指向本配置里存在目标（节点/分组/DIRECT/REJECT）的规则，避免 mihomo 因未知目标而拒载
        static string FilterRules(string rulesText, List<string> allowed)
        {
            StringBuilder sb = new StringBuilder();
            bool hasMatch = false;
            foreach (string raw in rulesText.Split('\n'))
            {
                string l = raw.Trim();
                if (l.Length == 0 || !l.StartsWith("-")) continue;
                string rule = l.Substring(1).Trim();
                if (rule.Length >= 2 && rule[0] == '\'' && rule[rule.Length - 1] == '\'')
                    rule = rule.Substring(1, rule.Length - 2).Replace("''", "'");
                else if (rule.Length >= 2 && rule[0] == '"' && rule[rule.Length - 1] == '"')
                    rule = rule.Substring(1, rule.Length - 2);
                if (rule.StartsWith("AND(") || rule.StartsWith("OR(") || rule.StartsWith("NOT(")) continue;
                string[] parts = rule.Split(',');
                int ti = rule.StartsWith("MATCH,") ? 1 : 2;
                if (parts.Length <= ti) continue;
                string target = parts[ti].Trim();
                if (target != "DIRECT" && target != "REJECT" && target != "REJECT-DROP" && target != "PASS" &&
                    !allowed.Contains(target)) continue;
                if (rule.StartsWith("MATCH,")) hasMatch = true;
                sb.Append("    - '").Append(rule.Replace("'", "''")).Append("'\n");
            }
            if (!hasMatch) sb.Append("    - 'MATCH,🚀 节点选择'\n");
            return sb.ToString();
        }

        // ------------------------------------------------------------ 地区归类

        static bool HasWord(string s, string tok)
        {
            int i = 0;
            while ((i = s.IndexOf(tok, i, StringComparison.Ordinal)) >= 0)
            {
                int e = i + tok.Length;
                bool okL = i == 0 || !char.IsLetter(s[i - 1]);
                bool okR = e >= s.Length || !char.IsLetter(s[e]);
                if (okL && okR) return true;
                i = e;
            }
            return false;
        }

        static string RegionOf(string name)
        {
            if (name == null) return "";
            string l = name.ToLowerInvariant();
            if (name.Contains("香港") || name.Contains("香江") || HasWord(l, "hk") || HasWord(l, "hong kong") || HasWord(l, "hongkong")) return "香港";
            if (name.Contains("日本") || name.Contains("东京") || name.Contains("東京") || HasWord(l, "jp") || HasWord(l, "japan") || HasWord(l, "tokyo") || HasWord(l, "osaka")) return "日本";
            if (name.Contains("新加坡") || name.Contains("狮城") || name.Contains("獅城") || HasWord(l, "sg") || HasWord(l, "singapore")) return "新加坡";
            if (name.Contains("美国") || name.Contains("美國") || HasWord(l, "us") || HasWord(l, "usa") || HasWord(l, "united states") || HasWord(l, "america") || HasWord(l, "los angeles") || HasWord(l, "san jose") || HasWord(l, "seattle") || HasWord(l, "chicago") || HasWord(l, "dallas") || HasWord(l, "new york")) return "美国";
            if (name.Contains("英国") || name.Contains("英國") || HasWord(l, "uk") || HasWord(l, "gb") || HasWord(l, "britain") || HasWord(l, "united kingdom") || HasWord(l, "london")) return "英国";
            if (name.Contains("韩国") || name.Contains("韓國") || HasWord(l, "kr") || HasWord(l, "korea") || HasWord(l, "seoul")) return "韩国";
            return "";
        }

        // ------------------------------------------------------------ 分享链接

        static string TryB64(string s)
        {
            try
            {
                s = (s ?? "").Trim().Replace("\r", "").Replace("\n", "");
                s = Regex.Replace(s, @"\s+", "");
                if (s.Length == 0) return null;
                s = s.Replace('-', '+').Replace('_', '/');
                while (s.Length % 4 != 0) s += "=";
                byte[] b = Convert.FromBase64String(s);
                string t = Encoding.UTF8.GetString(b);
                return t.Length == 0 ? null : t;
            }
            catch { return null; }
        }

        static string Unescape(string s)
        {
            try { return Uri.UnescapeDataString(s); } catch { return s; }
        }

        static void SplitHostPort(string hp, out string host, out int port)
        {
            host = "";
            port = 443;
            hp = (hp ?? "").Trim();
            if (hp.StartsWith("["))
            {
                int e = hp.IndexOf(']');
                if (e < 0) { host = hp; return; }
                host = hp.Substring(1, e - 1);
                if (e + 1 < hp.Length && hp[e + 1] == ':') int.TryParse(hp.Substring(e + 2), out port);
                return;
            }
            int c = hp.LastIndexOf(':');
            if (c > 0) { host = hp.Substring(0, c); int.TryParse(hp.Substring(c + 1), out port); }
            else host = hp;
        }

        static Dictionary<string, string> ParseQuery(string q)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(q)) return d;
            foreach (string part in q.Split('&'))
            {
                if (part.Length == 0) continue;
                int e = part.IndexOf('=');
                string k = e >= 0 ? part.Substring(0, e) : part;
                string v = e >= 0 ? part.Substring(e + 1) : "";
                d[Unescape(k).ToLowerInvariant()] = Unescape(v.Replace("+", " "));
            }
            return d;
        }

        static string Q(Dictionary<string, string> d, string k)
        {
            string v;
            if (d.TryGetValue(k, out v)) return v ?? "";
            return "";
        }

        static string Q2(Dictionary<string, string> d, string a, string b)
        {
            string v = Q(d, a);
            return v.Length > 0 ? v : Q(d, b);
        }

        static string LinksToYaml(string text)
        {
            StringBuilder sb = new StringBuilder();
            HashSet<string> seen = new HashSet<string>();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.IndexOf("://", StringComparison.Ordinal) < 0) continue;
                Dictionary<string, object> node = null;
                try { node = ParseLink(line); } catch { node = null; }
                if (node == null) continue;
                string nm = node["name"] as string;
                if (nm == null) nm = "";
                if (seen.Contains(nm))
                {
                    int n = 2;
                    while (seen.Contains(nm + "-" + n)) n++;
                    nm = nm + "-" + n;
                    node["name"] = nm;
                }
                seen.Add(nm);
                sb.Append(EmitNode(node));
            }
            return sb.ToString();
        }

        static Dictionary<string, object> ParseLink(string link)
        {
            if (link.StartsWith("vmess://", StringComparison.OrdinalIgnoreCase))
                return ParseVmess(link.Substring(8));
            int p = link.IndexOf("://", StringComparison.Ordinal);
            if (p < 0) return null;
            string scheme = link.Substring(0, p).ToLowerInvariant();
            string rest = link.Substring(p + 3);
            string name = "";
            int f = rest.IndexOf('#');
            if (f >= 0) { name = Unescape(rest.Substring(f + 1)); rest = rest.Substring(0, f); }
            string qs = "";
            int q = rest.IndexOf('?');
            if (q >= 0) { qs = rest.Substring(q + 1); rest = rest.Substring(0, q); }
            if (scheme == "hy2") scheme = "hysteria2";
            if (scheme != "vless" && scheme != "hysteria2" && scheme != "trojan" && scheme != "ss" && scheme != "tuic")
                return null;

            string userinfo = "";
            string hostport = rest;
            int at = rest.LastIndexOf('@');
            if (at >= 0) { userinfo = rest.Substring(0, at); hostport = rest.Substring(at + 1); }
            else if (scheme == "ss")
            {
                string dec = TryB64(rest);
                if (dec != null && dec.IndexOf('@') > 0)
                {
                    int a2 = dec.LastIndexOf('@');
                    userinfo = dec.Substring(0, a2);
                    hostport = dec.Substring(a2 + 1);
                    if (hostport.IndexOf(':') < 0) hostport += ":443";
                }
            }
            string host;
            int port;
            SplitHostPort(hostport, out host, out port);
            if (host.Length == 0 || port <= 0) return null;

            Dictionary<string, string> qm = ParseQuery(qs);
            Dictionary<string, object> node = new Dictionary<string, object>();
            node["name"] = name.Length > 0 ? name : (host + ":" + port);
            node["type"] = scheme;
            node["server"] = host;
            node["port"] = port;

            if (scheme == "vless")
            {
                node["uuid"] = Unescape(userinfo);
                node["udp"] = true;
                string sec = Q(qm, "security");
                bool tls = sec == "tls" || sec == "reality" || sec == "xtls";
                node["tls"] = tls;
                string flow = Q(qm, "flow");
                if (flow.Length > 0) node["flow"] = flow;
                string sni = Q2(qm, "sni", "peer");
                if (sni.Length > 0) node["servername"] = sni;
                string fp = Q(qm, "fp");
                if (fp.Length > 0) node["client-fingerprint"] = fp;
                if (sec == "reality")
                {
                    Dictionary<string, object> ro = new Dictionary<string, object>();
                    ro["public-key"] = Q(qm, "pbk");
                    ro["short-id"] = Q(qm, "sid");
                    node["reality-opts"] = ro;
                }
                string net = Q(qm, "type");
                if (net.Length == 0) net = "tcp";
                node["network"] = net;
                if (net == "ws")
                {
                    Dictionary<string, object> wo = new Dictionary<string, object>();
                    string path = Q(qm, "path");
                    wo["path"] = path.Length > 0 ? path : "/";
                    string hh = Q(qm, "host");
                    if (hh.Length > 0)
                    {
                        Dictionary<string, object> hd = new Dictionary<string, object>();
                        hd["Host"] = hh;
                        wo["headers"] = hd;
                    }
                    node["ws-opts"] = wo;
                }
                else if (net == "grpc")
                {
                    Dictionary<string, object> go = new Dictionary<string, object>();
                    string sn = Q(qm, "serviceName");
                    if (sn.Length > 0) go["grpc-service-name"] = sn;
                    node["grpc-opts"] = go;
                }
            }
            else if (scheme == "hysteria2")
            {
                node["password"] = Unescape(userinfo);
                string sni = Q(qm, "sni");
                if (sni.Length > 0) node["sni"] = sni;
                string ins = Q(qm, "insecure");
                if (ins == "1" || ins == "true") node["skip-cert-verify"] = true;
                string obfs = Q(qm, "obfs");
                if (obfs.Length > 0)
                {
                    node["obfs"] = obfs;
                    string op = Q(qm, "obfs-password");
                    if (op.Length > 0) node["obfs-password"] = op;
                }
            }
            else if (scheme == "trojan")
            {
                node["password"] = Unescape(userinfo);
                node["udp"] = true;
                string sni = Q(qm, "sni");
                if (sni.Length > 0) node["sni"] = sni;
                string ins = Q2(qm, "allowinsecure", "allow_insecure");
                if (ins == "1" || ins == "true") node["skip-cert-verify"] = true;
                string net = Q(qm, "type");
                if (net.Length > 0) node["network"] = net;
                if (net == "ws")
                {
                    Dictionary<string, object> wo = new Dictionary<string, object>();
                    string path = Q(qm, "path");
                    wo["path"] = path.Length > 0 ? path : "/";
                    string hh = Q(qm, "host");
                    if (hh.Length > 0)
                    {
                        Dictionary<string, object> hd = new Dictionary<string, object>();
                        hd["Host"] = hh;
                        wo["headers"] = hd;
                    }
                    node["ws-opts"] = wo;
                }
            }
            else if (scheme == "ss")
            {
                string ui = Unescape(userinfo);
                if (ui.IndexOf(':') < 0)
                {
                    string dec = TryB64(ui);
                    if (dec != null) ui = dec;
                }
                int c = ui.IndexOf(':');
                if (c <= 0) return null;
                node["cipher"] = ui.Substring(0, c);
                node["password"] = ui.Substring(c + 1);
                node["udp"] = true;
            }
            else if (scheme == "tuic")
            {
                string ui = Unescape(userinfo);
                int c = ui.IndexOf(':');
                if (c < 0) return null;
                node["uuid"] = ui.Substring(0, c);
                node["password"] = ui.Substring(c + 1);
                string sni = Q(qm, "sni");
                if (sni.Length > 0) node["sni"] = sni;
                string alpn = Q(qm, "alpn");
                if (alpn.Length > 0)
                {
                    List<object> la = new List<object>();
                    foreach (string a in alpn.Split(','))
                        if (a.Trim().Length > 0) la.Add(a.Trim());
                    node["alpn"] = la;
                }
                string cc = Q2(qm, "congestion_controller", "congestion-controller");
                node["congestion-controller"] = cc.Length > 0 ? cc : "bbr";
                string urm = Q2(qm, "udp_relay_mode", "udp-relay-mode");
                node["udp-relay-mode"] = urm.Length > 0 ? urm : "native";
                string ins = Q2(qm, "allow_insecure", "skip-cert-verify");
                if (ins == "1" || ins == "true") node["skip-cert-verify"] = true;
                node["udp"] = true;
            }
            return node;
        }

        static string Js(Dictionary<string, object> j, string k)
        {
            object v;
            if (j.TryGetValue(k, out v) && v != null) return Convert.ToString(v);
            return "";
        }

        static Dictionary<string, object> ParseVmess(string b64)
        {
            string s = TryB64(b64);
            if (s == null) return null;
            JavaScriptSerializer js = new JavaScriptSerializer();
            Dictionary<string, object> j;
            try { j = js.Deserialize<Dictionary<string, object>>(s); } catch { return null; }
            if (j == null) return null;
            string add = Js(j, "add"), id = Js(j, "id");
            if (add.Length == 0 || id.Length == 0) return null;
            int port = 0;
            int.TryParse(Js(j, "port"), out port);
            if (port <= 0) return null;
            string ps = Js(j, "ps");
            Dictionary<string, object> node = new Dictionary<string, object>();
            node["name"] = ps.Length > 0 ? ps : (add + ":" + port);
            node["type"] = "vmess";
            node["server"] = add;
            node["port"] = port;
            node["uuid"] = id;
            int aid = 0;
            int.TryParse(Js(j, "aid"), out aid);
            if (aid > 0) node["alterId"] = aid;
            string scy = Js(j, "scy");
            node["cipher"] = scy.Length > 0 ? scy : "auto";
            node["udp"] = true;
            string tls = Js(j, "tls");
            bool useTls = tls == "tls";
            node["tls"] = useTls;
            string net = Js(j, "net");
            if (net.Length > 0) node["network"] = net;
            string sni = Js(j, "sni");
            string host = Js(j, "host");
            if (useTls)
            {
                string sn = sni.Length > 0 ? sni : host;
                if (sn.Length > 0) node["servername"] = sn;
            }
            string fp = Js(j, "fp");
            if (fp.Length > 0) node["client-fingerprint"] = fp;
            if (net == "ws")
            {
                Dictionary<string, object> wo = new Dictionary<string, object>();
                string path = Js(j, "path");
                wo["path"] = path.Length > 0 ? path : "/";
                if (host.Length > 0)
                {
                    Dictionary<string, object> hd = new Dictionary<string, object>();
                    hd["Host"] = host;
                    wo["headers"] = hd;
                }
                node["ws-opts"] = wo;
            }
            else if (net == "grpc")
            {
                Dictionary<string, object> go = new Dictionary<string, object>();
                string svc = Js(j, "path");
                if (svc.Length > 0) go["grpc-service-name"] = svc;
                node["grpc-opts"] = go;
            }
            return node;
        }

        static string Scalar(object v)
        {
            if (v is bool) return ((bool)v) ? "true" : "false";
            if (v is int) return ((int)v).ToString();
            if (v is long) return ((long)v).ToString();
            string s = v == null ? "" : v.ToString();
            return "'" + s.Replace("'", "''") + "'";
        }

        static void EmitEntry(StringBuilder sb, string indent, string key, object v)
        {
            IDictionary<string, object> sub = v as IDictionary<string, object>;
            if (sub != null)
            {
                sb.Append(indent).Append(key).Append(":\n");
                foreach (KeyValuePair<string, object> kv in sub)
                    EmitEntry(sb, indent + "  ", kv.Key, kv.Value);
                return;
            }
            IList list = v as IList;
            if (list != null)
            {
                sb.Append(indent).Append(key).Append(": [");
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(Scalar(list[i]));
                }
                sb.Append("]\n");
                return;
            }
            sb.Append(indent).Append(key).Append(": ").Append(Scalar(v)).Append("\n");
        }

        static string EmitNode(Dictionary<string, object> node)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("    - name: ").Append(Scalar(node["name"])).Append("\n");
            foreach (KeyValuePair<string, object> kv in node)
            {
                if (kv.Key == "name") continue;
                EmitEntry(sb, "      ", kv.Key, kv.Value);
            }
            return sb.ToString();
        }
    }
}
