using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace NetPet
{
    public class WidgetConfig
    {
        public double Left { get; set; }
        public double Top { get; set; }
        public bool HasPosition { get; set; }
        public bool Topmost { get; set; }
        public double OpacityLevel { get; set; }
        public bool Locked { get; set; }
        public List<string> AlertCountries { get; set; }
        public string ProbeName { get; set; }
        public string ProbeUrl { get; set; }
        public string ProbeApiUrl { get; set; }
        public int ProbeIntervalSeconds { get; set; }
        public bool AlertsEnabled { get; set; }
        public bool PetMode { get; set; }
        public string PetPreset { get; set; }
        public string CustomPetImagePath { get; set; }
        public bool BlockProbeWithoutProxy { get; set; }

        public WidgetConfig()
        {
            Topmost = true;
            OpacityLevel = 0.58;
            Locked = false;
            HasPosition = false;
            AlertCountries = new List<string> { "CN" };
            ProbeName = "Antigravity";
            ProbeUrl = "https://antigravity.google/";
            ProbeApiUrl = "https://www.googleapis.com/generate_204";
            ProbeIntervalSeconds = 60;
            AlertsEnabled = true;
            PetMode = false;
            PetPreset = "cat";
            CustomPetImagePath = string.Empty;
            BlockProbeWithoutProxy = true;
        }

        private static string GetConfigPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(baseDir, "config.json");
        }

        public static WidgetConfig Load()
        {
            string path = GetConfigPath();
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    var serializer = new JavaScriptSerializer();
                    var cfg = serializer.Deserialize<WidgetConfig>(json);
                    if (cfg != null)
                    {
                        if (cfg.OpacityLevel < 0.2 || cfg.OpacityLevel > 0.98)
                        {
                            cfg.OpacityLevel = 0.58;
                        }
                        if (cfg.ProbeIntervalSeconds != 0 &&
                            cfg.ProbeIntervalSeconds != 15 &&
                            cfg.ProbeIntervalSeconds != 60 &&
                            cfg.ProbeIntervalSeconds != 300)
                        {
                            cfg.ProbeIntervalSeconds = 60;
                        }
                        if (cfg.AlertCountries == null || cfg.AlertCountries.Count == 0)
                        {
                            cfg.AlertCountries = new List<string> { "CN" };
                        }
                        if (string.IsNullOrWhiteSpace(cfg.ProbeName))
                        {
                            cfg.ProbeName = "Antigravity";
                        }
                        Uri tmpUri;
                        if (string.IsNullOrWhiteSpace(cfg.ProbeUrl) || !Uri.TryCreate(cfg.ProbeUrl, UriKind.Absolute, out tmpUri))
                        {
                            cfg.ProbeUrl = "https://antigravity.google/";
                        }
                        if (string.IsNullOrWhiteSpace(cfg.ProbeApiUrl) || !Uri.TryCreate(cfg.ProbeApiUrl, UriKind.Absolute, out tmpUri))
                        {
                            cfg.ProbeApiUrl = "https://www.googleapis.com/generate_204";
                        }
                        return cfg;
                    }
                }
            }
            catch
            {
            }
            return new WidgetConfig();
        }

        public void Save()
        {
            string path = GetConfigPath();
            try
            {
                var serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(this);
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    public class ProxyGuardStatus
    {
        public bool HasTunAdapter { get; set; }
        public string TunAdapterName { get; set; }
        public bool HasSystemProxy { get; set; }
        public string SystemProxyAddr { get; set; }
        public string Label { get; set; }
        public int Level { get; set; } // 0=TUN green, 1=SysProxy amber, 2=Direct red
    }

    public class IpRiskProfile
    {
        public string Ip { get; set; }
        public string IpNumeric { get; set; }
        public string IpTypeLabel { get; set; }
        public bool IsResidential { get; set; }
        public bool IsDatacenter { get; set; }
        public bool IsProxyOrVpn { get; set; }
        public bool IsMobile { get; set; }
        public int RiskScore { get; set; }
        public string RiskLevelLabel { get; set; }
        public bool IsNativeIp { get; set; }
        public string NativeLabel { get; set; }
        public string RirName { get; set; }
        public string RdapCountry { get; set; }
        public string SharedUsersLabel { get; set; }
        public int SharedUsersTier { get; set; } // 0=very low, 1=low, 2=risk, 3=high
        public string Isp { get; set; }
        public string Org { get; set; }
        public string Asn { get; set; }
        public string ReverseDns { get; set; }
        public DateTime FetchedAtUtc { get; set; }
    }

    public class EndpointCheckResult
    {
        public bool SiteOk { get; set; }
        public bool ApiOk { get; set; }
        public bool AccountsOk { get; set; }
        public bool RegionOk { get; set; }
        public string RegionCode { get; set; }
        public string SummaryText { get; set; }
        public DateTime CheckedAt { get; set; }
    }

    public class IpInfo
    {
        public string PublicIp { get; set; }
        public string LocalIp { get; set; }
        public string CountryCode { get; set; }
        public string Country { get; set; }
        public string Region { get; set; }
        public string City { get; set; }
        public string Isp { get; set; }
        public string Colo { get; set; }
        public string DisplayLocation { get; set; }
        public bool IsAlert { get; set; }
        public long LatencyMs { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsError { get; set; }
        public string ErrorMessage { get; set; }
        public IpRiskProfile Risk { get; set; }
    }

    public class EndpointRouteInfo
    {
        public string ProbeName { get; set; }
        public bool SiteOk { get; set; }
        public bool ApiOk { get; set; }
        public long EndpointLatencyMs { get; set; }
        public string CountryCode { get; set; }
        public string Country { get; set; }
        public bool IsAlert { get; set; }
        public bool IsRestricted { get; set; }
        public bool IsError { get; set; }
        public string StatusText { get; set; }
        public long LatencyMs { get; set; }
        public DateTime Timestamp { get; set; }
        public string ErrorMessage { get; set; }
        public string AiExitIp { get; set; }
        public string AiExitCountryCode { get; set; }
        public bool AiIpMatched { get; set; }
        public IpRiskProfile Risk { get; set; }
    }

    internal class GeoCacheEntry
    {
        public string Ip { get; set; }
        public string CountryCode { get; set; }
        public string Country { get; set; }
        public string Region { get; set; }
        public string City { get; set; }
        public string Isp { get; set; }
        public string Colo { get; set; }
        public DateTime CachedAtUtc { get; set; }
    }

    public class IpGeoService : IDisposable
    {
        private readonly Dictionary<string, GeoCacheEntry> _geoCache = new Dictionary<string, GeoCacheEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IpRiskProfile> _riskCache = new Dictionary<string, IpRiskProfile>(StringComparer.OrdinalIgnoreCase);
        private static readonly TimeSpan GeoCacheTtl = TimeSpan.FromSeconds(120);
        private static readonly TimeSpan RiskCacheTtl = TimeSpan.FromMinutes(30);
        private readonly object _httpLock = new object();
        private HttpClient _cachedClient;
        private string _cachedProxyKey;

        private static readonly Regex GeminiCountryRegexEscaped = new Regex("\"vXmutd\"\\s*:\\s*\"[^\"]*?\\\\\"([A-Z]{2})\\\\\"", RegexOptions.Compiled);
        private static readonly Regex GeminiCountryRegexPlain = new Regex("\"vXmutd\"\\s*:\\s*\"[^\"]*?\"([A-Z]{2})\"", RegexOptions.Compiled);

        private static readonly HashSet<string> GeminiRestrictedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CN", "HK", "MO", "RU", "BY", "CU", "IR", "KP", "SY"
        };

        private static readonly HashSet<string> ApnicCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CN", "HK", "TW", "MO", "JP", "KR", "SG", "MY", "TH", "VN", "PH", "ID", "IN", "AU", "NZ",
            "BD", "PK", "LK", "KH", "LA", "MM", "MN", "NP", "BN", "PG", "FJ"
        };

        private static readonly HashSet<string> ArinCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "US", "CA", "PR", "VI", "JM", "BS", "BB", "BM", "KY"
        };

        private static readonly HashSet<string> RipeCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "GB", "UK", "DE", "FR", "NL", "IT", "ES", "SE", "CH", "NO", "FI", "DK", "PL", "IE", "BE",
            "AT", "CZ", "PT", "RO", "HU", "GR", "BG", "HR", "SK", "SI", "LT", "LV", "EE", "LU", "IS",
            "UA", "RU", "BY", "TR", "IL", "AE", "SA", "QA", "KW", "OM", "BH", "JO", "KZ", "UZ", "GE",
            "AM", "AZ", "CY", "MT"
        };

        private static readonly HashSet<string> LacnicCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "BR", "MX", "AR", "CL", "CO", "PE", "VE", "EC", "UY", "PY", "BO", "CR", "PA", "DO", "GT",
            "SV", "HN", "NI", "CU"
        };

        private static readonly HashSet<string> AfrinicCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ZA", "EG", "NG", "KE", "MA", "TN", "DZ", "GH", "ET", "TZ", "UG", "SN", "CI", "CM", "AO", "MU"
        };

        private static readonly string[] DatacenterKeywords = new string[]
        {
            "hosting", "cloud", "datacenter", "data center", "server", "vps", "vultr", "digitalocean",
            "linode", "amazon", "aws", "google cloud", "microsoft", "oracle", "hetzner", "ovh",
            "panstar", "zenlayer", "choopa", "racknerd", "leaseweb", "contabo", "akamai", "alibaba",
            "tencent", "huawei", "ucloud", "gcore", "m247"
        };

        private static readonly string[] TunAdapterKeywords = new string[]
        {
            "wintun", "mihomo", "clash", "sing-box", "utun", "wireguard", "tailscale", "tun"
        };

        private static readonly Dictionary<string, string> CountryNamesZh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "CN", "中国" },
            { "HK", "中国香港" },
            { "TW", "中国台湾" },
            { "MO", "中国澳门" },
            { "SG", "新加坡" },
            { "JP", "日本" },
            { "US", "美国" },
            { "KR", "韩国" },
            { "GB", "英国" },
            { "UK", "英国" },
            { "DE", "德国" },
            { "FR", "法国" },
            { "NL", "荷兰" },
            { "CA", "加拿大" },
            { "AU", "澳大利亚" },
            { "RU", "俄罗斯" },
            { "IN", "印度" },
            { "MY", "马来西亚" },
            { "TH", "泰国" },
            { "VN", "越南" },
            { "PH", "菲律宾" },
            { "ID", "印度尼西亚" },
            { "TR", "土耳其" },
            { "AE", "阿联酋" },
            { "BR", "巴西" },
            { "CH", "瑞士" },
            { "SE", "瑞典" },
            { "IT", "意大利" },
            { "ES", "西班牙" },
            { "IE", "爱尔兰" },
            { "FI", "芬兰" },
            { "PL", "波兰" },
            { "UA", "乌克兰" }
        };

        public static bool IsAlertCountry(string countryCode, string country, List<string> alertCountries)
        {
            List<string> list = (alertCountries != null && alertCountries.Count > 0)
                ? alertCountries
                : new List<string> { "CN" };

            string code = (countryCode ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(code))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    string item = (list[i] ?? string.Empty).Trim();
                    if (!string.IsNullOrEmpty(item) && string.Equals(code, item, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                return false;
            }

            bool watchCn = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals((list[i] ?? string.Empty).Trim(), "CN", StringComparison.OrdinalIgnoreCase))
                {
                    watchCn = true;
                    break;
                }
            }
            if (watchCn)
            {
                string name = (country ?? string.Empty).Trim();
                if (string.Equals(name, "中国", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "China", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsRestrictedCountry(string countryCode)
        {
            string code = (countryCode ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(code))
            {
                return false;
            }
            return GeminiRestrictedCodes.Contains(code);
        }

        public static string ComputeIpv4Numeric(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip))
            {
                return "--";
            }
            IPAddress addr;
            if (IPAddress.TryParse(ip.Trim(), out addr) && addr.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] bytes = addr.GetAddressBytes();
                uint num = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | (uint)bytes[3];
                return num.ToString();
            }
            return "--";
        }

        public static bool IsRirMatchingCountry(string rirHost, string geoCountryCode)
        {
            if (string.IsNullOrWhiteSpace(rirHost) || string.IsNullOrWhiteSpace(geoCountryCode))
            {
                return true;
            }
            string h = rirHost.ToLowerInvariant();
            string cc = geoCountryCode.Trim().ToUpperInvariant();
            if (h.Contains("apnic"))
            {
                return ApnicCodes.Contains(cc);
            }
            if (h.Contains("arin"))
            {
                return ArinCodes.Contains(cc);
            }
            if (h.Contains("ripe"))
            {
                return RipeCodes.Contains(cc);
            }
            if (h.Contains("lacnic"))
            {
                return LacnicCodes.Contains(cc);
            }
            if (h.Contains("afrinic"))
            {
                return AfrinicCodes.Contains(cc);
            }
            return true;
        }

        private static string ExtractRirLabel(string rirHost)
        {
            if (string.IsNullOrWhiteSpace(rirHost))
            {
                return string.Empty;
            }
            string h = rirHost.ToLowerInvariant();
            if (h.Contains("apnic")) return "APNIC";
            if (h.Contains("arin")) return "ARIN";
            if (h.Contains("ripe")) return "RIPE";
            if (h.Contains("lacnic")) return "LACNIC";
            if (h.Contains("afrinic")) return "AFRINIC";
            return rirHost;
        }

        public static string ParseRegionCode(string htmlSnippet)
        {
            if (string.IsNullOrEmpty(htmlSnippet))
            {
                return null;
            }

            int idx = htmlSnippet.IndexOf("\"vXmutd\"", StringComparison.Ordinal);
            if (idx < 0)
            {
                return null;
            }

            int len = Math.Min(120, htmlSnippet.Length - idx);
            string sub = htmlSnippet.Substring(idx, len);

            Match m = GeminiCountryRegexEscaped.Match(sub);
            if (m.Success && m.Groups.Count > 1)
            {
                return m.Groups[1].Value.ToUpperInvariant();
            }

            Match m2 = GeminiCountryRegexPlain.Match(sub);
            if (m2.Success && m2.Groups.Count > 1)
            {
                return m2.Groups[1].Value.ToUpperInvariant();
            }

            return null;
        }

        public static string GetCountryDisplayName(string countryCode, string fallbackName)
        {
            string code = (countryCode ?? string.Empty).Trim().ToUpperInvariant();
            string zh;
            if (!string.IsNullOrEmpty(code) && CountryNamesZh.TryGetValue(code, out zh))
            {
                return zh;
            }
            if (!string.IsNullOrEmpty(fallbackName))
            {
                return fallbackName.Trim();
            }
            return string.IsNullOrEmpty(code) ? "未知地区" : code;
        }

        public static ProxyGuardStatus GetProxyGuardStatus()
        {
            bool hasTun = false;
            string tunName = string.Empty;

            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                foreach (NetworkInterface ni in interfaces)
                {
                    if (ni.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }
                    string combined = ((ni.Name ?? string.Empty) + " " + (ni.Description ?? string.Empty)).ToLowerInvariant();
                    if (combined.Contains("hyper-v") || combined.Contains("vethernet") || combined.Contains("wsl"))
                    {
                        continue;
                    }
                    foreach (string kw in TunAdapterKeywords)
                    {
                        if (combined.Contains(kw))
                        {
                            hasTun = true;
                            tunName = ni.Name;
                            break;
                        }
                    }
                    if (hasTun)
                    {
                        break;
                    }
                }
            }
            catch
            {
            }

            bool hasSysProxy = false;
            string sysProxyAddr = string.Empty;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", false))
                {
                    if (key != null)
                    {
                        object enableObj = key.GetValue("ProxyEnable");
                        int proxyEnable = 0;
                        if (enableObj != null)
                        {
                            int.TryParse(enableObj.ToString(), out proxyEnable);
                        }
                        string proxyServer = key.GetValue("ProxyServer") as string;
                        if (proxyEnable == 1 && !string.IsNullOrWhiteSpace(proxyServer))
                        {
                            hasSysProxy = true;
                            sysProxyAddr = proxyServer.Trim();
                        }
                    }
                }
            }
            catch
            {
            }

            if (hasTun)
            {
                return new ProxyGuardStatus
                {
                    HasTunAdapter = true,
                    TunAdapterName = tunName,
                    HasSystemProxy = hasSysProxy,
                    SystemProxyAddr = sysProxyAddr,
                    Label = "TUN 兜底 ✓",
                    Level = 0
                };
            }
            if (hasSysProxy)
            {
                return new ProxyGuardStatus
                {
                    HasTunAdapter = false,
                    TunAdapterName = string.Empty,
                    HasSystemProxy = true,
                    SystemProxyAddr = sysProxyAddr,
                    Label = "仅系统代理 · 注意防漏",
                    Level = 1
                };
            }
            return new ProxyGuardStatus
            {
                HasTunAdapter = false,
                TunAdapterName = string.Empty,
                HasSystemProxy = false,
                SystemProxyAddr = string.Empty,
                Label = "无代理直连",
                Level = 2
            };
        }

        public static string GetLocalLanIp()
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
                {
                    socket.Connect("8.8.8.8", 80);
                    var endPoint = socket.LocalEndPoint as IPEndPoint;
                    if (endPoint != null && !IPAddress.IsLoopback(endPoint.Address))
                    {
                        return endPoint.Address.ToString();
                    }
                }
            }
            catch
            {
            }

            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                foreach (NetworkInterface ni in interfaces)
                {
                    if (ni.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    {
                        continue;
                    }
                    IPInterfaceProperties props = ni.GetIPProperties();
                    foreach (UnicastIPAddressInformation addr in props.UnicastAddresses)
                    {
                        if (addr.Address.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.IsLoopback(addr.Address))
                        {
                            string ip = addr.Address.ToString();
                            if (!ip.StartsWith("169.254.", StringComparison.Ordinal))
                            {
                                return ip;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return "127.0.0.1";
        }

        public string GetCurrentProxyKey(string probeUrl)
        {
            string key;
            Uri target;
            if (string.IsNullOrWhiteSpace(probeUrl) || !Uri.TryCreate(probeUrl, UriKind.Absolute, out target))
            {
                target = new Uri("https://antigravity.google/");
            }
            ReadCurrentSystemProxy(target, out key);
            return key;
        }

        private static IWebProxy ReadCurrentSystemProxy(Uri targetUri, out string proxyKey)
        {
            proxyKey = "DIRECT";
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", false))
                {
                    if (key == null)
                    {
                        return null;
                    }

                    object enableObj = key.GetValue("ProxyEnable");
                    int proxyEnable = 0;
                    if (enableObj != null)
                    {
                        int.TryParse(enableObj.ToString(), out proxyEnable);
                    }
                    if (proxyEnable != 1)
                    {
                        return null;
                    }

                    string proxyServer = key.GetValue("ProxyServer") as string;
                    if (string.IsNullOrWhiteSpace(proxyServer))
                    {
                        return null;
                    }

                    string chosen = ParseProxyForScheme(proxyServer.Trim(), targetUri != null ? targetUri.Scheme : "https");
                    if (string.IsNullOrWhiteSpace(chosen))
                    {
                        return null;
                    }

                    if (!chosen.Contains("://"))
                    {
                        chosen = "http://" + chosen;
                    }

                    Uri proxyUri;
                    if (Uri.TryCreate(chosen, UriKind.Absolute, out proxyUri))
                    {
                        proxyKey = proxyUri.AbsoluteUri;
                        return new WebProxy(proxyUri);
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static string ParseProxyForScheme(string proxyServer, string scheme)
        {
            if (!proxyServer.Contains("="))
            {
                return proxyServer;
            }

            string httpProxy = null;
            string httpsProxy = null;
            string anyProxy = null;
            string[] parts = proxyServer.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawPart in parts)
            {
                string part = rawPart.Trim();
                int idx = part.IndexOf('=');
                if (idx <= 0 || idx >= part.Length - 1)
                {
                    continue;
                }
                string proto = part.Substring(0, idx).Trim().ToLowerInvariant();
                string addr = part.Substring(idx + 1).Trim();
                if (proto == "https")
                {
                    httpsProxy = addr;
                }
                else if (proto == "http")
                {
                    httpProxy = addr;
                }
                else if (anyProxy == null && proto != "socks")
                {
                    anyProxy = addr;
                }
            }

            if (string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase))
            {
                return httpsProxy ?? httpProxy ?? anyProxy;
            }
            return httpProxy ?? httpsProxy ?? anyProxy;
        }

        private HttpClient GetOrCreateHttpClient(Uri uri)
        {
            string proxyKey;
            IWebProxy proxy = ReadCurrentSystemProxy(uri, out proxyKey);

            lock (_httpLock)
            {
                if (_cachedClient != null && string.Equals(_cachedProxyKey, proxyKey, StringComparison.Ordinal))
                {
                    return _cachedClient;
                }

                if (_cachedClient != null)
                {
                    try
                    {
                        _cachedClient.Dispose();
                    }
                    catch
                    {
                    }
                    _cachedClient = null;
                }

                var handler = new HttpClientHandler();
                handler.AllowAutoRedirect = true;
                handler.UseCookies = false;
                if (proxy != null)
                {
                    handler.Proxy = proxy;
                    handler.UseProxy = true;
                }
                else
                {
                    handler.UseProxy = false;
                }

                var client = new HttpClient(handler, true);
                client.Timeout = TimeSpan.FromSeconds(10);
                _cachedClient = client;
                _cachedProxyKey = proxyKey;
                return _cachedClient;
            }
        }

        private async Task<string> HttpGetStringAsync(string url, int timeoutMs, CancellationToken ct)
        {
            Uri uri = new Uri(url);
            HttpClient client = GetOrCreateHttpClient(uri);

            using (var req = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                req.Headers.ConnectionClose = true;
                req.Headers.TryAddWithoutValidation("User-Agent", "IpGlassWidget/1.0");
                req.Headers.TryAddWithoutValidation("Cache-Control", "no-cache");

                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    cts.CancelAfter(timeoutMs);
                    using (HttpResponseMessage resp = await client.SendAsync(req, HttpCompletionOption.ResponseContentRead, cts.Token).ConfigureAwait(false))
                    {
                        resp.EnsureSuccessStatusCode();
                        return await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    }
                }
            }
        }

        private async Task<KeyValuePair<string, string>> HttpGetWithFinalHostAsync(string url, int timeoutMs, CancellationToken ct)
        {
            Uri uri = new Uri(url);
            HttpClient client = GetOrCreateHttpClient(uri);

            using (var req = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                req.Headers.ConnectionClose = true;
                req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
                req.Headers.TryAddWithoutValidation("Accept", "application/rdap+json, application/json");

                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    cts.CancelAfter(timeoutMs);
                    using (HttpResponseMessage resp = await client.SendAsync(req, HttpCompletionOption.ResponseContentRead, cts.Token).ConfigureAwait(false))
                    {
                        resp.EnsureSuccessStatusCode();
                        string finalHost = (resp.RequestMessage != null && resp.RequestMessage.RequestUri != null)
                            ? resp.RequestMessage.RequestUri.Host
                            : uri.Host;
                        string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        return new KeyValuePair<string, string>(finalHost, body);
                    }
                }
            }
        }

        private async Task<bool> ProbeHeadOkAsync(string url, int timeoutMs, CancellationToken ct)
        {
            try
            {
                Uri uri = new Uri(url);
                HttpClient client = GetOrCreateHttpClient(uri);
                using (var req = new HttpRequestMessage(HttpMethod.Head, uri))
                {
                    req.Headers.ConnectionClose = true;
                    req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0.0.0 Safari/537.36");
                    using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        cts.CancelAfter(timeoutMs);
                        using (HttpResponseMessage resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                        {
                            int code = (int)resp.StatusCode;
                            bool unsupported = resp.RequestMessage != null &&
                                resp.RequestMessage.RequestUri != null &&
                                resp.RequestMessage.RequestUri.AbsoluteUri.IndexOf("unsupported", StringComparison.OrdinalIgnoreCase) >= 0;
                            return code >= 200 && code < 400 && !unsupported;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task<KeyValuePair<bool, long>> ProbeApi204Async(string apiUrl, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                Uri uri;
                if (string.IsNullOrWhiteSpace(apiUrl) || !Uri.TryCreate(apiUrl, UriKind.Absolute, out uri))
                {
                    uri = new Uri("https://www.googleapis.com/generate_204");
                }
                HttpClient client = GetOrCreateHttpClient(uri);
                using (var req = new HttpRequestMessage(HttpMethod.Get, uri))
                {
                    req.Headers.ConnectionClose = true;
                    req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
                    using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        cts.CancelAfter(3500);
                        using (HttpResponseMessage resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                        {
                            sw.Stop();
                            int code = (int)resp.StatusCode;
                            return new KeyValuePair<bool, long>(code >= 200 && code < 400, sw.ElapsedMilliseconds);
                        }
                    }
                }
            }
            catch
            {
                sw.Stop();
                return new KeyValuePair<bool, long>(false, sw.ElapsedMilliseconds);
            }
        }

        public void Dispose()
        {
            lock (_httpLock)
            {
                if (_cachedClient != null)
                {
                    try
                    {
                        _cachedClient.Dispose();
                    }
                    catch
                    {
                    }
                    _cachedClient = null;
                    _cachedProxyKey = null;
                }
            }
        }

        private static string GetDictStr(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                return val.ToString().Trim();
            }
            return string.Empty;
        }

        private static bool GetDictBool(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                if (val is bool)
                {
                    return (bool)val;
                }
                bool parsed;
                if (bool.TryParse(val.ToString(), out parsed))
                {
                    return parsed;
                }
            }
            return false;
        }

        private static Dictionary<string, object> ParseJsonDict(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            var serializer = new JavaScriptSerializer();
            return serializer.Deserialize<Dictionary<string, object>>(json);
        }

        private static bool ContainsDatacenterKeyword(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }
            string lower = text.ToLowerInvariant();
            foreach (string kw in DatacenterKeywords)
            {
                if (lower.Contains(kw))
                {
                    return true;
                }
            }
            return false;
        }

        public async Task<IpRiskProfile> EvaluateIpRiskAsync(string ip, string geoCountryCode, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ip))
            {
                return null;
            }

            lock (_riskCache)
            {
                IpRiskProfile cached;
                if (_riskCache.TryGetValue(ip, out cached))
                {
                    if ((DateTime.UtcNow - cached.FetchedAtUtc) < RiskCacheTtl)
                    {
                        return cached;
                    }
                }
            }

            Task<Dictionary<string, object>> tIpApi = FetchIpApiRiskAsync(ip, ct);
            Task<Dictionary<string, object>> tProxyCheck = FetchProxyCheckAsync(ip, ct);
            Task<KeyValuePair<string, Dictionary<string, object>>> tRdap = FetchRdapAsync(ip, ct);

            await Task.WhenAll(tIpApi, tProxyCheck, tRdap).ConfigureAwait(false);

            Dictionary<string, object> ipApi = tIpApi.Result;
            Dictionary<string, object> pc = tProxyCheck.Result;
            KeyValuePair<string, Dictionary<string, object>> rdapRes = tRdap.Result;

            string isp = GetDictStr(ipApi, "isp");
            string org = GetDictStr(ipApi, "org");
            string asn = GetDictStr(ipApi, "as");
            string asName = GetDictStr(ipApi, "asname");
            string reverseDns = GetDictStr(ipApi, "reverse");
            bool apiMobile = GetDictBool(ipApi, "mobile");
            bool apiProxy = GetDictBool(ipApi, "proxy");
            bool apiHosting = GetDictBool(ipApi, "hosting");
            string resolvedCc = !string.IsNullOrWhiteSpace(geoCountryCode) ? geoCountryCode.Trim().ToUpperInvariant() : GetDictStr(ipApi, "countryCode").ToUpperInvariant();

            string pcProxy = GetDictStr(pc, "proxy");
            string pcType = GetDictStr(pc, "type");
            int pcRisk = 0;
            int.TryParse(GetDictStr(pc, "risk"), out pcRisk);
            if (string.IsNullOrEmpty(isp))
            {
                isp = GetDictStr(pc, "provider");
            }
            if (string.IsNullOrEmpty(org))
            {
                org = GetDictStr(pc, "organisation");
            }
            if (string.IsNullOrEmpty(reverseDns))
            {
                reverseDns = GetDictStr(pc, "hostname");
            }

            string rirHost = rdapRes.Key ?? string.Empty;
            Dictionary<string, object> rdapDict = rdapRes.Value;
            string rdapCountry = GetDictStr(rdapDict, "country").ToUpperInvariant();

            bool isProxyOrVpn = apiProxy ||
                string.Equals(pcProxy, "yes", StringComparison.OrdinalIgnoreCase) ||
                (pcType.IndexOf("VPN", StringComparison.OrdinalIgnoreCase) >= 0) ||
                (pcType.IndexOf("Proxy", StringComparison.OrdinalIgnoreCase) >= 0) ||
                (pcType.IndexOf("Tor", StringComparison.OrdinalIgnoreCase) >= 0);

            bool isDatacenter = apiHosting ||
                (pcType.IndexOf("Hosting", StringComparison.OrdinalIgnoreCase) >= 0) ||
                (pcType.IndexOf("DataCenter", StringComparison.OrdinalIgnoreCase) >= 0) ||
                ContainsDatacenterKeyword(isp + " " + org + " " + asn + " " + asName);

            bool isResidential = !isProxyOrVpn && !isDatacenter && !apiMobile;

            bool isNativeIp = true;
            if (!string.IsNullOrEmpty(resolvedCc))
            {
                if (!string.IsNullOrEmpty(rdapCountry) && !string.Equals(rdapCountry, resolvedCc, StringComparison.OrdinalIgnoreCase))
                {
                    isNativeIp = false;
                }
                else if (!string.IsNullOrEmpty(rirHost) && !IsRirMatchingCountry(rirHost, resolvedCc))
                {
                    isNativeIp = false;
                }
            }

            int score = Math.Max(0, Math.Min(100, pcRisk));
            if (isProxyOrVpn)
            {
                score = Math.Max(score, isNativeIp ? 68 : 78);
            }
            else if (isDatacenter)
            {
                score = Math.Max(score, isNativeIp ? 24 : 34);
            }
            else if (apiMobile)
            {
                score = Math.Max(score, 12);
            }
            else
            {
                score = Math.Max(score, isNativeIp ? 6 : 18);
            }
            score = Math.Max(0, Math.Min(100, score));

            string riskLevel;
            if (score <= 15) riskLevel = "极度纯净";
            else if (score <= 30) riskLevel = "纯净";
            else if (score <= 55) riskLevel = "中性";
            else if (score <= 75) riskLevel = "较高风险";
            else riskLevel = "高危";

            string ipTypeLabel;
            if (isProxyOrVpn) ipTypeLabel = "代理/VPN IP";
            else if (isDatacenter) ipTypeLabel = "IDC 机房 IP";
            else if (apiMobile) ipTypeLabel = "移动蜂窝 IP";
            else ipTypeLabel = "家庭宽带 IP";

            string sharedLabel;
            int sharedTier;
            if (isProxyOrVpn || score >= 70)
            {
                sharedLabel = "1000+ (高危)";
                sharedTier = 3;
            }
            else if (isDatacenter)
            {
                sharedLabel = "100 - 1000 (风险)";
                sharedTier = 2;
            }
            else if (isResidential && isNativeIp && score <= 20)
            {
                sharedLabel = "1 - 10 (极低)";
                sharedTier = 0;
            }
            else
            {
                sharedLabel = "10 - 100 (较低)";
                sharedTier = 1;
            }

            var profile = new IpRiskProfile
            {
                Ip = ip,
                IpNumeric = ComputeIpv4Numeric(ip),
                IpTypeLabel = ipTypeLabel,
                IsResidential = isResidential,
                IsDatacenter = isDatacenter,
                IsProxyOrVpn = isProxyOrVpn,
                IsMobile = apiMobile,
                RiskScore = score,
                RiskLevelLabel = riskLevel,
                IsNativeIp = isNativeIp,
                NativeLabel = isNativeIp ? "原生 IP" : "广播 IP",
                RirName = ExtractRirLabel(rirHost),
                RdapCountry = rdapCountry,
                SharedUsersLabel = sharedLabel,
                SharedUsersTier = sharedTier,
                Isp = isp,
                Org = org,
                Asn = asn,
                ReverseDns = reverseDns,
                FetchedAtUtc = DateTime.UtcNow
            };

            lock (_riskCache)
            {
                if (_riskCache.Count > 64)
                {
                    _riskCache.Clear();
                }
                _riskCache[ip] = profile;
            }

            return profile;
        }

        private async Task<Dictionary<string, object>> FetchIpApiRiskAsync(string ip, CancellationToken ct)
        {
            try
            {
                string url = "http://ip-api.com/json/" + Uri.EscapeDataString(ip) + "?lang=zh-CN&fields=status,country,countryCode,regionName,city,isp,org,as,asname,reverse,mobile,proxy,hosting,query";
                string json = await HttpGetStringAsync(url, 3200, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                if (dict != null && string.Equals(GetDictStr(dict, "status"), "success", StringComparison.OrdinalIgnoreCase))
                {
                    return dict;
                }
            }
            catch
            {
            }
            return null;
        }

        private async Task<Dictionary<string, object>> FetchProxyCheckAsync(string ip, CancellationToken ct)
        {
            try
            {
                string url = "https://proxycheck.io/v2/" + Uri.EscapeDataString(ip) + "?vpn=1&asn=1&risk=1";
                string json = await HttpGetStringAsync(url, 3500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                if (dict != null && string.Equals(GetDictStr(dict, "status"), "ok", StringComparison.OrdinalIgnoreCase))
                {
                    object innerObj;
                    if (dict.TryGetValue(ip, out innerObj))
                    {
                        return innerObj as Dictionary<string, object>;
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private async Task<KeyValuePair<string, Dictionary<string, object>>> FetchRdapAsync(string ip, CancellationToken ct)
        {
            try
            {
                string url = "https://rdap.org/ip/" + Uri.EscapeDataString(ip);
                KeyValuePair<string, string> res = await HttpGetWithFinalHostAsync(url, 3500, ct).ConfigureAwait(false);
                return new KeyValuePair<string, Dictionary<string, object>>(res.Key, ParseJsonDict(res.Value));
            }
            catch
            {
            }
            return new KeyValuePair<string, Dictionary<string, object>>(string.Empty, null);
        }

        private async Task<GeoCacheEntry> ProbeFastExitAsync(CancellationToken ct)
        {
            // 1. Cloudflare trace
            try
            {
                string body = await HttpGetStringAsync("https://www.cloudflare.com/cdn-cgi/trace", 2400, ct).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(body))
                {
                    string ip = null;
                    string loc = null;
                    string colo = null;
                    string[] lines = body.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string line in lines)
                    {
                        if (line.StartsWith("ip=", StringComparison.OrdinalIgnoreCase))
                        {
                            ip = line.Substring(3).Trim();
                        }
                        else if (line.StartsWith("loc=", StringComparison.OrdinalIgnoreCase))
                        {
                            loc = line.Substring(4).Trim().ToUpperInvariant();
                        }
                        else if (line.StartsWith("colo=", StringComparison.OrdinalIgnoreCase))
                        {
                            colo = line.Substring(5).Trim().ToUpperInvariant();
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(ip))
                    {
                        return new GeoCacheEntry
                        {
                            Ip = ip,
                            CountryCode = loc ?? string.Empty,
                            Country = GetCountryDisplayName(loc, null),
                            Region = string.Empty,
                            City = string.Empty,
                            Isp = string.Empty,
                            Colo = colo ?? string.Empty,
                            CachedAtUtc = DateTime.MinValue
                        };
                    }
                }
            }
            catch
            {
            }

            // 2. Fallback: api.ip.sb
            try
            {
                string json = await HttpGetStringAsync("https://api.ip.sb/geoip", 2500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                string ip = GetDictStr(dict, "ip");
                if (!string.IsNullOrEmpty(ip))
                {
                    string code = GetDictStr(dict, "country_code").ToUpperInvariant();
                    string country = GetCountryDisplayName(code, GetDictStr(dict, "country"));
                    string isp = GetDictStr(dict, "isp");
                    if (string.IsNullOrEmpty(isp))
                    {
                        isp = GetDictStr(dict, "organization");
                    }
                    return new GeoCacheEntry
                    {
                        Ip = ip,
                        CountryCode = code,
                        Country = country,
                        Region = GetDictStr(dict, "region"),
                        City = GetDictStr(dict, "city"),
                        Isp = isp,
                        Colo = string.Empty,
                        CachedAtUtc = DateTime.UtcNow
                    };
                }
            }
            catch
            {
            }

            // 3. Fallback: ip-api.com
            try
            {
                string json = await HttpGetStringAsync("http://ip-api.com/json/?lang=zh-CN&fields=status,country,countryCode,regionName,city,isp,query", 2500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                string status = GetDictStr(dict, "status");
                string ip = GetDictStr(dict, "query");
                if (string.Equals(status, "success", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(ip))
                {
                    string code = GetDictStr(dict, "countryCode").ToUpperInvariant();
                    return new GeoCacheEntry
                    {
                        Ip = ip,
                        CountryCode = code,
                        Country = GetCountryDisplayName(code, GetDictStr(dict, "country")),
                        Region = GetDictStr(dict, "regionName"),
                        City = GetDictStr(dict, "city"),
                        Isp = GetDictStr(dict, "isp"),
                        Colo = string.Empty,
                        CachedAtUtc = DateTime.UtcNow
                    };
                }
            }
            catch
            {
            }

            // 4. Fallback: ipwho.is
            try
            {
                string json = await HttpGetStringAsync("https://ipwho.is/", 2500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                string ip = GetDictStr(dict, "ip");
                string success = GetDictStr(dict, "success");
                if (string.Equals(success, "True", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(ip))
                {
                    string code = GetDictStr(dict, "country_code").ToUpperInvariant();
                    return new GeoCacheEntry
                    {
                        Ip = ip,
                        CountryCode = code,
                        Country = GetCountryDisplayName(code, GetDictStr(dict, "country")),
                        Region = GetDictStr(dict, "region"),
                        City = GetDictStr(dict, "city"),
                        Isp = string.Empty,
                        Colo = string.Empty,
                        CachedAtUtc = DateTime.UtcNow
                    };
                }
            }
            catch
            {
            }

            return null;
        }

        private async Task<GeoCacheEntry> ResolveDetailedGeoAsync(string ip, string fallbackCode, string colo, CancellationToken ct)
        {
            // 1. ip-api.com with Chinese localization
            try
            {
                string url = "http://ip-api.com/json/" + Uri.EscapeDataString(ip) + "?lang=zh-CN&fields=status,country,countryCode,regionName,city,isp,query";
                string json = await HttpGetStringAsync(url, 2500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                if (dict != null && string.Equals(GetDictStr(dict, "status"), "success", StringComparison.OrdinalIgnoreCase))
                {
                    string code = GetDictStr(dict, "countryCode").ToUpperInvariant();
                    if (string.IsNullOrEmpty(code))
                    {
                        code = fallbackCode;
                    }
                    return new GeoCacheEntry
                    {
                        Ip = ip,
                        CountryCode = code,
                        Country = GetCountryDisplayName(code, GetDictStr(dict, "country")),
                        Region = GetDictStr(dict, "regionName"),
                        City = GetDictStr(dict, "city"),
                        Isp = GetDictStr(dict, "isp"),
                        Colo = colo,
                        CachedAtUtc = DateTime.UtcNow
                    };
                }
            }
            catch
            {
            }

            // 2. Fallback: api.ip.sb
            try
            {
                string url = "https://api.ip.sb/geoip/" + Uri.EscapeDataString(ip);
                string json = await HttpGetStringAsync(url, 2500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                if (dict != null && !string.IsNullOrEmpty(GetDictStr(dict, "ip")))
                {
                    string code = GetDictStr(dict, "country_code").ToUpperInvariant();
                    if (string.IsNullOrEmpty(code))
                    {
                        code = fallbackCode;
                    }
                    string isp = GetDictStr(dict, "isp");
                    if (string.IsNullOrEmpty(isp))
                    {
                        isp = GetDictStr(dict, "organization");
                    }
                    return new GeoCacheEntry
                    {
                        Ip = ip,
                        CountryCode = code,
                        Country = GetCountryDisplayName(code, GetDictStr(dict, "country")),
                        Region = GetDictStr(dict, "region"),
                        City = GetDictStr(dict, "city"),
                        Isp = isp,
                        Colo = colo,
                        CachedAtUtc = DateTime.UtcNow
                    };
                }
            }
            catch
            {
            }

            // 3. Fallback: ipwho.is
            try
            {
                string url = "https://ipwho.is/" + Uri.EscapeDataString(ip);
                string json = await HttpGetStringAsync(url, 2500, ct).ConfigureAwait(false);
                var dict = ParseJsonDict(json);
                if (dict != null && string.Equals(GetDictStr(dict, "success"), "True", StringComparison.OrdinalIgnoreCase))
                {
                    string code = GetDictStr(dict, "country_code").ToUpperInvariant();
                    if (string.IsNullOrEmpty(code))
                    {
                        code = fallbackCode;
                    }
                    return new GeoCacheEntry
                    {
                        Ip = ip,
                        CountryCode = code,
                        Country = GetCountryDisplayName(code, GetDictStr(dict, "country")),
                        Region = GetDictStr(dict, "region"),
                        City = GetDictStr(dict, "city"),
                        Isp = string.Empty,
                        Colo = colo,
                        CachedAtUtc = DateTime.UtcNow
                    };
                }
            }
            catch
            {
            }

            return null;
        }

        private static string FormatLocation(string country, string region, string city, string isp)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(country))
            {
                parts.Add(country.Trim());
            }
            if (!string.IsNullOrWhiteSpace(region) && !string.Equals(region.Trim(), country, StringComparison.OrdinalIgnoreCase))
            {
                parts.Add(region.Trim());
            }
            if (!string.IsNullOrWhiteSpace(city) &&
                !string.Equals(city.Trim(), region, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(city.Trim(), country, StringComparison.OrdinalIgnoreCase))
            {
                parts.Add(city.Trim());
            }

            string loc = string.Join(" · ", parts.ToArray());
            if (!string.IsNullOrWhiteSpace(isp))
            {
                string shortIsp = isp.Trim();
                if (shortIsp.Length > 22)
                {
                    shortIsp = shortIsp.Substring(0, 22) + "...";
                }
                loc = string.IsNullOrEmpty(loc) ? shortIsp : (loc + " | " + shortIsp);
            }
            return string.IsNullOrEmpty(loc) ? "未知归属地" : loc;
        }

        public Task<IpInfo> FetchCurrentAsync(bool forceGeoRefresh, CancellationToken ct)
        {
            return FetchCurrentAsync(forceGeoRefresh, null, ct);
        }

        public async Task<IpInfo> FetchCurrentAsync(bool forceGeoRefresh, List<string> alertCountries, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            string localIp = GetLocalLanIp();

            GeoCacheEntry fast = await ProbeFastExitAsync(ct).ConfigureAwait(false);
            if (fast == null || string.IsNullOrWhiteSpace(fast.Ip))
            {
                sw.Stop();
                return new IpInfo
                {
                    PublicIp = "连接超时",
                    LocalIp = localIp,
                    CountryCode = "--",
                    Country = "网络异常",
                    Colo = string.Empty,
                    DisplayLocation = "无法获取公网 IP，正在重试...",
                    IsAlert = false,
                    LatencyMs = sw.ElapsedMilliseconds,
                    Timestamp = DateTime.Now,
                    IsError = true,
                    ErrorMessage = "All IP probe endpoints failed",
                    Risk = null
                };
            }

            string publicIp = fast.Ip;
            GeoCacheEntry detail = null;

            lock (_geoCache)
            {
                GeoCacheEntry cached;
                if (!forceGeoRefresh && _geoCache.TryGetValue(publicIp, out cached))
                {
                    if ((DateTime.UtcNow - cached.CachedAtUtc) < GeoCacheTtl)
                    {
                        detail = cached;
                    }
                }
            }

            if (detail == null)
            {
                if (fast.CachedAtUtc != DateTime.MinValue && (!string.IsNullOrEmpty(fast.City) || !string.IsNullOrEmpty(fast.Isp)))
                {
                    detail = fast;
                }
                else
                {
                    detail = await ResolveDetailedGeoAsync(publicIp, fast.CountryCode, fast.Colo, ct).ConfigureAwait(false);
                }

                if (detail != null)
                {
                    lock (_geoCache)
                    {
                        if (_geoCache.Count > 64)
                        {
                            _geoCache.Clear();
                        }
                        _geoCache[publicIp] = detail;
                    }
                }
                else
                {
                    detail = fast;
                }
            }

            string finalCode = !string.IsNullOrWhiteSpace(detail.CountryCode) ? detail.CountryCode : fast.CountryCode;
            string finalCountry = GetCountryDisplayName(finalCode, detail.Country);
            bool isAlert = IsAlertCountry(finalCode, finalCountry, alertCountries);
            string displayLoc = FormatLocation(finalCountry, detail.Region, detail.City, detail.Isp);

            IpRiskProfile risk = await EvaluateIpRiskAsync(publicIp, finalCode, ct).ConfigureAwait(false);

            sw.Stop();

            return new IpInfo
            {
                PublicIp = publicIp,
                LocalIp = localIp,
                CountryCode = string.IsNullOrEmpty(finalCode) ? "--" : finalCode,
                Country = finalCountry,
                Region = detail.Region ?? string.Empty,
                City = detail.City ?? string.Empty,
                Isp = detail.Isp ?? string.Empty,
                Colo = !string.IsNullOrEmpty(fast.Colo) ? fast.Colo : (detail.Colo ?? string.Empty),
                DisplayLocation = displayLoc,
                IsAlert = isAlert,
                LatencyMs = sw.ElapsedMilliseconds,
                Timestamp = DateTime.Now,
                IsError = false,
                ErrorMessage = string.Empty,
                Risk = risk
            };
        }

        private async Task<KeyValuePair<string, string>> ProbeCfTraceAsync(string url, CancellationToken ct)
        {
            try
            {
                string body = await HttpGetStringAsync(url, 2500, ct).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(body))
                {
                    string ip = null;
                    string loc = null;
                    string[] lines = body.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string line in lines)
                    {
                        if (line.StartsWith("ip=", StringComparison.OrdinalIgnoreCase))
                        {
                            ip = line.Substring(3).Trim();
                        }
                        else if (line.StartsWith("loc=", StringComparison.OrdinalIgnoreCase))
                        {
                            loc = line.Substring(4).Trim().ToUpperInvariant();
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(ip))
                    {
                        return new KeyValuePair<string, string>(ip, loc ?? string.Empty);
                    }
                }
            }
            catch
            {
            }
            return new KeyValuePair<string, string>(string.Empty, string.Empty);
        }

        private async Task<EndpointRouteInfo> ProbeGoogleRegionCoreAsync(List<string> alertCountries, string probeName, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            Uri uri = new Uri("https://gemini.google.com/");
            HttpClient client = GetOrCreateHttpClient(uri);
            string pName = string.IsNullOrWhiteSpace(probeName) ? "Antigravity" : probeName;

            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, uri))
                {
                    req.Headers.ConnectionClose = true;
                    req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0.0.0 Safari/537.36");
                    req.Headers.TryAddWithoutValidation("Accept-Encoding", "gzip");
                    req.Headers.TryAddWithoutValidation("Cache-Control", "no-cache");

                    using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        cts.CancelAfter(5500);
                        using (HttpResponseMessage resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                        {
                            using (cts.Token.Register(() => { try { resp.Dispose(); } catch { } }))
                            {
                                bool redirectedUnsupported = resp.RequestMessage != null &&
                                    resp.RequestMessage.RequestUri != null &&
                                    resp.RequestMessage.RequestUri.AbsoluteUri.IndexOf("unsupported", StringComparison.OrdinalIgnoreCase) >= 0;

                                if (!resp.IsSuccessStatusCode)
                                {
                                    sw.Stop();
                                    return new EndpointRouteInfo
                                    {
                                        ProbeName = pName,
                                        CountryCode = "--",
                                        Country = "不可达",
                                        IsAlert = false,
                                        IsRestricted = redirectedUnsupported,
                                        IsError = true,
                                        StatusText = "HTTP " + ((int)resp.StatusCode),
                                        LatencyMs = sw.ElapsedMilliseconds,
                                        Timestamp = DateTime.Now,
                                        ErrorMessage = "HTTP " + ((int)resp.StatusCode)
                                    };
                                }

                                bool isGzip = false;
                                if (resp.Content != null && resp.Content.Headers != null && resp.Content.Headers.ContentEncoding != null)
                                {
                                    foreach (string enc in resp.Content.Headers.ContentEncoding)
                                    {
                                        if (string.Equals(enc, "gzip", StringComparison.OrdinalIgnoreCase))
                                        {
                                            isGzip = true;
                                            break;
                                        }
                                    }
                                }

                                string detectedCode = null;
                                using (Stream rawStream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                                using (Stream readStream = isGzip ? (Stream)new GZipStream(rawStream, CompressionMode.Decompress) : rawStream)
                                using (var reader = new StreamReader(readStream, Encoding.UTF8, true, 8192))
                                {
                                    var sb = new StringBuilder(65536);
                                    char[] charBuf = new char[4096];
                                    const int maxChars = 262144;

                                    while (sb.Length < maxChars)
                                    {
                                        cts.Token.ThrowIfCancellationRequested();
                                        int read = await reader.ReadAsync(charBuf, 0, charBuf.Length).ConfigureAwait(false);
                                        if (read <= 0)
                                        {
                                            break;
                                        }
                                        sb.Append(charBuf, 0, read);

                                        if (sb.Length >= 4096)
                                        {
                                            int tailStart = Math.Max(0, sb.Length - read - 160);
                                            string window = sb.ToString(tailStart, sb.Length - tailStart);
                                            detectedCode = ParseRegionCode(window);
                                            if (!string.IsNullOrEmpty(detectedCode))
                                            {
                                                break;
                                            }
                                        }
                                    }

                                    if (string.IsNullOrEmpty(detectedCode))
                                    {
                                        detectedCode = ParseRegionCode(sb.ToString());
                                    }
                                }

                                sw.Stop();
                                if (!string.IsNullOrEmpty(detectedCode))
                                {
                                    string countryName = GetCountryDisplayName(detectedCode, null);
                                    bool isAlert = IsAlertCountry(detectedCode, countryName, alertCountries);
                                    bool isRestricted = redirectedUnsupported || IsRestrictedCountry(detectedCode);

                                    return new EndpointRouteInfo
                                    {
                                        ProbeName = pName,
                                        CountryCode = detectedCode,
                                        Country = countryName,
                                        IsAlert = isAlert,
                                        IsRestricted = isRestricted,
                                        IsError = false,
                                        StatusText = isAlert ? "地理围栏高危" : (isRestricted ? "谷歌地区受限" : "专线/API 正常"),
                                        LatencyMs = sw.ElapsedMilliseconds,
                                        Timestamp = DateTime.Now,
                                        ErrorMessage = string.Empty
                                    };
                                }

                                return new EndpointRouteInfo
                                {
                                    ProbeName = pName,
                                    CountryCode = "--",
                                    Country = "可访问",
                                    IsAlert = false,
                                    IsRestricted = redirectedUnsupported,
                                    IsError = false,
                                    StatusText = redirectedUnsupported ? "谷歌地区受限" : "连接正常 (未检出地区)",
                                    LatencyMs = sw.ElapsedMilliseconds,
                                    Timestamp = DateTime.Now,
                                    ErrorMessage = string.Empty
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                return new EndpointRouteInfo
                {
                    ProbeName = pName,
                    CountryCode = "--",
                    Country = "不可达",
                    IsAlert = false,
                    IsRestricted = false,
                    IsError = true,
                    StatusText = "连接超时或受阻",
                    LatencyMs = sw.ElapsedMilliseconds,
                    Timestamp = DateTime.Now,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<EndpointRouteInfo> FetchEndpointRouteAsync(WidgetConfig cfg, CancellationToken ct)
        {
            string probeName = (cfg != null && !string.IsNullOrWhiteSpace(cfg.ProbeName)) ? cfg.ProbeName : "Antigravity";
            string probeUrl = (cfg != null && !string.IsNullOrWhiteSpace(cfg.ProbeUrl)) ? cfg.ProbeUrl : "https://antigravity.google/";
            string apiUrl = (cfg != null && !string.IsNullOrWhiteSpace(cfg.ProbeApiUrl)) ? cfg.ProbeApiUrl : "https://www.googleapis.com/generate_204";
            List<string> alertCountries = cfg != null ? cfg.AlertCountries : null;

            Task<bool> tSite = ProbeHeadOkAsync(probeUrl, 3500, ct);
            Task<KeyValuePair<bool, long>> tApi204 = ProbeApi204Async(apiUrl, ct);
            Task<EndpointRouteInfo> tRegion = ProbeGoogleRegionCoreAsync(alertCountries, probeName, ct);
            Task<KeyValuePair<string, string>> tAiTrace = ProbeCfTraceAsync("https://chatgpt.com/cdn-cgi/trace", ct);

            await Task.WhenAll(tSite, tApi204, tRegion, tAiTrace).ConfigureAwait(false);

            bool siteOk = tSite.Result;
            KeyValuePair<bool, long> api204 = tApi204.Result;
            EndpointRouteInfo regionInfo = tRegion.Result;
            KeyValuePair<string, string> aiTrace = tAiTrace.Result;

            if (string.IsNullOrEmpty(aiTrace.Key))
            {
                aiTrace = await ProbeCfTraceAsync("https://claude.ai/cdn-cgi/trace", ct).ConfigureAwait(false);
            }

            string code = regionInfo != null ? regionInfo.CountryCode : "--";
            string country = regionInfo != null ? regionInfo.Country : "不可达";
            bool isAlert = regionInfo != null && regionInfo.IsAlert;
            bool isRestricted = regionInfo != null && regionInfo.IsRestricted;
            bool regionErr = regionInfo == null || regionInfo.IsError;

            if (regionErr && !string.IsNullOrEmpty(aiTrace.Value))
            {
                code = aiTrace.Value;
                country = GetCountryDisplayName(code, null);
                isAlert = IsAlertCountry(code, country, alertCountries);
                isRestricted = IsRestrictedCountry(code);
            }

            bool allDown = !siteOk && !api204.Key && regionErr;
            long epLat = (api204.Key && api204.Value > 0) ? api204.Value : (regionInfo != null ? regionInfo.LatencyMs : 0);

            string statusText;
            if (allDown)
            {
                statusText = probeName + " / 端点不可达";
            }
            else if (isAlert)
            {
                statusText = "命中地理围栏 (高危)";
            }
            else if (isRestricted)
            {
                statusText = "谷歌地区受限";
            }
            else if (!siteOk || !api204.Key)
            {
                statusText = "专线/API 链路异常";
            }
            else
            {
                statusText = "专线/API 正常";
            }

            var info = new EndpointRouteInfo
            {
                ProbeName = probeName,
                SiteOk = siteOk,
                ApiOk = api204.Key,
                EndpointLatencyMs = epLat,
                CountryCode = string.IsNullOrEmpty(code) ? "--" : code,
                Country = country,
                IsAlert = isAlert,
                IsRestricted = isRestricted,
                IsError = allDown,
                StatusText = statusText,
                LatencyMs = regionInfo != null ? regionInfo.LatencyMs : epLat,
                Timestamp = DateTime.Now,
                ErrorMessage = regionInfo != null ? regionInfo.ErrorMessage : string.Empty
            };

            if (!info.IsError && !string.IsNullOrEmpty(aiTrace.Key))
            {
                info.AiExitIp = aiTrace.Key;
                info.AiExitCountryCode = aiTrace.Value;

                bool codeMatch = !string.IsNullOrEmpty(info.CountryCode) &&
                    info.CountryCode != "--" &&
                    !string.IsNullOrEmpty(aiTrace.Value) &&
                    string.Equals(info.CountryCode, aiTrace.Value, StringComparison.OrdinalIgnoreCase);

                if (codeMatch)
                {
                    info.AiIpMatched = true;
                    info.Risk = await EvaluateIpRiskAsync(aiTrace.Key, info.CountryCode, ct).ConfigureAwait(false);
                }
                else
                {
                    info.AiIpMatched = false;
                }
            }

            return info;
        }

        public async Task<EndpointCheckResult> RunEndpointCheckAsync(WidgetConfig cfg, CancellationToken ct)
        {
            string probeName = (cfg != null && !string.IsNullOrWhiteSpace(cfg.ProbeName)) ? cfg.ProbeName : "Antigravity";
            string probeUrl = (cfg != null && !string.IsNullOrWhiteSpace(cfg.ProbeUrl)) ? cfg.ProbeUrl : "https://antigravity.google/";
            string apiUrl = (cfg != null && !string.IsNullOrWhiteSpace(cfg.ProbeApiUrl)) ? cfg.ProbeApiUrl : "https://www.googleapis.com/generate_204";
            List<string> alertCountries = cfg != null ? cfg.AlertCountries : null;

            Task<bool> tSite = ProbeHeadOkAsync(probeUrl, 3500, ct);
            Task<KeyValuePair<bool, long>> tApi = ProbeApi204Async(apiUrl, ct);
            Task<bool> tAcc = ProbeHeadOkAsync("https://accounts.google.com/", 4000, ct);
            Task<EndpointRouteInfo> tReg = ProbeGoogleRegionCoreAsync(alertCountries, probeName, ct);

            await Task.WhenAll(tSite, tApi, tAcc, tReg).ConfigureAwait(false);

            bool siteOk = tSite.Result;
            bool apiOk = tApi.Result.Key;
            bool accOk = tAcc.Result;
            EndpointRouteInfo reg = tReg.Result;

            bool regOk = reg != null && !reg.IsError && !reg.IsRestricted;
            string regCode = (reg != null && !string.IsNullOrEmpty(reg.CountryCode)) ? reg.CountryCode : "--";

            string siteTag = siteOk ? (probeName + " ✓") : (probeName + " ✗");
            string apiTag = apiOk ? "API ✓" : "API ✗";
            string accTag = accOk ? "登录 ✓" : "登录 ✗";
            string regTag = (reg == null || reg.IsError)
                ? "区域 ✗"
                : (reg.IsRestricted ? ("区域 受限(" + regCode + ")") : ("区域(" + regCode + ") ✓"));

            return new EndpointCheckResult
            {
                SiteOk = siteOk,
                ApiOk = apiOk,
                AccountsOk = accOk,
                RegionOk = regOk,
                RegionCode = regCode,
                SummaryText = siteTag + " · " + apiTag + " · " + accTag + " · " + regTag,
                CheckedAt = DateTime.Now
            };
        }
    }

    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        private static void EnsureCliConsole()
        {
            try
            {
                if (!Console.IsOutputRedirected)
                {
                    AttachConsole(-1);
                }
            }
            catch
            {
            }
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
            }
            catch
            {
            }
        }

        private static string EscapeJsonNonAscii(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return json;
            }
            var sb = new StringBuilder(json.Length);
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (ch > 127)
                {
                    sb.AppendFormat("\\u{0:x4}", (int)ch);
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        [STAThread]
        public static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

            if (args != null && args.Length >= 1)
            {
                if (string.Equals(args[0], "--unit-test", StringComparison.OrdinalIgnoreCase))
                {
                    EnsureCliConsole();
                    string outPath = (args.Length >= 2 && !args[1].StartsWith("--", StringComparison.Ordinal)) ? args[1] : null;
                    return RunUnitTests(outPath);
                }
                if (string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
                {
                    EnsureCliConsole();
                    string outPath = args.Length >= 2 ? args[1] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest.txt");
                    return RunSelfTest(outPath);
                }
                if (string.Equals(args[0], "--status", StringComparison.OrdinalIgnoreCase))
                {
                    EnsureCliConsole();
                    string outPath = null;
                    for (int i = 1; i < args.Length; i++)
                    {
                        if (!args[i].StartsWith("--", StringComparison.Ordinal))
                        {
                            outPath = args[i];
                            break;
                        }
                    }
                    return RunStatusJson(outPath);
                }
            }

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "NetPet_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                return 0;
            }

            bool isAutoStart = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--autostart", StringComparison.OrdinalIgnoreCase))
                    {
                        isAutoStart = true;
                        break;
                    }
                }
            }

            try
            {
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var win = new MainWindow(isAutoStart);
                app.MainWindow = win;
                win.Show();
                return app.Run();
            }
            finally
            {
                if (_singleInstanceMutex != null)
                {
                    try
                    {
                        _singleInstanceMutex.ReleaseMutex();
                    }
                    catch
                    {
                    }
                    _singleInstanceMutex.Dispose();
                }
            }
        }

        private static bool AppendOfflineUnitTests(StringBuilder sb, string tempDir)
        {
            var cnList = new List<string> { "CN" };
            bool t1 = IpGeoService.IsAlertCountry("CN", "中国", cnList) == true;
            bool t2 = IpGeoService.IsAlertCountry("cn", "", cnList) == true;
            bool t3 = IpGeoService.IsAlertCountry("SG", "新加坡", cnList) == false;
            bool t4 = IpGeoService.IsAlertCountry("HK", "中国香港", cnList) == false;
            bool t5 = IpGeoService.IsAlertCountry("TW", "中国台湾", cnList) == false;
            bool t6 = IpGeoService.IsAlertCountry("", "China", cnList) == true;
            bool t7 = IpGeoService.IsAlertCountry("", "中国", cnList) == true;
            bool t8 = IpGeoService.IsAlertCountry("", "Japan", cnList) == false;
            bool t9 = IpGeoService.IsAlertCountry("RU", "俄罗斯", new List<string> { "CN", "RU" }) == true;
            bool unitOk = t1 && t2 && t3 && t4 && t5 && t6 && t7 && t8 && t9;
            sb.AppendLine("UnitTests_IsAlertCountry=" + (unitOk ? "PASS" : "FAIL"));

            string sampleHtml = "jA5b\":\"\",\"vXmutd\":\"%.@.\\\"JP\\\",\\\"ZZ\\\",\\\"fmP7Gg\\\\u003d\\\\u003d\\\"]\",\"wM456e\":false";
            bool regParseOk = string.Equals(IpGeoService.ParseRegionCode(sampleHtml), "JP", StringComparison.Ordinal);
            sb.AppendLine("UnitTests_ParseRegionCode=" + (regParseOk ? "PASS" : "FAIL"));

            bool ipNumOk = string.Equals(IpGeoService.ComputeIpv4Numeric("45.8.173.174"), "755543470", StringComparison.Ordinal);
            sb.AppendLine("UnitTests_ComputeIpv4Numeric=" + (ipNumOk ? "PASS" : "FAIL"));

            bool rirOk = IpGeoService.IsRirMatchingCountry("rdap.apnic.net", "JP") == true &&
                         IpGeoService.IsRirMatchingCountry("rdap.arin.net", "JP") == false;
            sb.AppendLine("UnitTests_IsRirMatchingCountry=" + (rirOk ? "PASS" : "FAIL"));

            string tempPetPng = Path.Combine(tempDir, "_netpet_unittest_pet.png");
            bool petGenOk = PetAvatarGenerator.SelfTestGenerate(tempPetPng);
            try { if (File.Exists(tempPetPng)) File.Delete(tempPetPng); } catch { }
            sb.AppendLine("UnitTests_CustomPetGenerator=" + (petGenOk ? "PASS" : "FAIL"));

            return unitOk && regParseOk && ipNumOk && rirOk && petGenOk;
        }

        private static int RunUnitTests(string outPath)
        {
            var sb = new StringBuilder();
            bool allPassed = false;
            try
            {
                string dir = !string.IsNullOrEmpty(outPath)
                    ? (Path.GetDirectoryName(Path.GetFullPath(outPath)) ?? AppDomain.CurrentDomain.BaseDirectory)
                    : AppDomain.CurrentDomain.BaseDirectory;
                allPassed = AppendOfflineUnitTests(sb, dir);
            }
            catch (Exception ex)
            {
                allPassed = false;
                sb.AppendLine("Exception=" + ex.ToString());
            }

            sb.AppendLine("Overall=" + (allPassed ? "PASS" : "FAIL"));
            string output = sb.ToString();
            Console.WriteLine(output.TrimEnd());
            if (!string.IsNullOrEmpty(outPath))
            {
                try { File.WriteAllText(outPath, output, Encoding.UTF8); } catch { }
            }
            return allPassed ? 0 : 1;
        }

        private static int RunStatusJson(string outPath)
        {
            try
            {
                WidgetConfig cfg = WidgetConfig.Load();
                ProxyGuardStatus guard = IpGeoService.GetProxyGuardStatus();
                bool blockedNoProxy = cfg.BlockProbeWithoutProxy && guard != null && guard.Level == 2;

                IpInfo info;
                EndpointRouteInfo ep = null;
                using (var svc = new IpGeoService())
                {
                    info = svc.FetchCurrentAsync(true, cfg.AlertCountries, CancellationToken.None).GetAwaiter().GetResult();
                    if (!blockedNoProxy)
                    {
                        ep = svc.FetchEndpointRouteAsync(cfg, CancellationToken.None).GetAwaiter().GetResult();
                    }
                }

                var payload = new Dictionary<string, object>
                {
                    { "timestamp", DateTime.UtcNow.ToString("o") },
                    { "proxyGuard", new Dictionary<string, object> {
                        { "level", guard != null ? guard.Level : 2 },
                        { "label", guard != null ? guard.Label : "未知" },
                        { "hasTun", guard != null && guard.HasTunAdapter },
                        { "tunAdapter", guard != null ? guard.TunAdapterName : string.Empty },
                        { "hasSystemProxy", guard != null && guard.HasSystemProxy },
                        { "systemProxyAddr", guard != null ? guard.SystemProxyAddr : string.Empty }
                    }},
                    { "normalRoute", new Dictionary<string, object> {
                        { "isError", info.IsError },
                        { "publicIp", info.PublicIp },
                        { "localIp", info.LocalIp },
                        { "countryCode", info.CountryCode },
                        { "country", info.Country },
                        { "isAlert", info.IsAlert },
                        { "latencyMs", info.LatencyMs },
                        { "ipType", info.Risk != null ? info.Risk.IpTypeLabel : null },
                        { "riskScore", info.Risk != null ? (object)info.Risk.RiskScore : null },
                        { "isNativeIp", info.Risk != null ? (object)info.Risk.IsNativeIp : null }
                    }},
                    { "endpointProbe", blockedNoProxy ? new Dictionary<string, object> {
                        { "probeName", cfg.ProbeName },
                        { "pausedNoProxy", true },
                        { "statusText", "Paused (No active TUN/Proxy detected)" }
                    } : (ep != null ? new Dictionary<string, object> {
                        { "probeName", ep.ProbeName },
                        { "pausedNoProxy", false },
                        { "isError", ep.IsError },
                        { "siteOk", ep.SiteOk },
                        { "apiOk", ep.ApiOk },
                        { "countryCode", ep.CountryCode },
                        { "country", ep.Country },
                        { "isAlert", ep.IsAlert },
                        { "isRestricted", ep.IsRestricted },
                        { "latencyMs", ep.EndpointLatencyMs },
                        { "statusText", ep.StatusText },
                        { "aiExitIp", ep.AiExitIp }
                    } : null) },
                    { "geoFence", new Dictionary<string, object> {
                        { "alertCountries", cfg.AlertCountries },
                        { "triggered", info.IsAlert || (ep != null && ep.IsAlert) }
                    }}
                };

                var serializer = new JavaScriptSerializer();
                string json = EscapeJsonNonAscii(serializer.Serialize(payload));
                Console.WriteLine(json);
                if (!string.IsNullOrEmpty(outPath))
                {
                    File.WriteAllText(outPath, json, Encoding.UTF8);
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("{\"error\":\"" + ex.Message.Replace("\"", "\\\"") + "\"}");
                return 1;
            }
        }

        private static int RunSelfTest(string outPath)
        {
            var sb = new StringBuilder();
            bool allPassed = true;

            try
            {
                WidgetConfig cfg = WidgetConfig.Load();
                string dir = Path.GetDirectoryName(Path.GetFullPath(outPath)) ?? AppDomain.CurrentDomain.BaseDirectory;
                if (!AppendOfflineUnitTests(sb, dir))
                {
                    allPassed = false;
                }

                ProxyGuardStatus guard = IpGeoService.GetProxyGuardStatus();
                sb.AppendLine("ProxyGuard_Label=" + guard.Label);
                sb.AppendLine("ProxyGuard_HasTun=" + guard.HasTunAdapter);
                sb.AppendLine("ProxyGuard_HasSysProxy=" + guard.HasSystemProxy);

                using (var svc = new IpGeoService())
                {
                    IpInfo info = svc.FetchCurrentAsync(true, cfg.AlertCountries, CancellationToken.None).GetAwaiter().GetResult();
                    EndpointRouteInfo ep = svc.FetchEndpointRouteAsync(cfg, CancellationToken.None).GetAwaiter().GetResult();
                    EndpointCheckResult epCheck = svc.RunEndpointCheckAsync(cfg, CancellationToken.None).GetAwaiter().GetResult();

                    sb.AppendLine("IsError=" + info.IsError);
                    sb.AppendLine("PublicIp=" + info.PublicIp);
                    sb.AppendLine("LocalIp=" + info.LocalIp);
                    sb.AppendLine("CountryCode=" + info.CountryCode);
                    sb.AppendLine("Country=" + info.Country);
                    sb.AppendLine("Colo=" + info.Colo);
                    sb.AppendLine("DisplayLocation=" + info.DisplayLocation);
                    sb.AppendLine("IsAlert=" + info.IsAlert);
                    sb.AppendLine("LatencyMs=" + info.LatencyMs);
                    if (info.Risk != null)
                    {
                        sb.AppendLine("NormalRisk_Type=" + info.Risk.IpTypeLabel);
                        sb.AppendLine("NormalRisk_Score=" + info.Risk.RiskScore + "% " + info.Risk.RiskLevelLabel);
                        sb.AppendLine("NormalRisk_Native=" + info.Risk.NativeLabel + " (RIR=" + info.Risk.RirName + ", RDAP=" + info.Risk.RdapCountry + ")");
                        sb.AppendLine("NormalRisk_Shared=" + info.Risk.SharedUsersLabel);
                        sb.AppendLine("NormalRisk_Numeric=" + info.Risk.IpNumeric);
                    }

                    sb.AppendLine("ProbeName=" + ep.ProbeName);
                    sb.AppendLine("EpIsError=" + ep.IsError);
                    sb.AppendLine("EpSiteOk=" + ep.SiteOk);
                    sb.AppendLine("EpApiOk=" + ep.ApiOk);
                    sb.AppendLine("EpLatencyMs=" + ep.EndpointLatencyMs);
                    sb.AppendLine("EpCountryCode=" + ep.CountryCode);
                    sb.AppendLine("EpCountry=" + ep.Country);
                    sb.AppendLine("EpIsAlert=" + ep.IsAlert);
                    sb.AppendLine("EpIsRestricted=" + ep.IsRestricted);
                    sb.AppendLine("EpStatusText=" + ep.StatusText);
                    sb.AppendLine("EpAiExitIp=" + ep.AiExitIp);
                    sb.AppendLine("EpAiExitCountryCode=" + ep.AiExitCountryCode);
                    sb.AppendLine("EpAiIpMatched=" + ep.AiIpMatched);
                    if (ep.Risk != null)
                    {
                        sb.AppendLine("EpRisk_Type=" + ep.Risk.IpTypeLabel);
                        sb.AppendLine("EpRisk_Score=" + ep.Risk.RiskScore + "% " + ep.Risk.RiskLevelLabel);
                        sb.AppendLine("EpRisk_Native=" + ep.Risk.NativeLabel + " (RIR=" + ep.Risk.RirName + ", RDAP=" + ep.Risk.RdapCountry + ")");
                        sb.AppendLine("EpRisk_Shared=" + ep.Risk.SharedUsersLabel);
                        sb.AppendLine("EpRisk_Numeric=" + ep.Risk.IpNumeric);
                    }

                    sb.AppendLine("EpCheck_Summary=" + (epCheck != null ? epCheck.SummaryText : "NULL"));

                    if (info.IsError || string.IsNullOrWhiteSpace(info.PublicIp) || string.IsNullOrWhiteSpace(info.LocalIp) || info.Risk == null)
                    {
                        allPassed = false;
                    }
                    if (ep.IsError || !ep.SiteOk || !ep.ApiOk || string.IsNullOrWhiteSpace(ep.CountryCode) || ep.CountryCode == "--")
                    {
                        allPassed = false;
                    }
                    if (epCheck == null || string.IsNullOrWhiteSpace(epCheck.SummaryText))
                    {
                        allPassed = false;
                    }
                }
            }
            catch (Exception ex)
            {
                allPassed = false;
                sb.AppendLine("Exception=" + ex.ToString());
            }

            sb.AppendLine("Overall=" + (allPassed ? "PASS" : "FAIL"));
            string output = sb.ToString();
            Console.WriteLine(output.TrimEnd());
            try
            {
                File.WriteAllText(outPath, output, Encoding.UTF8);
            }
            catch
            {
            }

            return allPassed ? 0 : 1;
        }
    }
}
