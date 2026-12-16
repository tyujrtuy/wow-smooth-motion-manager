using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using System.Management;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace WowRTX30Manager
{
    // ==========================================
    // 视觉样式定义 (Prism Dark Engineering Palette)
    // ==========================================
    public static class P
    {
        public static readonly SolidColorBrush Bg = Make("#0A0B0E");
        public static readonly SolidColorBrush Panel = Make("#111318");
        public static readonly SolidColorBrush Card = Make("#161920");
        public static readonly SolidColorBrush InputBg = Make("#0D0F14");
        public static readonly SolidColorBrush BorderBlack = Make("#050608");
        public static readonly SolidColorBrush Line = Make("#1E222D");
        public static readonly SolidColorBrush Line2 = Make("#2A303F");

        public static readonly SolidColorBrush Ink = Make("#E2E8F0");
        public static readonly SolidColorBrush Muted = Make("#8A95A5");
        public static readonly SolidColorBrush Dim = Make("#555F73");

        public static readonly SolidColorBrush Accent = Make("#1785D1");
        public static readonly SolidColorBrush AccentCyan = Make("#38BDF8");
        public static readonly SolidColorBrush AccentGreen = Make("#4EBA6F");
        public static readonly SolidColorBrush AccentGold = Make("#E5A93C");
        public static readonly SolidColorBrush AccentRed = Make("#D9534F");

        public static readonly SolidColorBrush BtnPrimaryBg = Make("#0E3652");
        public static readonly SolidColorBrush BtnSecBg = Make("#1C202A");
        public static readonly SolidColorBrush BtnSecBorder = Make("#2C3242");
        public static readonly SolidColorBrush BtnStopBg = Make("#3A1414");
        public static readonly SolidColorBrush BtnStopBorder = Make("#6E2424");

        public static readonly FontFamily Ui = new FontFamily("Segoe UI, Microsoft YaHei UI, PingFang SC, sans-serif");
        public static readonly FontFamily Mono = new FontFamily("Consolas, Cascadia Code, JetBrains Mono, monospace");

        public static SolidColorBrush Make(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
    }

    // ==========================================
    // 兼容性检测与规则引擎 (对齐 RTX Encore v2.7.0)
    // ==========================================
    public static class CompatibilityEngine
    {
        public static readonly string[] SUPPORTED_DRIVERS_RTX30_PLUS = new string[] {
            "621.47", "621.40", "621.35", "621.24", "621.14", "621.01",
            "620.12", "617.42", "617.14", "616.92", "616.64", "591.86"
        };

        public static readonly string[] SUPPORTED_DRIVERS_RTX20 = new string[] {
            "621.47", "621.40", "621.35", "621.24", "621.14", "621.01"
        };

        public static string ClassifyGpu(string gpuName)
        {
            if (string.IsNullOrEmpty(gpuName)) return "non_nvidia";

            bool looksNvidia =
                gpuName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpuName.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpuName.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpuName.IndexOf("GTX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpuName.IndexOf("Quadro", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!looksNvidia) return "non_nvidia";

            if (Regex.IsMatch(gpuName, @"RTX\s*50\d{2}", RegexOptions.IgnoreCase)) return "rtx50";
            if (Regex.IsMatch(gpuName, @"RTX\s*40\d{2}", RegexOptions.IgnoreCase)) return "rtx40";
            if (Regex.IsMatch(gpuName, @"RTX\s*30\d{2}", RegexOptions.IgnoreCase)) return "rtx30";
            if (Regex.IsMatch(gpuName, @"RTX\s*20\d{2}", RegexOptions.IgnoreCase)) return "rtx20";
            if (gpuName.IndexOf("GTX", StringComparison.OrdinalIgnoreCase) >= 0) return "gtx";
            if (gpuName.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0) return "rtx_other";
            return "non_rtx_nv";
        }

        public static string ParseNvidiaDriverShortVersion(string rawWmiDriverVersion)
        {
            if (string.IsNullOrEmpty(rawWmiDriverVersion)) return "";
            string trimmed = rawWmiDriverVersion.Trim();
            string[] parts = trimmed.Split('.');
            if (parts.Length == 4 && parts[2].Length >= 1 && parts[3].Length >= 1)
            {
                string part2 = parts[2];
                string part3 = parts[3].PadLeft(4, '0');
                if (part3.Length > 4) part3 = part3.Substring(part3.Length - 4);
                string combined = part2.Substring(part2.Length - 1) + part3;
                if (combined.Length == 5)
                {
                    return combined.Insert(3, ".");
                }
            }

            string digits = trimmed.Replace(".", "");
            if (digits.Length >= 5)
            {
                string last5 = digits.Substring(digits.Length - 5);
                return last5.Insert(3, ".");
            }
            return trimmed;
        }

        public static bool IsDriverSupported(string gpuClass, string driverShortVer)
        {
            if (string.IsNullOrEmpty(driverShortVer)) return false;
            string[] allowlist;
            if (gpuClass == "rtx20")
            {
                allowlist = SUPPORTED_DRIVERS_RTX20;
            }
            else if (gpuClass == "rtx30" || gpuClass == "rtx40" || gpuClass == "rtx50" || gpuClass == "rtx_other")
            {
                allowlist = SUPPORTED_DRIVERS_RTX30_PLUS;
            }
            else
            {
                return false;
            }

            foreach (string item in allowlist)
            {
                if (item.Equals(driverShortVer.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool SupportsDx11SmoothMotion(string gpuClass)
        {
            return (gpuClass == "rtx30" || gpuClass == "rtx40" || gpuClass == "rtx50" || gpuClass == "rtx_other");
        }

        public static string GetSupportedDriversText(string gpuClass)
        {
            if (gpuClass == "rtx20")
            {
                return string.Join(" / ", SUPPORTED_DRIVERS_RTX20);
            }
            return string.Join(" / ", SUPPORTED_DRIVERS_RTX30_PLUS);
        }

        public static string DetectPeArchitecture(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return "unknown";
            try
            {
                using (FileStream fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    if (fs.Length < 64) return "unknown";
                    ushort mz = br.ReadUInt16();
                    if (mz != 0x5A4D) return "unknown";

                    fs.Seek(0x3C, SeekOrigin.Begin);
                    int peOffset = br.ReadInt32();
                    if (peOffset < 0 || peOffset + 6 > fs.Length) return "unknown";

                    fs.Seek(peOffset, SeekOrigin.Begin);
                    uint peSig = br.ReadUInt32();
                    if (peSig != 0x00004550) return "unknown";

                    ushort machine = br.ReadUInt16();
                    if (machine == 0x8664) return "x64";
                    if (machine == 0x014C) return "x86";
                    if (machine == 0xAA64) return "arm64";
                    return "unknown";
                }
            }
            catch
            {
                return "unknown";
            }
        }

        public static string ParseConfigWtfGxApi(string configWtfPath)
        {
            if (string.IsNullOrEmpty(configWtfPath) || !File.Exists(configWtfPath))
            {
                return "d3d12_default";
            }

            try
            {
                using (FileStream fs = new FileStream(configWtfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        Match m = Regex.Match(line, @"^\s*SET\s+GxApi\s+""([^""]+)""", RegexOptions.IgnoreCase);
                        if (m.Success)
                        {
                            string val = m.Groups[1].Value.Trim();
                            if (val.IndexOf("D3D12", StringComparison.OrdinalIgnoreCase) >= 0) return "d3d12";
                            if (val.IndexOf("D3D11", StringComparison.OrdinalIgnoreCase) >= 0) return "d3d11";
                            if (val.IndexOf("D3D9", StringComparison.OrdinalIgnoreCase) >= 0) return "d3d9";
                            if (val.IndexOf("OpenGL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                val.Equals("GL", StringComparison.OrdinalIgnoreCase)) return "opengl";
                            return "unknown:" + val;
                        }
                    }
                }
            }
            catch { }

            return "d3d12_default";
        }

        public static string NormalizeGameApi(string gameGxApi)
        {
            if (string.IsNullOrEmpty(gameGxApi) || gameGxApi == "d3d12_default") return "d3d12";
            return gameGxApi.ToLowerInvariant();
        }

        public static string EvaluateApiStatus(
            string gpuClass,
            string gameGxApi,
            string jsoncApi,
            bool proxyDeployed,
            out string severity)
        {
            string normGame = NormalizeGameApi(gameGxApi);
            string normJsonc = string.IsNullOrEmpty(jsoncApi) ? "" : jsoncApi.Trim().ToLowerInvariant();

            if (normGame == "d3d9" || normGame == "opengl" || normGame.StartsWith("unknown:"))
            {
                severity = "error";
                return "不支持 DirectX 9 / OpenGL（Smooth Motion 仅支持 DX12/DX11，部署时将切为 DX12）";
            }

            if (gpuClass == "rtx20" && (normGame == "d3d11" || (proxyDeployed && normJsonc == "d3d11")))
            {
                severity = "warn";
                return "RTX 20 仅支持 DirectX 12（不支持 DX11，需切回 DX12）";
            }

            if (proxyDeployed && !string.IsNullOrEmpty(normJsonc) && normGame != normJsonc)
            {
                severity = "warn";
                return string.Format("接口不一致：游戏 {0} ≠ 配置 {1}（Smooth Motion 不会生效）",
                    normGame.ToUpperInvariant(), normJsonc);
            }

            if (normGame == "d3d11")
            {
                severity = "ok";
                if (proxyDeployed)
                {
                    return "DirectX 11（游戏与配置已同步 · 魔兽建议优先 DX12）";
                }
                return "DirectX 11（RTX 30 兼容，部署时可选择切 DX12 或保留 DX11）";
            }

            severity = "ok";
            if (gameGxApi == "d3d12_default")
            {
                return proxyDeployed ? "DirectX 12（默认 · 已与配置同步 ✓）" : "DirectX 12（客户端默认）";
            }
            return proxyDeployed ? "DirectX 12（游戏与配置已同步 ✓）" : "DirectX 12（推荐）";
        }

        public static bool CanDeploy(
            string gpuClass,
            string driverShortVer,
            bool driverSupported,
            string exeArch,
            out string blockCode,
            out string blockTitle,
            out string blockMessage)
        {
            blockCode = "ok";
            blockTitle = "";
            blockMessage = "";

            if (exeArch == "x86")
            {
                blockCode = "x86";
                blockTitle = "客户端不支持 (32 位)";
                blockMessage = "检测到当前目录内为 32 位 (x86) 客户端程序。RTX Encore 仅提供 64 位代理且不支持 DX9 / 32 位老端（如早期 1.12 / 3.3.5 客户端），无法开启补帧。";
                return false;
            }

            if (gpuClass == "non_nvidia" || gpuClass == "gtx" || gpuClass == "non_rtx_nv")
            {
                blockCode = "unsupported_gpu";
                blockTitle = "显卡不支持";
                blockMessage = "Smooth Motion 补帧仅支持 NVIDIA GeForce RTX 显卡（RTX 20/30 实验或代理启用，RTX 40/50 原生支持），当前显卡无法使用本工具。";
                return false;
            }

            if (gpuClass == "rtx40" || gpuClass == "rtx50")
            {
                blockCode = "rtx40_50_native";
                blockTitle = "请改用 NVIDIA App 原生开关";
                blockMessage = "检测到 RTX 40 / RTX 50 系显卡：NVIDIA 官方已在驱动及 NVIDIA App 中原生开放 Smooth Motion，请直接在 NVIDIA App 的《魔兽世界》图形设置里开启，无需使用本工具注入代理文件。";
                return false;
            }

            if (!driverSupported && gpuClass != "unknown")
            {
                blockCode = "unsupported_driver";
                blockTitle = "驱动版本不在精确白名单内";
                string verDisp = string.IsNullOrEmpty(driverShortVer) ? "未知" : driverShortVer;
                string seriesDesc = (gpuClass == "rtx20") ? "RTX 20 共 6 个" : "RTX 30 共 12 个";
                blockMessage = string.Format(
                    "检测到当前 NVIDIA 驱动为 {0}，不在 RTX Encore v2.7.0 精确白名单内（驱动签名匹配不通过时 Smooth Motion 会被拒绝）。\n\n推荐安装 621.47。\n全部支持版本（{1}）：\n{2}",
                    verDisp, seriesDesc, GetSupportedDriversText(gpuClass));
                return false;
            }

            return true;
        }

        public static readonly string[] CONFLICT_DLLS = new string[] {
            "dxgi.dll", "d3d12.dll", "d3d11.dll", "version.dll", "dinput8.dll",
            "nvapi64.dll", "nvngx_dlss.dll", "nvngx_dlssg.dll", "OptiScaler.dll", "ReShade64.dll"
        };

        public static List<string> ScanConflictFiles(string clientDir, bool includeMetadata)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrEmpty(clientDir) || !Directory.Exists(clientDir)) return results;

            List<string> candidateNames = new List<string>();
            foreach (string dll in CONFLICT_DLLS)
            {
                if (!candidateNames.Contains(dll)) candidateNames.Add(dll);
            }

            try
            {
                string[] addons = Directory.GetFiles(clientDir, "DLSSG-SM86*.addon64");
                if (addons != null)
                {
                    foreach (string p in addons)
                    {
                        string fn = Path.GetFileName(p);
                        bool dup = false;
                        foreach (string ex in candidateNames)
                        {
                            if (ex.Equals(fn, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
                        }
                        if (!dup) candidateNames.Add(fn);
                    }
                }
            }
            catch { }

            foreach (string fn in candidateNames)
            {
                try
                {
                    string dp = Path.Combine(clientDir, fn);
                    if (!File.Exists(dp)) continue;

                    FileInfo fi = new FileInfo(dp);
                    bool isSuspectedProxyDup =
                        fi.Length > (30L * 1024L * 1024L) &&
                        (fn.Equals("dxgi.dll", StringComparison.OrdinalIgnoreCase) ||
                         fn.Equals("version.dll", StringComparison.OrdinalIgnoreCase) ||
                         fn.Equals("dinput8.dll", StringComparison.OrdinalIgnoreCase));

                    if (includeMetadata)
                    {
                        string tag = isSuspectedProxyDup ? " [疑似重复补帧副本]" : "";
                        results.Add(string.Format("{0} ({1} B, {2:yyyy-MM-dd HH:mm:ss}){3}",
                            fn, fi.Length, fi.LastWriteTime, tag));
                    }
                    else
                    {
                        results.Add(fn + (isSuspectedProxyDup ? " (疑似重复补帧副本)" : ""));
                    }
                }
                catch { }
            }
            return results;
        }

        public static int GetGpuSelectionPriority(string gpuClass)
        {
            if (gpuClass == "rtx30") return 100;
            if (gpuClass == "rtx20") return 90;
            if (gpuClass == "rtx40") return 80;
            if (gpuClass == "rtx50") return 80;
            if (gpuClass == "rtx_other") return 70;
            if (gpuClass == "gtx") return 30;
            if (gpuClass == "non_rtx_nv") return 20;
            return 0;
        }

        public static bool LooksLikeRealIntegratedGpu(string gpuName)
        {
            if (string.IsNullOrEmpty(gpuName)) return false;
            if (ClassifyGpu(gpuName) != "non_nvidia") return false;

            string[] virtualMarkers = new string[] {
                "Microsoft Basic", "Virtual", "Parsec", "Indirect", "LuminonCore",
                "IddSample", "Oray", "ToDesk", "Sunlogin", "Citrix", "VMware", "QXL"
            };
            foreach (string vm in virtualMarkers)
            {
                if (gpuName.IndexOf(vm, StringComparison.OrdinalIgnoreCase) >= 0) return false;
            }

            string[] igpuMarkers = new string[] {
                "Intel", "UHD", "Iris", "HD Graphics", "AMD", "Radeon", "Vega"
            };
            foreach (string im in igpuMarkers)
            {
                if (gpuName.IndexOf(im, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public static int GetWindowsBuildNumber()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("CurrentBuild") ?? key.GetValue("CurrentBuildNumber");
                        if (val != null)
                        {
                            int b = 0;
                            if (int.TryParse(val.ToString().Trim(), out b)) return b;
                        }
                    }
                }
            }
            catch { }
            return 0;
        }

        public static int ReadHagsRegistryValue()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("HwSchMode");
                        if (val != null)
                        {
                            return Convert.ToInt32(val);
                        }
                    }
                }
            }
            catch { }
            return -1;
        }

        public static string BuildHagsActionText(int buildNumber, bool isWin10Default)
        {
            if (buildNumber >= 26100)
            {
                return "Windows 未开启「硬件加速 GPU 调度」：点右侧打开系统显示卡设置，展开顶部「高级图形设置」开启「硬件加速 GPU 调度」并重启电脑。";
            }
            if (buildNumber >= 22000)
            {
                return "Windows 未开启「硬件加速 GPU 调度/计划」：点右侧打开系统图形设置，进入「更改默认图形设置」（或展开「高级图形设置」）开启并重启电脑。";
            }
            string prefix = isWin10Default ? "Win10 默认未开启「硬件加速 GPU 计划」" : "Windows 未开启「硬件加速 GPU 计划」";
            return prefix + "：点右侧打开系统图形设置，开启顶部「硬件加速 GPU 计划」并重启电脑。";
        }

        public static string EvaluateHagsStatus(int buildNumber, int hwSchMode, out string severity, out string guidance)
        {
            if (buildNumber > 0 && buildNumber < 19041)
            {
                severity = "error";
                guidance = "当前 Windows 10 版本过旧（Build " + buildNumber + " < 19041），不支持「硬件加速 GPU 计划/调度」，Smooth Motion 无法生效，请先升级系统。";
                return "unsupported_os";
            }
            if (hwSchMode == 2)
            {
                severity = "ok";
                guidance = "已开启（如刚修改开关请先重启电脑）。";
                return "enabled";
            }
            if (hwSchMode == 1)
            {
                severity = "warn";
                guidance = BuildHagsActionText(buildNumber, false);
                return "disabled";
            }
            if (buildNumber >= 19041 && buildNumber < 22000)
            {
                severity = "warn";
                guidance = BuildHagsActionText(buildNumber, true);
                return "default_off_win10";
            }
            severity = "default";
            guidance = BuildHagsActionText(buildNumber, false);
            return "default_os";
        }

        public static string MapClientDirToBnetGameKey(string clientDir)
        {
            if (string.IsNullOrEmpty(clientDir)) return "";
            string leaf = Path.GetFileName(clientDir.TrimEnd('\\', '/'));
            if (string.IsNullOrEmpty(leaf)) return "";
            string lower = leaf.ToLowerInvariant();
            if (lower == "_retail_") return "wow";
            if (lower == "_classic_") return "wow_classic";
            if (lower == "_classic_era_" || lower == "_anniversary_") return "wow_classic_era";
            if (lower == "_forever_") return "wowf";
            if (lower == "_ptr_") return "wow_ptr";
            if (lower == "_xptr_") return "wow_ptr_x";
            if (lower == "_beta_") return "wow_beta";
            if (lower == "_classic_ptr_") return "wow_classic_ptr";
            if (lower == "_classic_beta_") return "wow_classic_beta";
            return "";
        }

        public static string DetectBattleNetD3d11Arg(string clientDir, string customConfigPath)
        {
            try
            {
                string branchKey = MapClientDirToBnetGameKey(clientDir);
                if (string.IsNullOrEmpty(branchKey)) return "";

                string cfgPath = !string.IsNullOrEmpty(customConfigPath)
                    ? customConfigPath
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Battle.net\Battle.net.config");
                if (string.IsNullOrEmpty(cfgPath) || !File.Exists(cfgPath)) return "";

                string json;
                using (FileStream fs = new FileStream(cfgPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    json = sr.ReadToEnd();
                }

                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> root = ser.Deserialize<Dictionary<string, object>>(json);
                if (root == null || !root.ContainsKey("Games")) return "";
                Dictionary<string, object> games = root["Games"] as Dictionary<string, object>;
                if (games == null || !games.ContainsKey(branchKey)) return "";
                Dictionary<string, object> gameObj = games[branchKey] as Dictionary<string, object>;
                if (gameObj == null || !gameObj.ContainsKey("AdditionalLaunchArguments") || gameObj["AdditionalLaunchArguments"] == null)
                    return "";

                string argsStr = gameObj["AdditionalLaunchArguments"].ToString();
                Match m = Regex.Match(argsStr, @"(?:^|\s)(-d3d11(?:legacy)?)(?:\s|$)", RegexOptions.IgnoreCase);
                if (m.Success) return m.Groups[1].Value;
            }
            catch { }
            return "";
        }

        public static string ParseConfigWtfGxAdapter(string configWtfPath)
        {
            if (string.IsNullOrEmpty(configWtfPath) || !File.Exists(configWtfPath)) return "";
            try
            {
                using (FileStream fs = new FileStream(configWtfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        Match m = Regex.Match(line, @"^\s*SET\s+GxAdapter\s+(?:""([^""]*)""|(\S+))", RegexOptions.IgnoreCase);
                        if (m.Success)
                        {
                            string v = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                            return (v ?? "").Trim();
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        public static bool IsAdapterPointingToIntegratedGpu(string gxAdapterValue)
        {
            if (string.IsNullOrEmpty(gxAdapterValue)) return false;
            return LooksLikeRealIntegratedGpu(gxAdapterValue);
        }

        public static string ReadWindowsGpuPreference(string exeFullPath)
        {
            if (string.IsNullOrEmpty(exeFullPath)) return "";
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    if (key == null) return "";
                    string[] names = key.GetValueNames();
                    foreach (string n in names)
                    {
                        if (n.Equals(exeFullPath, StringComparison.OrdinalIgnoreCase))
                        {
                            object v = key.GetValue(n);
                            return v != null ? v.ToString() : "";
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        public static bool IsHighPerfGpuPreference(string prefValue)
        {
            if (string.IsNullOrEmpty(prefValue)) return false;
            return Regex.IsMatch(prefValue, @"(?:^|;)GpuPreference=2(?:;|$)", RegexOptions.IgnoreCase);
        }

        public static string MergeHighPerfGpuPreference(string existingValue)
        {
            List<string> kept = new List<string>();
            if (!string.IsNullOrEmpty(existingValue))
            {
                string[] parts = existingValue.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    string trimmed = part.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;
                    int eqIdx = trimmed.IndexOf('=');
                    string k = eqIdx > 0 ? trimmed.Substring(0, eqIdx).Trim() : trimmed;
                    if (!k.Equals("GpuPreference", StringComparison.OrdinalIgnoreCase))
                    {
                        kept.Add(trimmed);
                    }
                }
            }
            kept.Add("GpuPreference=2");
            return string.Join(";", kept.ToArray()) + ";";
        }

        public static bool WriteWindowsHighPerfGpuPreference(string exeFullPath, out string errMsg)
        {
            errMsg = "";
            if (string.IsNullOrEmpty(exeFullPath))
            {
                errMsg = "客户端路径为空";
                return false;
            }
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    if (key == null)
                    {
                        errMsg = "无法打开 UserGpuPreferences 注册表项";
                        return false;
                    }
                    string targetName = exeFullPath;
                    string existingVal = "";
                    string[] names = key.GetValueNames();
                    foreach (string n in names)
                    {
                        if (n.Equals(exeFullPath, StringComparison.OrdinalIgnoreCase))
                        {
                            targetName = n;
                            object v = key.GetValue(n);
                            existingVal = v != null ? v.ToString() : "";
                            break;
                        }
                    }
                    string merged = MergeHighPerfGpuPreference(existingVal);
                    key.SetValue(targetName, merged, RegistryValueKind.String);
                    return true;
                }
            }
            catch (Exception ex)
            {
                errMsg = ex.Message;
                return false;
            }
        }

        public static List<string> DetectRunningOverlayProcesses()
        {
            List<string> found = new List<string>();
            try
            {
                Process[] procs = Process.GetProcesses();
                if (procs == null) return found;
                foreach (Process p in procs)
                {
                    try
                    {
                        string pn = p.ProcessName ?? "";
                        string label = null;
                        if (pn.Equals("RTSS", StringComparison.OrdinalIgnoreCase) ||
                            pn.Equals("RTSSHooksLoader64", StringComparison.OrdinalIgnoreCase))
                            label = "RTSS (微星小飞机统计)";
                        else if (pn.Equals("Overwolf", StringComparison.OrdinalIgnoreCase) ||
                                 pn.Equals("OverwolfBrowser", StringComparison.OrdinalIgnoreCase))
                            label = "Overwolf";
                        else if (pn.Equals("SpecialK", StringComparison.OrdinalIgnoreCase) ||
                                 pn.Equals("SKIF", StringComparison.OrdinalIgnoreCase))
                            label = "SpecialK";

                        if (label != null && !found.Contains(label))
                        {
                            found.Add(label);
                        }
                    }
                    catch { }
                    finally
                    {
                        try { p.Dispose(); } catch { }
                    }
                }
            }
            catch { }
            return found;
        }
    }

    // ==========================================
    // 管理器日志与异常堆栈持久化
    // ==========================================
    public static class ManagerLogger
    {
        private static readonly object _sync = new object();
        private static readonly List<string> _sessionLines = new List<string>();
        private const int MAX_SESSION_LINES = 2000;
        private const long MAX_LOG_BYTES = 1024 * 1024;

        public static string LogFilePath
        {
            get { return Path.Combine(Path.GetTempPath(), "WoW_SmoothMotion_Manager.log"); }
        }

        public static string CrashFilePath
        {
            get { return Path.Combine(Path.GetTempPath(), "WoW_SmoothMotion_Manager_Crash.log"); }
        }

        public static void Init()
        {
            lock (_sync)
            {
                try
                {
                    if (File.Exists(LogFilePath))
                    {
                        FileInfo fi = new FileInfo(LogFilePath);
                        if (fi.Length > MAX_LOG_BYTES)
                        {
                            File.WriteAllText(LogFilePath,
                                string.Format("[{0:yyyy-MM-dd HH:mm:ss}] [ROTATE] 日志超过 1 MB，已自动轮转重置。{1}",
                                    DateTime.Now, Environment.NewLine),
                                new UTF8Encoding(false));
                        }
                    }

                    string exeLoc = "";
                    try { exeLoc = Assembly.GetExecutingAssembly().Location; } catch { }

                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(string.Format("=== Session Start {0:yyyy-MM-dd HH:mm:ss} ===", DateTime.Now));
                    sb.AppendLine("ExePath: " + exeLoc);
                    sb.AppendLine("OSVersion: " + Environment.OSVersion + " | Is64BitProcess: " + Environment.Is64BitProcess);
                    sb.AppendLine("ClrVersion: " + Environment.Version);
                    File.AppendAllText(LogFilePath, sb.ToString(), new UTF8Encoding(false));
                }
                catch { }
            }
        }

        public static void Log(string message)
        {
            string line = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}", DateTime.Now, message ?? "");
            lock (_sync)
            {
                _sessionLines.Add(line);
                if (_sessionLines.Count > MAX_SESSION_LINES)
                {
                    _sessionLines.RemoveAt(0);
                }

                try
                {
                    File.AppendAllText(LogFilePath, line + Environment.NewLine, new UTF8Encoding(false));
                }
                catch { }
            }
        }

        public static void LogException(string source, Exception ex)
        {
            LogException(source, (object)ex);
        }

        public static void LogException(string source, object exObj)
        {
            string detail = exObj != null ? exObj.ToString() : "(null exception object)";
            string summary = (exObj is Exception) ? ((Exception)exObj).Message : detail;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("=== EXCEPTION [{0:yyyy-MM-dd HH:mm:ss}] Source: {1} ===", DateTime.Now, source ?? "Unknown"));
            sb.AppendLine(detail);
            sb.AppendLine("=== END EXCEPTION ===");
            string block = sb.ToString();

            lock (_sync)
            {
                _sessionLines.Add(string.Format("[{0:yyyy-MM-dd HH:mm:ss}] [EXCEPTION/{1}] {2}", DateTime.Now, source ?? "Unknown", summary));
                if (_sessionLines.Count > MAX_SESSION_LINES)
                {
                    _sessionLines.RemoveAt(0);
                }

                try { File.AppendAllText(LogFilePath, block, new UTF8Encoding(false)); } catch { }
                try { File.AppendAllText(CrashFilePath, block, new UTF8Encoding(false)); } catch { }
            }
        }

        public static string GetSessionLogText()
        {
            lock (_sync)
            {
                return string.Join(Environment.NewLine, _sessionLines.ToArray());
            }
        }
    }

    // ==========================================
    // 一键诊断包导出工具（免个人隐私打包，无 DRS 依赖）
    // ==========================================
    public static class DiagnosticExporter
    {
        private static readonly string[] WOW_PROCESS_NAMES = new string[] {
            "Wow", "WowClassic", "WowT", "WowB", "WowClassicT", "WowClassicB"
        };

        private static readonly Regex SAFE_GRAPHICS_CVAR_REGEX = new Regex(
            @"^\s*SET\s+(GxApi|GxAdapter|gxMaximize|gxWindow|gxRefresh|maxFPS|maxFPSBk|vsync|ResampleQuality|RenderScale|ffxAntiAliasingMode|gxTripleBuffer|graphicsQuality|RAIDgraphicsQuality|gxMonitor|gxAspect|useMaxFPS|useMaxFPSBk)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string ExportBundle(
            string outputZipPath,
            string wowRootDir,
            string clientDir,
            string exeName,
            string gpuClass,
            string driverShortVer,
            bool driverSupported,
            string expectedWinmmSha256,
            string encoreVersion,
            List<string> branchDirs)
        {
            if (string.IsNullOrEmpty(outputZipPath))
            {
                string targetDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
                {
                    targetDir = AppDomain.CurrentDomain.BaseDirectory;
                }
                if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
                {
                    targetDir = Path.GetTempPath();
                }
                string fileName = "WoW_SmoothMotion_Diag_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip";
                outputZipPath = Path.Combine(targetDir, fileName);
            }

            string parentDir = Path.GetDirectoryName(outputZipPath);
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            List<string> notes = new List<string>();
            string tempZipPath = outputZipPath + ".tmp";

            try
            {
                using (FileStream zipFs = new FileStream(tempZipPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (ZipArchive zip = new ZipArchive(zipFs, ZipArchiveMode.Create, false, Encoding.UTF8))
                {
                    if (File.Exists(ManagerLogger.LogFilePath))
                    {
                        AddFileEntrySafe(zip, ManagerLogger.LogFilePath, "manager_logs/WoW_SmoothMotion_Manager.log", notes, 512 * 1024, 512 * 1024);
                    }
                    else
                    {
                        notes.Add("Skipped missing manager log: " + ManagerLogger.LogFilePath);
                    }

                    if (File.Exists(ManagerLogger.CrashFilePath))
                    {
                        AddFileEntrySafe(zip, ManagerLogger.CrashFilePath, "manager_logs/WoW_SmoothMotion_Manager_Crash.log", notes, 512 * 1024, 512 * 1024);
                    }

                    if (!string.IsNullOrEmpty(clientDir) && Directory.Exists(clientDir))
                    {
                        string jsoncPath = Path.Combine(clientDir, "rtx-encore.jsonc");
                        if (File.Exists(jsoncPath))
                        {
                            AddFileEntrySafe(zip, jsoncPath, "client_config/rtx-encore.jsonc", notes, 2 * 1024 * 1024, 512 * 1024);
                        }
                        else
                        {
                            notes.Add("Skipped missing config: " + jsoncPath);
                        }

                        string encoreLogsDir = Path.Combine(clientDir, "rtx-encore-logs");
                        if (Directory.Exists(encoreLogsDir))
                        {
                            CollectDirectoryFiles(zip, encoreLogsDir, encoreLogsDir, "rtx-encore-logs", 0, 2, notes);
                        }
                        else
                        {
                            notes.Add("Skipped missing directory: " + encoreLogsDir);
                        }
                    }

                    string summary = BuildSummaryText(
                        wowRootDir, clientDir, exeName, gpuClass, driverShortVer,
                        driverSupported, expectedWinmmSha256, encoreVersion, branchDirs, notes);
                    AddTextEntry(zip, "00_summary.txt", summary);
                }

                if (File.Exists(outputZipPath))
                {
                    File.Delete(outputZipPath);
                }
                File.Move(tempZipPath, outputZipPath);
                return outputZipPath;
            }
            catch
            {
                try { if (File.Exists(tempZipPath)) File.Delete(tempZipPath); } catch { }
                throw;
            }
        }

        private static void CollectDirectoryFiles(
            ZipArchive zip,
            string baseDir,
            string currentDir,
            string archivePrefix,
            int depth,
            int maxDepth,
            List<string> notes)
        {
            try
            {
                foreach (string filePath in Directory.GetFiles(currentDir))
                {
                    string rel = filePath.Substring(baseDir.Length).TrimStart('\\', '/').Replace('\\', '/');
                    string entryName = archivePrefix + "/" + rel;
                    AddFileEntrySafe(zip, filePath, entryName, notes, 5 * 1024 * 1024, 512 * 1024);
                }

                if (depth < maxDepth)
                {
                    foreach (string subDir in Directory.GetDirectories(currentDir))
                    {
                        CollectDirectoryFiles(zip, baseDir, subDir, archivePrefix, depth + 1, maxDepth, notes);
                    }
                }
            }
            catch (Exception ex)
            {
                notes.Add("Error scanning " + currentDir + ": " + ex.Message);
            }
        }

        private static void AddTextEntry(ZipArchive zip, string entryName, string text)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using (Stream es = entry.Open())
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(text ?? "");
                es.Write(bytes, 0, bytes.Length);
            }
        }

        private static void AddFileEntrySafe(
            ZipArchive zip,
            string sourcePath,
            string entryName,
            List<string> notes,
            long maxFullBytes,
            int tailBytesIfLarge)
        {
            try
            {
                using (FileStream fs = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long len = fs.Length;
                    string ext = Path.GetExtension(sourcePath).ToLowerInvariant();
                    bool isTextLike = (ext == ".log" || ext == ".txt" || ext == ".json" || ext == ".jsonc" || ext == ".csv");

                    if (len <= maxFullBytes)
                    {
                        ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                        using (Stream es = entry.Open())
                        {
                            fs.CopyTo(es);
                        }
                        notes.Add(string.Format("Included: {0} ({1} B)", entryName, len));
                    }
                    else if (isTextLike)
                    {
                        long startPos = Math.Max(0, len - tailBytesIfLarge);
                        fs.Seek(startPos, SeekOrigin.Begin);
                        ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                        using (Stream es = entry.Open())
                        {
                            string header = string.Format(
                                "=== TRUNCATED: original size {0} B exceeds limit {1} B; showing last {2} B ==={3}",
                                len, maxFullBytes, len - startPos, Environment.NewLine);
                            byte[] hdrBytes = new UTF8Encoding(false).GetBytes(header);
                            es.Write(hdrBytes, 0, hdrBytes.Length);
                            fs.CopyTo(es);
                        }
                        notes.Add(string.Format("Truncated (tail {0} B kept): {1} (original {2} B)", len - startPos, entryName, len));
                    }
                    else
                    {
                        FileInfo fi = new FileInfo(sourcePath);
                        notes.Add(string.Format("Skipped large binary: {0} ({1} B, LastWrite={2:yyyy-MM-dd HH:mm:ss})",
                            entryName, len, fi.LastWriteTime));
                    }
                }
            }
            catch (Exception ex)
            {
                notes.Add("Failed reading " + sourcePath + ": " + ex.Message);
            }
        }

        private static string ReadWindowsVersionSummary()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        string prod = (key.GetValue("ProductName") ?? "").ToString();
                        string disp = (key.GetValue("DisplayVersion") ?? key.GetValue("ReleaseId") ?? "").ToString();
                        string build = (key.GetValue("CurrentBuild") ?? key.GetValue("CurrentBuildNumber") ?? "").ToString();
                        string ubr = (key.GetValue("UBR") ?? "").ToString();

                        int buildNum = 0;
                        int.TryParse(build, out buildNum);
                        string winLabel = prod;
                        if (buildNum >= 22000 && prod.IndexOf("Windows 10", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            winLabel = prod + " (Windows 11 Build >= 22000)";
                        }
                        string fullBuild = string.IsNullOrEmpty(ubr) ? build : (build + "." + ubr);
                        return string.Format("{0} | DisplayVersion={1} | Build={2}", winLabel, disp, fullBuild);
                    }
                }
            }
            catch { }
            return Environment.OSVersion.ToString();
        }

        private static string ReadDotNetRelease()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                {
                    if (key != null)
                    {
                        object rel = key.GetValue("Release");
                        if (rel != null)
                        {
                            return string.Format("CLR {0} | NDP v4 Release={1}", Environment.Version, rel);
                        }
                    }
                }
            }
            catch { }
            return "CLR " + Environment.Version;
        }

        private static bool IsRunningAsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        private static string SafeComputeSha256(string path)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder(64);
                    for (int i = 0; i < hash.Length; i++)
                    {
                        sb.Append(hash[i].ToString("X2"));
                    }
                    return sb.ToString();
                }
            }
            catch (Exception ex)
            {
                return "(hash error: " + ex.Message + ")";
            }
        }

        private static string ExtractGraphicsConfigLines(string clientDir)
        {
            if (string.IsNullOrEmpty(clientDir)) return "(clientDir empty)";
            string wtfPath = Path.Combine(clientDir, @"WTF\Config.wtf");
            if (!File.Exists(wtfPath)) return "(WTF\\Config.wtf not found)";

            try
            {
                List<string> kept = new List<string>();
                using (FileStream fs = new FileStream(wtfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (SAFE_GRAPHICS_CVAR_REGEX.IsMatch(line))
                        {
                            kept.Add(line.Trim());
                        }
                    }
                }
                if (kept.Count == 0) return "(no matching graphics CVars in Config.wtf; client default applies)";
                return string.Join(Environment.NewLine, kept.ToArray());
            }
            catch (Exception ex)
            {
                return "(failed reading Config.wtf: " + ex.Message + ")";
            }
        }

        private static void ReadJsoncFields(string jsoncPath, out string smEnabled, out string smApi)
        {
            smEnabled = "(missing)";
            smApi = "";
            if (string.IsNullOrEmpty(jsoncPath) || !File.Exists(jsoncPath)) return;
            try
            {
                using (FileStream fs = new FileStream(jsoncPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string text = sr.ReadToEnd();
                    Match mE = Regex.Match(text, @"(?m)^\s*""smoothMotionEnabled""\s*:\s*(true|false)\b");
                    if (mE.Success) smEnabled = mE.Groups[1].Value;
                    Match mA = Regex.Match(text, @"(?m)^\s*""smoothMotionApi""\s*:\s*""([^""]+)""");
                    if (mA.Success) smApi = mA.Groups[1].Value;
                }
            }
            catch { }
        }

        private static string BuildSummaryText(
            string wowRootDir,
            string clientDir,
            string exeName,
            string gpuClass,
            string driverShortVer,
            bool driverSupported,
            string expectedWinmmSha256,
            string encoreVersion,
            List<string> branchDirs,
            List<string> notes)
        {
            StringBuilder sb = new StringBuilder();
            string exeLoc = "";
            try { exeLoc = Assembly.GetExecutingAssembly().Location; } catch { }

            sb.AppendLine("============================================================");
            sb.AppendLine("WoW Smooth Motion 诊断包摘要 (00_summary.txt)");
            sb.AppendLine("============================================================");
            sb.AppendLine();

            sb.AppendLine("[Meta]");
            sb.AppendLine(string.Format("ExportTimeLocal: {0:yyyy-MM-dd HH:mm:ss zzz}", DateTime.Now));
            sb.AppendLine(string.Format("ExportTimeUtc: {0:yyyy-MM-dd HH:mm:ss}Z", DateTime.UtcNow));
            sb.AppendLine("ManagerTarget: v6.1.0 Single-File | " + (encoreVersion ?? ""));
            sb.AppendLine("ManagerExePath: " + exeLoc);
            sb.AppendLine("IsAdministrator: " + IsRunningAsAdmin());
            sb.AppendLine();

            sb.AppendLine("[OS & Runtime]");
            sb.AppendLine("Windows: " + ReadWindowsVersionSummary());
            sb.AppendLine("Is64BitOS: " + Environment.Is64BitOperatingSystem + " | Is64BitProcess: " + Environment.Is64BitProcess);
            sb.AppendLine("DotNet: " + ReadDotNetRelease());
            List<string> runningWow = new List<string>();
            foreach (string pn in WOW_PROCESS_NAMES)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(pn);
                    if (procs != null && procs.Length > 0)
                    {
                        foreach (Process p in procs)
                        {
                            runningWow.Add(string.Format("{0} (PID={1})", p.ProcessName, p.Id));
                        }
                    }
                }
                catch { }
            }
            sb.AppendLine("RunningWoWProcesses: " + (runningWow.Count > 0 ? string.Join(", ", runningWow.ToArray()) : "(none)"));
            sb.AppendLine();

            sb.AppendLine("[GPU & Drivers]");
            sb.AppendLine(string.Format("DetectedSummary: gpuClass={0}, driverShortVer={1}, inExactAllowlist={2}, supportsDx11={3}",
                gpuClass ?? "", driverShortVer ?? "", driverSupported, CompatibilityEngine.SupportsDx11SmoothMotion(gpuClass)));
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT Name, DriverVersion, Status, AdapterCompatibility, PNPDeviceID FROM Win32_VideoController");
                int idx = 0;
                foreach (ManagementObject mo in searcher.Get())
                {
                    idx++;
                    string name = mo["Name"] != null ? mo["Name"].ToString().Trim() : "";
                    string drv = mo["DriverVersion"] != null ? mo["DriverVersion"].ToString().Trim() : "";
                    string status = mo["Status"] != null ? mo["Status"].ToString().Trim() : "";
                    string compat = mo["AdapterCompatibility"] != null ? mo["AdapterCompatibility"].ToString().Trim() : "";
                    string pnp = mo["PNPDeviceID"] != null ? mo["PNPDeviceID"].ToString().Trim() : "";
                    string itemCls = CompatibilityEngine.ClassifyGpu(name);
                    string drvDisp = (itemCls != "non_nvidia")
                        ? string.Format("{0} (short={1})", drv, CompatibilityEngine.ParseNvidiaDriverShortVersion(drv))
                        : drv;
                    sb.AppendLine(string.Format("GPU#{0}: Name={1} | DriverVersion={2} | Status={3} | Vendor={4} | PNP={5}",
                        idx, name, drvDisp, status, compat, pnp));
                }
                if (idx == 0) sb.AppendLine("(no Win32_VideoController entries)");
            }
            catch (Exception ex)
            {
                sb.AppendLine("(WMI Win32_VideoController error: " + ex.Message + ")");
            }
            sb.AppendLine();

            sb.AppendLine("[Compatibility Detection]");
            string fullExePath = (!string.IsNullOrEmpty(clientDir) && !string.IsNullOrEmpty(exeName))
                ? Path.Combine(clientDir, exeName)
                : "";
            string exeArch = CompatibilityEngine.DetectPeArchitecture(fullExePath);
            string blockCode, blockTitle, blockMsg;
            bool canDeploy = CompatibilityEngine.CanDeploy(gpuClass, driverShortVer, driverSupported, exeArch, out blockCode, out blockTitle, out blockMsg);
            string wtfPath = !string.IsNullOrEmpty(clientDir) ? Path.Combine(clientDir, @"WTF\Config.wtf") : "";
            string gameGxApi = CompatibilityEngine.ParseConfigWtfGxApi(wtfPath);
            string jsoncFile = !string.IsNullOrEmpty(clientDir) ? Path.Combine(clientDir, "rtx-encore.jsonc") : "";
            string jsoncEnabled, jsoncApi;
            ReadJsoncFields(jsoncFile, out jsoncEnabled, out jsoncApi);
            bool proxyExists = !string.IsNullOrEmpty(clientDir) && File.Exists(Path.Combine(clientDir, "winmm.dll"));
            string apiSeverity;
            string apiEval = CompatibilityEngine.EvaluateApiStatus(gpuClass, gameGxApi, jsoncApi, proxyExists, out apiSeverity);

            sb.AppendLine("ClientExeArch: " + exeArch);
            sb.AppendLine("DeployEligibility: " + canDeploy + " (code=" + blockCode + ")");
            sb.AppendLine("GameGxApi: " + gameGxApi);
            sb.AppendLine("JsoncSmoothMotionEnabled: " + jsoncEnabled);
            sb.AppendLine("JsoncSmoothMotionApi: " + (string.IsNullOrEmpty(jsoncApi) ? "(missing)" : jsoncApi));
            sb.AppendLine("ApiEvaluation: [" + apiSeverity + "] " + apiEval);
            sb.AppendLine();

            sb.AppendLine("[Environment Preflight (v6.1)]");
            int winBuild = CompatibilityEngine.GetWindowsBuildNumber();
            int hagsRaw = CompatibilityEngine.ReadHagsRegistryValue();
            string hagsSev, hagsGuide;
            string hagsEval = CompatibilityEngine.EvaluateHagsStatus(winBuild, hagsRaw, out hagsSev, out hagsGuide);
            string bnetKey = CompatibilityEngine.MapClientDirToBnetGameKey(clientDir);
            string bnetD3d11 = CompatibilityEngine.DetectBattleNetD3d11Arg(clientDir, null);
            string wtfAdapter = CompatibilityEngine.ParseConfigWtfGxAdapter(wtfPath);
            string gpuPref = CompatibilityEngine.ReadWindowsGpuPreference(fullExePath);
            List<string> overlayProcs = CompatibilityEngine.DetectRunningOverlayProcesses();
            sb.AppendLine("WindowsBuildNumber: " + (winBuild > 0 ? winBuild.ToString() : "(unknown)"));
            sb.AppendLine(string.Format("HagsStatus: {0} (HwSchMode={1})", hagsEval, hagsRaw));
            sb.AppendLine("BattleNetBranchKey: " + (string.IsNullOrEmpty(bnetKey) ? "(unmapped)" : bnetKey));
            sb.AppendLine("BattleNetD3d11Arg: " + (string.IsNullOrEmpty(bnetD3d11) ? "(none)" : bnetD3d11));
            sb.AppendLine("ConfigWtfGxAdapter: " + (string.IsNullOrEmpty(wtfAdapter) ? "(auto/unset)" : wtfAdapter));
            sb.AppendLine("WindowsGpuPreference: " + (string.IsNullOrEmpty(gpuPref) ? "(unset)" : gpuPref));
            sb.AppendLine("RunningOverlayProcesses: " + (overlayProcs.Count > 0 ? string.Join(", ", overlayProcs.ToArray()) : "(none)"));
            sb.AppendLine();

            sb.AppendLine("[WoW Paths & Branches]");
            sb.AppendLine("wowRootDir: " + (string.IsNullOrEmpty(wowRootDir) ? "(empty)" : wowRootDir));
            sb.AppendLine("clientDir: " + (string.IsNullOrEmpty(clientDir) ? "(empty)" : clientDir));
            sb.AppendLine("exeName: " + (string.IsNullOrEmpty(exeName) ? "(empty)" : exeName));
            if (branchDirs != null && branchDirs.Count > 0)
            {
                sb.AppendLine("DetectedBranches: " + string.Join("; ", branchDirs.ToArray()));
            }
            else
            {
                sb.AppendLine("DetectedBranches: (none)");
            }
            sb.AppendLine();

            sb.AppendLine("[Proxy & Conflict Check]");
            if (string.IsNullOrEmpty(clientDir) || !Directory.Exists(clientDir))
            {
                sb.AppendLine("(clientDir missing or invalid; skipped file checks)");
            }
            else
            {
                string winmm = Path.Combine(clientDir, "winmm.dll");
                if (File.Exists(winmm))
                {
                    FileInfo fi = new FileInfo(winmm);
                    string actualSha = SafeComputeSha256(winmm);
                    bool matched = !string.IsNullOrEmpty(expectedWinmmSha256) &&
                                   actualSha.Equals(expectedWinmmSha256, StringComparison.OrdinalIgnoreCase);
                    sb.AppendLine(string.Format("winmm.dll: EXISTS | Size={0} B | LastWrite={1:yyyy-MM-dd HH:mm:ss} | SHA256={2} | MatchesV270={3}",
                        fi.Length, fi.LastWriteTime, actualSha, matched));
                }
                else
                {
                    sb.AppendLine("winmm.dll: MISSING");
                }

                string[] auxFiles = new string[] {
                    "winmm.dll.disabled", "winmm.dll.old_bak", "dlssg_sm86.ini",
                    "rtx-encore.jsonc", @"rtx-encore-logs\rtx-encore-status.json"
                };
                foreach (string rel in auxFiles)
                {
                    string fp = Path.Combine(clientDir, rel);
                    if (File.Exists(fp))
                    {
                        FileInfo fi = new FileInfo(fp);
                        sb.AppendLine(string.Format("{0}: EXISTS | Size={1} B | LastWrite={2:yyyy-MM-dd HH:mm:ss}",
                            rel, fi.Length, fi.LastWriteTime));
                    }
                    else
                    {
                        sb.AppendLine(rel + ": missing");
                    }
                }

                List<string> foundConflicts = CompatibilityEngine.ScanConflictFiles(clientDir, true);
                sb.AppendLine("PotentialConflictDLLs: " + (foundConflicts.Count > 0 ? string.Join("; ", foundConflicts.ToArray()) : "(none)"));

                sb.AppendLine("-- Client Root Top-Level Listing --");
                try
                {
                    foreach (string d in Directory.GetDirectories(clientDir))
                    {
                        DirectoryInfo di = new DirectoryInfo(d);
                        sb.AppendLine(string.Format("[DIR]  {0} (LastWrite={1:yyyy-MM-dd HH:mm:ss})", di.Name, di.LastWriteTime));
                    }
                    foreach (string f in Directory.GetFiles(clientDir))
                    {
                        FileInfo fi = new FileInfo(f);
                        sb.AppendLine(string.Format("[FILE] {0} ({1} B, LastWrite={2:yyyy-MM-dd HH:mm:ss})", fi.Name, fi.Length, fi.LastWriteTime));
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine("(failed listing clientDir: " + ex.Message + ")");
                }
            }
            sb.AppendLine();

            sb.AppendLine("[WTF Config.wtf Graphics CVars (Privacy-Filtered)]");
            sb.AppendLine(ExtractGraphicsConfigLines(clientDir));
            sb.AppendLine();

            sb.AppendLine("[Current Session Manager Log]");
            string sess = ManagerLogger.GetSessionLogText();
            sb.AppendLine(string.IsNullOrEmpty(sess) ? "(empty)" : sess);
            sb.AppendLine();

            sb.AppendLine("[Archive Packaging Notes]");
            if (notes != null && notes.Count > 0)
            {
                foreach (string n in notes)
                {
                    sb.AppendLine("- " + n);
                }
            }
            else
            {
                sb.AppendLine("(none)");
            }

            return sb.ToString();
        }
    }

    // ==========================================
    // 客户端分支描述类
    // ==========================================
    public class WoWBranchInfo
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string DirPath { get; set; }
        public string ExeName { get; set; }
        public string ExePath { get; set; }
        public bool Exists { get; set; }
    }

    // ==========================================
    // 主程序入口与单实例互斥锁
    // ==========================================
    public class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        private const int SW_RESTORE = 9;
        private const int SW_SHOW = 5;

        private static Mutex _appMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew = false;
            try
            {
                _appMutex = new Mutex(true, "Local\\Prism-WoW-RTX-SmoothMotion-Manager-V6", out createdNew);
            }
            catch (AbandonedMutexException)
            {
                createdNew = true;
            }

            if (!createdNew)
            {
                BringExistingToFront();
                return;
            }

            ManagerLogger.Init();
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) {
                ManagerLogger.LogException("AppDomain.UnhandledException", e.ExceptionObject);
            };

            try
            {
                Application app = new Application();
                app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) {
                    ManagerLogger.LogException("DispatcherUnhandledException", e.Exception);
                    MessageBox.Show(
                        "程序发生未处理异常: " + e.Exception.Message +
                        "\n\n完整堆栈已保存至:\n" + ManagerLogger.CrashFilePath +
                        "\n\n可点击界面中的「导出诊断包」打包反馈。",
                        "运行错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    e.Handled = true;
                };

                MainWindow win = new MainWindow();
                app.Run(win);
            }
            finally
            {
                if (_appMutex != null)
                {
                    try { _appMutex.ReleaseMutex(); _appMutex.Close(); } catch { }
                }
            }
        }

        private static void BringExistingToFront()
        {
            try
            {
                Process current = Process.GetCurrentProcess();
                foreach (Process p in Process.GetProcessesByName(current.ProcessName))
                {
                    if (p.Id != current.Id)
                    {
                        IntPtr hWnd = p.MainWindowHandle;
                        if (hWnd != IntPtr.Zero)
                        {
                            if (IsIconic(hWnd))
                                ShowWindowAsync(hWnd, SW_RESTORE);
                            else
                                ShowWindowAsync(hWnd, SW_SHOW);
                            SetForegroundWindow(hWnd);
                        }
                        break;
                    }
                }
            }
            catch { }
        }
    }

    public class MainWindow : Window
    {
        private const string ENCORE_VERSION = "RTX Encore v2.7.0";
        private const string EXPECTED_WINMM_SHA256 = "CE29D457BBB8D26F10293CEBA57C0A45DE2B386CD36CD0D42296CB2C8D993DD6";

        private static readonly string[] WOW_EXE_CANDIDATES = new string[] {
            "Wow.exe", "WowClassic.exe", "WowT.exe", "WowB.exe", "WowClassicT.exe", "WowClassicB.exe"
        };

        private static readonly string[] WOW_BRANCH_SUBDIRS = new string[] {
            "_retail_", "_forever_", "_classic_", "_classic_era_", "_anniversary_",
            "_ptr_", "_beta_", "_classic_ptr_", "_classic_beta_", "_xptr_"
        };

        private string _wowRootDir = "";
        private string _currentClientDir = "";
        private string _currentExeName = "Wow.exe";
        private string _currentExeArch = "unknown";
        private string _winmmPath = "";
        private string _disabledWinmmPath = "";
        private string _oldBakWinmmPath = "";
        private string _jsoncPath = "";
        private string _encoreLogsDir = "";
        private string _encoreStatusJsonPath = "";
        private string _legacyIniPath = "";

        // 硬件与驱动状态
        private string _gpuName = "";
        private string _gpuClass = "unknown";
        private string _driverShortVer = "";
        private bool _driverSupported = false;
        private bool _hasIntegratedGpu = false;
        private int _winBuildNum = 0;
        private int _hagsRawMode = -1;
        private string _hagsState = "";
        private string _hagsSeverity = "ok";
        private string _hagsGuidance = "";

        // 上次运行会话状态缓存
        private string _lastSessionState = "";
        private string _lastSessionDrv = "";
        private string _lastSessionExe = "";
        private string _lastSessionTimeLabel = "";

        // 配置状态
        private bool _loadedSmoothMotionEnabled = true;
        private string _loadedSmoothMotionApi = "d3d12";
        private bool _loadedLogPerformance = false;
        private bool _suppressUiEvents = false;
        private bool _advExpanded = false;
        private string _primaryMode = "deploy"; // deploy, upgrade, fix_api, pause, resume, blocked

        // 分支列表
        private List<WoWBranchInfo> _branches = new List<WoWBranchInfo>();

        // 顶栏状态胶囊
        private Border _badgeStatus;
        private Ellipse _dotStatus;
        private TextBlock _txtStatusText;

        // 目录与下拉切换栏
        private ComboBox _cbBranches;
        private TextBox _txtWowDir;

        // 状态卡片控件
        private TextBlock _valGpuDriver;
        private Border _alertBanner;
        private TextBlock _txtAlertBanner;
        private Button _btnBannerAction;
        private string _bannerActionKind = "";
        private TextBlock _valProxy;
        private TextBlock _valGxApi;
        private TextBlock _valSessionStatus;

        // 主操作栏按钮
        private Button _btnPrimary;
        private Button _btnUninstall;
        private Button _btnExportDiag;
        private Button _btnAdvToggle;

        // 折叠高级抽屉
        private Border _advDrawer;
        private CheckBox _chkLogPerformance;
        private ComboBox _cbSmoothMotionApi;
        private TextBox _txtLogBox;

        // 底部单行状态条
        private TextBlock _txtBottomStatus;

        private DispatcherTimer _timerProcess;

        public MainWindow()
        {
            InitPaths();
            LoadPrismStyles();
            BuildUi();
            LoadConfigFromJsonc();
            DetectHardware();
            ScanAndPopulateBranches();
            RefreshAllStatus();

            AddLog("WoW Smooth Motion 管理器已就绪（" + ENCORE_VERSION + "）。");
            if (string.IsNullOrEmpty(_currentClientDir))
            {
                AddLog("未能在本机默认路径自动找到魔兽客户端，请点击上方「浏览...」选择游戏目录。");
            }
            else
            {
                AddLog("已自动定位魔兽客户端: " + _currentClientDir + " (" + _currentExeName + ", " + _currentExeArch + ")");
            }

            _timerProcess = new DispatcherTimer();
            _timerProcess.Interval = TimeSpan.FromSeconds(3);
            _timerProcess.Tick += delegate { RefreshSessionStatusOnly(true); };
            _timerProcess.Start();
        }

        private static string FindWowExeInDir(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
            foreach (string exe in WOW_EXE_CANDIDATES)
            {
                if (File.Exists(Path.Combine(dir, exe))) return exe;
            }
            return null;
        }

        private static string FindFirstClientSubdir(string rootDir)
        {
            if (string.IsNullOrEmpty(rootDir) || !Directory.Exists(rootDir)) return null;
            foreach (string sub in WOW_BRANCH_SUBDIRS)
            {
                string p = Path.Combine(rootDir, sub);
                if (FindWowExeInDir(p) != null) return p;
            }
            try
            {
                foreach (string d in Directory.GetDirectories(rootDir))
                {
                    if (FindWowExeInDir(d) != null) return d;
                }
            }
            catch { }
            return null;
        }

        private static string NormalizeWoWRootFromRegistry(string rawPath)
        {
            if (string.IsNullOrEmpty(rawPath)) return null;
            string clean = rawPath.Trim().Trim('"').TrimEnd('\\', '/');
            if (string.IsNullOrEmpty(clean) || !Directory.Exists(clean)) return null;

            if (FindWowExeInDir(clean) != null)
            {
                DirectoryInfo parent = Directory.GetParent(clean);
                return parent != null ? parent.FullName : clean;
            }
            if (FindFirstClientSubdir(clean) != null)
            {
                return clean;
            }
            return null;
        }

        private static string QueryWowRootFromRegistry()
        {
            string[] regPaths = new string[] {
                @"SOFTWARE\WOW6432Node\Blizzard Entertainment\World of Warcraft",
                @"SOFTWARE\Blizzard Entertainment\World of Warcraft",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\World of Warcraft",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\World of Warcraft"
            };
            string[] valNames = new string[] { "InstallPath", "InstallLocation" };

            foreach (string regPath in regPaths)
            {
                try
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(regPath))
                    {
                        if (key == null) continue;
                        foreach (string valName in valNames)
                        {
                            object v = key.GetValue(valName);
                            if (v != null)
                            {
                                string root = NormalizeWoWRootFromRegistry(v.ToString());
                                if (!string.IsNullOrEmpty(root)) return root;
                            }
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        private static string ProbeCommonWowLocations()
        {
            string[] relCandidates = new string[] {
                @"Program Files (x86)\World of Warcraft",
                @"Program Files\World of Warcraft",
                @"World of Warcraft",
                @"Games\World of Warcraft",
                @"Blizzard\World of Warcraft"
            };

            List<string> driveRoots = new List<string>();
            try
            {
                foreach (DriveInfo di in DriveInfo.GetDrives())
                {
                    if (di.DriveType == DriveType.Fixed && di.IsReady)
                    {
                        driveRoots.Add(di.Name);
                    }
                }
            }
            catch
            {
                driveRoots.Add(@"C:\");
                driveRoots.Add(@"D:\");
                driveRoots.Add(@"E:\");
                driveRoots.Add(@"F:\");
            }

            foreach (string drv in driveRoots)
            {
                foreach (string rel in relCandidates)
                {
                    string candidate = Path.Combine(drv, rel);
                    if (Directory.Exists(candidate))
                    {
                        if (FindFirstClientSubdir(candidate) != null || FindWowExeInDir(candidate) != null)
                            return candidate;
                    }
                }
            }
            return null;
        }

        private void InitPaths()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            string foundRoot = null;
            string foundClient = null;

            if (FindWowExeInDir(baseDir) != null)
            {
                foundClient = baseDir;
                DirectoryInfo parent = Directory.GetParent(baseDir);
                foundRoot = parent != null ? parent.FullName : baseDir;
            }
            else if (FindFirstClientSubdir(baseDir) != null)
            {
                foundRoot = baseDir;
                foundClient = FindFirstClientSubdir(baseDir);
            }
            else
            {
                DirectoryInfo parent = Directory.GetParent(baseDir);
                if (parent != null)
                {
                    string pDir = parent.FullName;
                    if (FindFirstClientSubdir(pDir) != null)
                    {
                        foundRoot = pDir;
                        foundClient = FindFirstClientSubdir(pDir);
                    }
                    else if (FindWowExeInDir(pDir) != null)
                    {
                        foundClient = pDir;
                        DirectoryInfo gp = Directory.GetParent(pDir);
                        foundRoot = gp != null ? gp.FullName : pDir;
                    }
                }
            }

            if (string.IsNullOrEmpty(foundClient))
            {
                string regRoot = QueryWowRootFromRegistry();
                if (!string.IsNullOrEmpty(regRoot))
                {
                    foundRoot = regRoot;
                    foundClient = FindFirstClientSubdir(regRoot) ?? regRoot;
                }
            }

            if (string.IsNullOrEmpty(foundClient))
            {
                string probeRoot = ProbeCommonWowLocations();
                if (!string.IsNullOrEmpty(probeRoot))
                {
                    foundRoot = probeRoot;
                    foundClient = FindFirstClientSubdir(probeRoot) ?? probeRoot;
                }
            }

            _wowRootDir = foundRoot ?? "";
            UpdatePathsForClientDir(foundClient ?? "");
        }

        private void UpdatePathsForClientDir(string clientDir)
        {
            _currentClientDir = clientDir ?? "";
            if (string.IsNullOrEmpty(_currentClientDir))
            {
                _currentExeName = "Wow.exe";
                _currentExeArch = "unknown";
                _winmmPath = "";
                _disabledWinmmPath = "";
                _oldBakWinmmPath = "";
                _jsoncPath = "";
                _encoreLogsDir = "";
                _encoreStatusJsonPath = "";
                _legacyIniPath = "";
                return;
            }

            _currentExeName = FindWowExeInDir(_currentClientDir) ?? "Wow.exe";
            string fullExe = Path.Combine(_currentClientDir, _currentExeName);
            _currentExeArch = CompatibilityEngine.DetectPeArchitecture(fullExe);
            _winmmPath = Path.Combine(_currentClientDir, "winmm.dll");
            _disabledWinmmPath = Path.Combine(_currentClientDir, "winmm.dll.disabled");
            _oldBakWinmmPath = Path.Combine(_currentClientDir, "winmm.dll.old_bak");
            _jsoncPath = Path.Combine(_currentClientDir, "rtx-encore.jsonc");
            _encoreLogsDir = Path.Combine(_currentClientDir, "rtx-encore-logs");
            _encoreStatusJsonPath = Path.Combine(_encoreLogsDir, "rtx-encore-status.json");
            _legacyIniPath = Path.Combine(_currentClientDir, "dlssg_sm86.ini");
        }

        public static void SetTip(FrameworkElement elem, string text)
        {
            if (elem == null || string.IsNullOrEmpty(text)) return;
            ToolTip tip = new ToolTip();
            tip.Content = text;
            tip.Background = P.Make("#14161E");
            tip.Foreground = P.Ink;
            tip.BorderBrush = P.Make("#2E3444");
            tip.BorderThickness = new Thickness(1);
            tip.FontFamily = P.Ui;
            tip.FontSize = 11;
            tip.Padding = new Thickness(10, 7, 10, 7);
            ToolTipService.SetInitialShowDelay(elem, 200);
            ToolTipService.SetShowDuration(elem, 25000);
            elem.ToolTip = tip;
        }

        private void LoadPrismStyles()
        {
            string xaml = @"
<ResourceDictionary 
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <Style TargetType=""{x:Type ComboBox}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""true"" />
        <Setter Property=""OverridesDefaultStyle"" Value=""true"" />
        <Setter Property=""ScrollViewer.HorizontalScrollBarVisibility"" Value=""Auto"" />
        <Setter Property=""ScrollViewer.VerticalScrollBarVisibility"" Value=""Auto"" />
        <Setter Property=""ScrollViewer.CanContentScroll"" Value=""true"" />
        <Setter Property=""Foreground"" Value=""#E2E8F0"" />
        <Setter Property=""FontFamily"" Value=""Segoe UI, Microsoft YaHei UI"" />
        <Setter Property=""FontSize"" Value=""11"" />
        <Setter Property=""Height"" Value=""26"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ComboBox}"">
                    <Grid>
                        <ToggleButton Name=""ToggleButton"" 
                                      Focusable=""false"" 
                                      IsChecked=""{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"" 
                                      ClickMode=""Press"">
                            <ToggleButton.Template>
                                <ControlTemplate TargetType=""{x:Type ToggleButton}"">
                                    <Border Name=""Border"" 
                                            CornerRadius=""2"" 
                                            Background=""#0D0F14"" 
                                            BorderBrush=""#1E222D"" 
                                            BorderThickness=""1"">
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition />
                                                <ColumnDefinition Width=""20"" />
                                            </Grid.ColumnDefinitions>
                                            <Path Name=""Arrow"" 
                                                  Grid.Column=""1"" 
                                                  Fill=""#8A95A5"" 
                                                  HorizontalAlignment=""Center"" 
                                                  VerticalAlignment=""Center"" 
                                                  Data=""M 0 0 L 4 4 L 8 0 Z"" />
                                        </Grid>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property=""IsMouseOver"" Value=""true"">
                                            <Setter TargetName=""Border"" Property=""BorderBrush"" Value=""#1785D1"" />
                                        </Trigger>
                                        <Trigger Property=""IsChecked"" Value=""true"">
                                            <Setter TargetName=""Border"" Property=""BorderBrush"" Value=""#38BDF8"" />
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>
                        <ContentPresenter Name=""ContentSite"" 
                                          IsHitTestVisible=""false"" 
                                          Content=""{TemplateBinding SelectionBoxItem}"" 
                                          ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}"" 
                                          ContentTemplateSelector=""{TemplateBinding ItemTemplateSelector}"" 
                                          Margin=""8,3,23,3"" 
                                          VerticalAlignment=""Center"" 
                                          HorizontalAlignment=""Left"" />
                        <Popup Name=""Popup"" 
                               Placement=""Bottom"" 
                               IsOpen=""{TemplateBinding IsDropDownOpen}"" 
                               AllowsTransparency=""true"" 
                               Focusable=""false"" 
                               PopupAnimation=""Slide"">
                            <Grid Name=""DropDown"" 
                                  SnapsToDevicePixels=""true"" 
                                  MinWidth=""{TemplateBinding ActualWidth}"" 
                                  MaxHeight=""{TemplateBinding MaxDropDownHeight}"">
                                <Border Name=""DropDownBorder"" 
                                        Background=""#14161E"" 
                                        BorderThickness=""1"" 
                                        BorderBrush=""#2E3444"" 
                                        CornerRadius=""2"" />
                                <ScrollViewer Margin=""4,6,4,6"" SnapsToDevicePixels=""true"">
                                    <StackPanel IsItemsHost=""true"" KeyboardNavigation.DirectionalNavigation=""Contained"" />
                                </ScrollViewer>
                            </Grid>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type ComboBoxItem}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""true"" />
        <Setter Property=""Foreground"" Value=""#E2E8F0"" />
        <Setter Property=""FontSize"" Value=""11"" />
        <Setter Property=""Height"" Value=""24"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ComboBoxItem}"">
                    <Border Name=""Border"" Padding=""8,3,8,3"" SnapsToDevicePixels=""true"" Background=""Transparent"" CornerRadius=""2"">
                        <ContentPresenter />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""true"">
                            <Setter TargetName=""Border"" Property=""Background"" Value=""#1C2638"" />
                            <Setter Property=""Foreground"" Value=""#38BDF8"" />
                        </Trigger>
                        <Trigger Property=""IsSelected"" Value=""true"">
                            <Setter TargetName=""Border"" Property=""Background"" Value=""#0E3652"" />
                            <Setter Property=""Foreground"" Value=""#FFFFFF"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type CheckBox}"">
        <Setter Property=""Foreground"" Value=""#8A95A5"" />
        <Setter Property=""FontFamily"" Value=""Segoe UI, Microsoft YaHei UI"" />
        <Setter Property=""FontSize"" Value=""11"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type CheckBox}"">
                    <BulletDecorator Background=""Transparent"">
                        <BulletDecorator.Bullet>
                            <Border x:Name=""Border"" Width=""14"" Height=""14"" CornerRadius=""2"" Background=""#0D0F14"" BorderBrush=""#1E222D"" BorderThickness=""1"">
                                <Path x:Name=""CheckMark"" Width=""8"" Height=""8"" Data=""M 0 4 L 3 7 L 8 1"" Stroke=""#38BDF8"" StrokeThickness=""1.8"" StrokeStartLineCap=""Round"" StrokeEndLineCap=""Round"" Visibility=""Collapsed"" />
                            </Border>
                        </BulletDecorator.Bullet>
                        <ContentPresenter Margin=""6,0,0,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Left"" RecognizesAccessKey=""True"" />
                    </BulletDecorator>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsChecked"" Value=""true"">
                            <Setter TargetName=""CheckMark"" Property=""Visibility"" Value=""Visible"" />
                            <Setter TargetName=""Border"" Property=""BorderBrush"" Value=""#1785D1"" />
                            <Setter Property=""Foreground"" Value=""#E2E8F0"" />
                        </Trigger>
                        <Trigger Property=""IsMouseOver"" Value=""true"">
                            <Setter TargetName=""Border"" Property=""BorderBrush"" Value=""#38BDF8"" />
                            <Setter Property=""Foreground"" Value=""#FFFFFF"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ResourceDictionary>";

            try
            {
                using (Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(xaml)))
                {
                    ResourceDictionary rd = (ResourceDictionary)System.Windows.Markup.XamlReader.Load(stream);
                    Resources.MergedDictionaries.Add(rd);
                }
            }
            catch { }
        }

        private static Stream GetStreamByName(Assembly asm, string simpleName)
        {
            Stream s = asm.GetManifestResourceStream(simpleName);
            if (s != null) return s;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (name.Equals(simpleName, StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("." + simpleName, StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("/" + simpleName, StringComparison.OrdinalIgnoreCase))
                {
                    return asm.GetManifestResourceStream(name);
                }
            }
            return null;
        }

        private static ImageSource GetPrismIconImage()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = GetStreamByName(asm, "prism.ico"))
                {
                    if (s != null)
                    {
                        MemoryStream ms = new MemoryStream();
                        byte[] buf = new byte[4096];
                        int read;
                        while ((read = s.Read(buf, 0, buf.Length)) > 0)
                        {
                            ms.Write(buf, 0, read);
                        }
                        ms.Position = 0;
                        IconBitmapDecoder decoder = new IconBitmapDecoder(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        BitmapFrame bestFrame = null;
                        for (int i = 0; i < decoder.Frames.Count; i++)
                        {
                            BitmapFrame f = decoder.Frames[i];
                            if (bestFrame == null || f.PixelWidth > bestFrame.PixelWidth)
                            {
                                bestFrame = f;
                            }
                        }
                        if (bestFrame != null && bestFrame.CanFreeze) bestFrame.Freeze();
                        return bestFrame;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string ComputeFileSha256(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("X2"));
                }
                return sb.ToString();
            }
        }

        private static bool ExtractEmbeddedWinmm(string targetWinmm, out string errMsg)
        {
            errMsg = "";
            string tempPath = targetWinmm + ".tmp";
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream resStream = GetStreamByName(asm, "winmm_encore.dll.gz"))
                {
                    if (resStream == null)
                    {
                        errMsg = "内嵌资源 winmm_encore.dll.gz 缺失。";
                        return false;
                    }

                    using (GZipStream gz = new GZipStream(resStream, CompressionMode.Decompress))
                    using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buffer = new byte[65536];
                        int read;
                        while ((read = gz.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            fs.Write(buffer, 0, read);
                        }
                    }
                }

                string actualHash = ComputeFileSha256(tempPath);
                if (!actualHash.Equals(EXPECTED_WINMM_SHA256, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(tempPath); } catch { }
                    errMsg = "释放载荷 SHA-256 校验失败: " + actualHash;
                    return false;
                }

                if (File.Exists(targetWinmm))
                {
                    File.Delete(targetWinmm);
                }
                File.Move(tempPath, targetWinmm);
                return true;
            }
            catch (Exception ex)
            {
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                errMsg = ex.Message;
                return false;
            }
        }

        private static string ReadEmbeddedDefaultJsonc()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = GetStreamByName(asm, "rtx_encore_default.jsonc"))
                {
                    if (s != null)
                    {
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        {
                            return sr.ReadToEnd();
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private TextBlock Txt(string text, Brush color, double size = 11.5, bool bold = false)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.Foreground = color;
            tb.FontSize = size;
            tb.FontFamily = P.Ui;
            if (bold) tb.FontWeight = FontWeights.SemiBold;
            return tb;
        }

        private Border PrismInput(TextBox tb, double height = 26)
        {
            tb.Background = Brushes.Transparent;
            tb.Foreground = P.Ink;
            tb.BorderThickness = new Thickness(0);
            tb.FontFamily = P.Mono;
            tb.FontSize = 11.5;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.Padding = new Thickness(0);

            Border b = new Border();
            b.Background = P.InputBg;
            b.BorderBrush = P.Line;
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(2);
            b.Padding = new Thickness(7, 2, 7, 2);
            if (height > 0) b.Height = height;
            b.Child = tb;
            return b;
        }

        private Button PrismButton(string text, Brush bg, Brush border, Brush hoverBorder, Brush fg, double height = 30, bool isBold = true)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.Foreground = fg;
            btn.Background = bg;
            btn.BorderBrush = border;
            btn.BorderThickness = new Thickness(1);
            btn.Height = height;
            btn.FontFamily = P.Ui;
            btn.FontSize = 11.5;
            btn.FontWeight = isBold ? FontWeights.SemiBold : FontWeights.Normal;
            btn.Cursor = Cursors.Hand;

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "BtnBorder";
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));

            FrameworkElementFactory contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);
            template.VisualTree = borderFactory;

            Trigger trgHover = new Trigger() { Property = Button.IsMouseOverProperty, Value = true };
            trgHover.Setters.Add(new Setter(Border.BorderBrushProperty, hoverBorder, "BtnBorder"));
            template.Triggers.Add(trgHover);

            Trigger trgPress = new Trigger() { Property = Button.IsPressedProperty, Value = true };
            trgPress.Setters.Add(new Setter(Border.BackgroundProperty, P.Make("#0E2638"), "BtnBorder"));
            template.Triggers.Add(trgPress);

            btn.Template = template;
            return btn;
        }

        private ComboBoxItem AddComboItem(ComboBox cb, string display, object value, string itemTip = null)
        {
            ComboBoxItem item = new ComboBoxItem();
            item.Content = display;
            item.Tag = value;
            if (!string.IsNullOrEmpty(itemTip))
            {
                SetTip(item, itemTip);
            }
            cb.Items.Add(item);
            return item;
        }

        private Grid CreateStatusRow(string labelText, FrameworkElement valueElem, FrameworkElement rightExtra, string tipText = null)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 3, 0, 3);
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(86) });
            g.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            if (rightExtra != null)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            }

            TextBlock lbl = Txt(labelText, P.Muted, 11.5, false);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(lbl, 0);
            g.Children.Add(lbl);

            valueElem.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(valueElem, 1);
            g.Children.Add(valueElem);

            if (rightExtra != null)
            {
                rightExtra.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(rightExtra, 2);
                g.Children.Add(rightExtra);
            }

            if (!string.IsNullOrEmpty(tipText))
            {
                SetTip(lbl, tipText);
                SetTip(valueElem, tipText);
            }
            return g;
        }

        private void BuildUi()
        {
            Title = "WoW Smooth Motion 管理器 (RTX 20/30 · " + ENCORE_VERSION + ")";
            Width = 668;
            SizeToContent = SizeToContent.Height;
            MaxHeight = Math.Max(460, SystemParameters.WorkArea.Height - 40);
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.CanMinimize;

            ImageSource appIcon = GetPrismIconImage();
            if (appIcon != null) Icon = appIcon;

            Border root = new Border();
            root.Margin = new Thickness(8);
            root.Background = P.Bg;
            root.CornerRadius = new CornerRadius(4);
            root.BorderBrush = P.BorderBlack;
            root.BorderThickness = new Thickness(1);
            root.Effect = new DropShadowEffect() { BlurRadius = 20, ShadowDepth = 4, Opacity = 0.85, Color = Colors.Black };

            StackPanel mainStack = new StackPanel();
            root.Child = mainStack;

            // 1. 顶部渐变彩条 + 标题栏
            LinearGradientBrush stripBrush = new LinearGradientBrush();
            stripBrush.StartPoint = new Point(0, 0);
            stripBrush.EndPoint = new Point(1, 0);
            stripBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#0080FF"), 0.0));
            stripBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#1785D1"), 0.5));
            stripBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#4EBA6F"), 1.0));
            mainStack.Children.Add(new Border() { Height = 2.5, Background = stripBrush });

            Border bar = new Border();
            bar.Background = P.Panel;
            bar.Height = 40;
            bar.ClipToBounds = true;
            bar.BorderBrush = P.BorderBlack;
            bar.BorderThickness = new Thickness(0, 0, 0, 1);
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                try { DragMove(); } catch { }
            };

            Grid barGrid = new Grid();
            StackPanel titlePanel = new StackPanel() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };

            if (appIcon != null)
            {
                Grid logoHost = new Grid();
                logoHost.Width = 20;
                logoHost.Height = 20;
                logoHost.Margin = new Thickness(0, 0, 8, 0);
                logoHost.VerticalAlignment = VerticalAlignment.Center;
                logoHost.ClipToBounds = false;

                Image softAura = new Image();
                softAura.Width = 20;
                softAura.Height = 20;
                softAura.Source = appIcon;
                softAura.Opacity = 0.86;
                softAura.IsHitTestVisible = false;
                RenderOptions.SetBitmapScalingMode(softAura, BitmapScalingMode.HighQuality);
                softAura.Effect = new BlurEffect() { Radius = 7.2, RenderingBias = RenderingBias.Quality };
                logoHost.Children.Add(softAura);

                Image tightAura = new Image();
                tightAura.Width = 20;
                tightAura.Height = 20;
                tightAura.Source = appIcon;
                tightAura.Opacity = 0.96;
                tightAura.IsHitTestVisible = false;
                RenderOptions.SetBitmapScalingMode(tightAura, BitmapScalingMode.HighQuality);
                tightAura.Effect = new BlurEffect() { Radius = 2.8, RenderingBias = RenderingBias.Quality };
                logoHost.Children.Add(tightAura);

                Image logoImg = new Image();
                logoImg.Source = appIcon;
                logoImg.Width = 20;
                logoImg.Height = 20;
                RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
                logoHost.Children.Add(logoImg);

                titlePanel.Children.Add(logoHost);
            }

            titlePanel.Children.Add(Txt("WoW Smooth Motion 管理器", P.Ink, 12.5, true));
            TextBlock verSub = Txt("RTX 20/30 · v2.7.0", P.Muted, 11.5, false);
            verSub.Margin = new Thickness(8, 0, 0, 0);
            verSub.VerticalAlignment = VerticalAlignment.Center;
            titlePanel.Children.Add(verSub);
            barGrid.Children.Add(titlePanel);

            StackPanel rightBar = new StackPanel() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };

            _badgeStatus = new Border();
            _badgeStatus.CornerRadius = new CornerRadius(12);
            _badgeStatus.Padding = new Thickness(9, 3, 10, 3);
            _badgeStatus.Margin = new Thickness(0, 0, 10, 0);
            _badgeStatus.Background = P.Make("#102416");
            _badgeStatus.BorderBrush = P.Make("#1B5C2A");
            _badgeStatus.BorderThickness = new Thickness(1);

            StackPanel badgeStack = new StackPanel() { Orientation = Orientation.Horizontal };
            _dotStatus = new Ellipse() { Width = 6, Height = 6, Fill = P.AccentGreen, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            _txtStatusText = Txt("检测中...", P.AccentGreen, 11, true);
            badgeStack.Children.Add(_dotStatus);
            badgeStack.Children.Add(_txtStatusText);
            _badgeStatus.Child = badgeStack;
            rightBar.Children.Add(_badgeStatus);

            Button btnMin = PrismButton("—", Brushes.Transparent, Brushes.Transparent, P.Line2, P.Muted, 26, false);
            btnMin.Width = 32;
            btnMin.Click += delegate { WindowState = WindowState.Minimized; };
            SetTip(btnMin, "最小化窗口");
            rightBar.Children.Add(btnMin);

            Button btnClose = PrismButton("✕", Brushes.Transparent, Brushes.Transparent, P.AccentRed, P.Muted, 26, false);
            btnClose.Width = 32;
            btnClose.Click += delegate { Close(); };
            SetTip(btnClose, "关闭窗口");
            rightBar.Children.Add(btnClose);

            barGrid.Children.Add(rightBar);
            bar.Child = barGrid;
            mainStack.Children.Add(bar);

            // 主体内容容器
            StackPanel bodyStack = new StackPanel() { Margin = new Thickness(14, 10, 14, 12) };
            mainStack.Children.Add(bodyStack);

            // 2. 单行客户端下拉选择与目录栏
            Border dirBar = new Border();
            dirBar.Background = P.Card;
            dirBar.BorderBrush = P.Line;
            dirBar.BorderThickness = new Thickness(1);
            dirBar.CornerRadius = new CornerRadius(3);
            dirBar.Padding = new Thickness(10, 8, 10, 8);
            dirBar.Margin = new Thickness(0, 0, 0, 10);

            Grid dirGrid = new Grid();
            dirGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            dirGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(162) });
            dirGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            dirGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            TextBlock lblClient = Txt("客户端", P.Muted, 11.5, false);
            lblClient.VerticalAlignment = VerticalAlignment.Center;
            lblClient.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(lblClient, 0);
            dirGrid.Children.Add(lblClient);

            _cbBranches = new ComboBox();
            _cbBranches.Height = 26;
            SetTip(_cbBranches, "自动扫描到的魔兽世界客户端分支（正式服、无限服、怀旧服、周年服等），切换后可独立部署。");
            _cbBranches.SelectionChanged += delegate {
                if (_suppressUiEvents) return;
                string selectedDir = GetComboValue(_cbBranches, "").ToString();
                if (!string.IsNullOrEmpty(selectedDir) && !selectedDir.Equals(_currentClientDir, StringComparison.OrdinalIgnoreCase))
                {
                    SwitchToClientDir(selectedDir);
                }
            };
            Grid.SetColumn(_cbBranches, 1);
            dirGrid.Children.Add(_cbBranches);

            _txtWowDir = new TextBox();
            _txtWowDir.IsReadOnly = true;
            _txtWowDir.Text = string.IsNullOrEmpty(_currentClientDir) ? "（未检测到客户端，请点右侧浏览选择）" : _currentClientDir;
            Border pathBorder = PrismInput(_txtWowDir, 26);
            pathBorder.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(pathBorder, 2);
            dirGrid.Children.Add(pathBorder);

            Button btnBrowse = PrismButton("浏览...", P.BtnSecBg, P.BtnSecBorder, P.Accent, P.Ink, 26, false);
            btnBrowse.Width = 60;
            btnBrowse.Margin = new Thickness(8, 0, 0, 0);
            SetTip(btnBrowse, "手动选择任意盘符或版本的魔兽世界文件夹（可选具体子目录或 World of Warcraft 根目录）。");
            btnBrowse.Click += delegate {
                System.Windows.Forms.FolderBrowserDialog fbd = new System.Windows.Forms.FolderBrowserDialog();
                if (!string.IsNullOrEmpty(_currentClientDir) && Directory.Exists(_currentClientDir))
                    fbd.SelectedPath = _currentClientDir;
                if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string chosen = fbd.SelectedPath;
                    if (FindWowExeInDir(chosen) != null)
                    {
                        DirectoryInfo parent = Directory.GetParent(chosen);
                        _wowRootDir = parent != null ? parent.FullName : chosen;
                        SwitchToClientDir(chosen);
                    }
                    else
                    {
                        string sub = FindFirstClientSubdir(chosen);
                        if (!string.IsNullOrEmpty(sub))
                        {
                            _wowRootDir = chosen;
                            SwitchToClientDir(sub);
                        }
                        else
                        {
                            SwitchToClientDir(chosen);
                        }
                    }
                    ScanAndPopulateBranches();
                }
            };
            Grid.SetColumn(btnBrowse, 3);
            dirGrid.Children.Add(btnBrowse);

            dirBar.Child = dirGrid;
            bodyStack.Children.Add(dirBar);

            // 3. 统一状态卡片（4 行 + 条件警示条 + 1 句帧率上限建议）
            Border statusCard = new Border();
            statusCard.Background = P.Panel;
            statusCard.BorderBrush = P.Line;
            statusCard.BorderThickness = new Thickness(1);
            statusCard.CornerRadius = new CornerRadius(3);
            statusCard.Padding = new Thickness(12, 10, 12, 10);
            statusCard.Margin = new Thickness(0, 0, 0, 10);

            StackPanel cardStack = new StackPanel();

            _valGpuDriver = Txt("检测中...", P.Ink, 11.5, true);
            _valGpuDriver.TextWrapping = TextWrapping.Wrap;

            Button btnRefresh = PrismButton("重新检测", P.BtnSecBg, P.BtnSecBorder, P.AccentCyan, P.Ink, 22, false);
            btnRefresh.Width = 68;
            btnRefresh.FontSize = 11;
            btnRefresh.Margin = new Thickness(8, 0, 0, 0);
            SetTip(btnRefresh, "重新检测本机显卡、驱动精确白名单、客户端 PE 架构与图形接口状态。");
            btnRefresh.Click += delegate {
                DetectHardware();
                ScanAndPopulateBranches();
                LoadConfigFromJsonc();
                RefreshAllStatus();
                AddLog("硬件环境、驱动精确白名单与客户端状态已重新检测。");
            };

            cardStack.Children.Add(CreateStatusRow(
                "显卡与驱动",
                _valGpuDriver,
                btnRefresh,
                "检测显卡系列及 NVIDIA 驱动是否在 RTX Encore v2.7.0 精确白名单内（RTX 30 限 12 个版本，RTX 20 限 6 个版本）。"));

            _alertBanner = new Border();
            _alertBanner.BorderThickness = new Thickness(1);
            _alertBanner.CornerRadius = new CornerRadius(3);
            _alertBanner.Padding = new Thickness(10, 7, 10, 7);
            _alertBanner.Margin = new Thickness(0, 6, 0, 4);
            _alertBanner.Visibility = Visibility.Collapsed;

            Grid bannerGrid = new Grid();
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            _txtAlertBanner = Txt("", P.AccentGold, 11.5, false);
            _txtAlertBanner.TextWrapping = TextWrapping.Wrap;
            _txtAlertBanner.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_txtAlertBanner, 0);
            bannerGrid.Children.Add(_txtAlertBanner);

            _btnBannerAction = PrismButton("", P.BtnSecBg, P.AccentGold, P.AccentCyan, P.Ink, 24, true);
            _btnBannerAction.Margin = new Thickness(10, 0, 0, 0);
            _btnBannerAction.Padding = new Thickness(10, 0, 10, 0);
            _btnBannerAction.FontSize = 11;
            _btnBannerAction.VerticalAlignment = VerticalAlignment.Center;
            _btnBannerAction.Visibility = Visibility.Collapsed;
            _btnBannerAction.Click += delegate { HandleBannerActionClick(); };
            Grid.SetColumn(_btnBannerAction, 1);
            bannerGrid.Children.Add(_btnBannerAction);

            _alertBanner.Child = bannerGrid;
            cardStack.Children.Add(_alertBanner);

            _valProxy = Txt("检测中...", P.Muted, 11.5, true);
            _valProxy.TextWrapping = TextWrapping.Wrap;
            cardStack.Children.Add(CreateStatusRow(
                "补帧核心",
                _valProxy,
                null,
                "校验客户端架构（需 64 位）及当前目录 winmm.dll 是否为内嵌 RTX Encore v2.7.0 正式版。"));

            _valGxApi = Txt("检测中...", P.Ink, 11.5, false);
            _valGxApi.TextWrapping = TextWrapping.Wrap;
            cardStack.Children.Add(CreateStatusRow(
                "图形接口",
                _valGxApi,
                null,
                "同时读取 WTF\\Config.wtf 的 GxApi 与 rtx-encore.jsonc 的 smoothMotionApi，确保两端保持一致。"));

            _valSessionStatus = Txt("尚未运行（进游戏后自动更新）", P.Muted, 11.5, false);
            _valSessionStatus.TextWrapping = TextWrapping.Wrap;
            cardStack.Children.Add(CreateStatusRow(
                "上次运行",
                _valSessionStatus,
                null,
                "读取 rtx-encore-logs\\rtx-encore-status.json 中记录的上次游戏 Smooth Motion 激活状态。"));

            Border tipDivider = new Border() { BorderBrush = P.Line, BorderThickness = new Thickness(0, 1, 0, 0), Margin = new Thickness(0, 8, 0, 0), Padding = new Thickness(0, 7, 0, 0) };
            TextBlock txtTip = Txt("游戏内建议保持 DirectX 12，前台帧数上限设为显示器刷新率的一半（例如 144Hz 锁 72）。", P.Muted, 11, false);
            txtTip.TextWrapping = TextWrapping.Wrap;
            tipDivider.Child = txtTip;
            cardStack.Children.Add(tipDivider);

            statusCard.Child = cardStack;
            bodyStack.Children.Add(statusCard);

            // 4. 极简主操作栏（已移除启动魔兽与 DRS）
            Grid actGrid = new Grid();
            actGrid.Margin = new Thickness(0, 0, 0, 8);
            actGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            actGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            actGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            actGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            actGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            _btnPrimary = PrismButton("一键开启补帧", P.BtnPrimaryBg, P.Accent, P.AccentCyan, Brushes.White, 32, true);
            _btnPrimary.Width = 148;
            _btnPrimary.FontSize = 12;
            _btnPrimary.Click += delegate { HandlePrimaryButtonClick(); };
            Grid.SetColumn(_btnPrimary, 0);
            actGrid.Children.Add(_btnPrimary);

            _btnUninstall = PrismButton("卸载还原", P.BtnSecBg, P.BtnSecBorder, P.AccentRed, P.Muted, 32, false);
            _btnUninstall.Width = 86;
            _btnUninstall.Margin = new Thickness(8, 0, 0, 0);
            SetTip(_btnUninstall, "彻底删除当前目录的 winmm.dll、winmm.dll.disabled、winmm.dll.old_bak、rtx-encore.jsonc、rtx-encore-logs 与 dlssg_sm86.ini。");
            _btnUninstall.Click += delegate { DoUninstall(); };
            Grid.SetColumn(_btnUninstall, 1);
            actGrid.Children.Add(_btnUninstall);

            _btnExportDiag = PrismButton("导出诊断包", P.Make("#132634"), P.Accent, P.AccentCyan, P.AccentCyan, 32, true);
            _btnExportDiag.Width = 96;
            SetTip(_btnExportDiag, "一键将显卡/驱动状态、兼容性检测摘要、管理器日志、rtx-encore.jsonc 与 rtx-encore-logs 打包为桌面 .zip（不含账号与插件存档）。");
            _btnExportDiag.Click += delegate { DoExportDiagnostics(); };
            Grid.SetColumn(_btnExportDiag, 3);
            actGrid.Children.Add(_btnExportDiag);

            _btnAdvToggle = PrismButton("高级 ▾", P.BtnSecBg, P.BtnSecBorder, P.Accent, P.Ink, 32, false);
            _btnAdvToggle.Width = 74;
            _btnAdvToggle.Margin = new Thickness(8, 0, 0, 0);
            SetTip(_btnAdvToggle, "展开或收起性能日志、DX11/DX12 接口切换及完整运行日志。");
            _btnAdvToggle.Click += delegate { ToggleAdvancedDrawer(); };
            Grid.SetColumn(_btnAdvToggle, 4);
            actGrid.Children.Add(_btnAdvToggle);

            bodyStack.Children.Add(actGrid);

            // 5. 默认折叠的高级抽屉
            _advDrawer = new Border();
            _advDrawer.Background = P.InputBg;
            _advDrawer.BorderBrush = P.Line;
            _advDrawer.BorderThickness = new Thickness(1);
            _advDrawer.CornerRadius = new CornerRadius(3);
            _advDrawer.Padding = new Thickness(10, 9, 10, 9);
            _advDrawer.Margin = new Thickness(0, 0, 0, 8);
            _advDrawer.Visibility = Visibility.Collapsed;

            StackPanel advStack = new StackPanel();

            Grid advTopGrid = new Grid();
            advTopGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            advTopGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            _chkLogPerformance = new CheckBox() { Content = "记录帧时间性能日志 (logPerformance，仅排查卡顿时开启)", VerticalAlignment = VerticalAlignment.Center };
            SetTip(_chkLogPerformance, "开启后进游戏会输出逐帧 CSV 及每秒 GPU 采样，日常游玩建议保持关闭。");
            _chkLogPerformance.Checked += delegate { OnPerformanceCheckboxToggled(); };
            _chkLogPerformance.Unchecked += delegate { OnPerformanceCheckboxToggled(); };
            Grid.SetColumn(_chkLogPerformance, 0);
            advTopGrid.Children.Add(_chkLogPerformance);

            StackPanel apiPickPanel = new StackPanel() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock lblApiPick = Txt("图形接口:", P.Muted, 11, false);
            lblApiPick.VerticalAlignment = VerticalAlignment.Center;
            lblApiPick.Margin = new Thickness(10, 0, 6, 0);
            apiPickPanel.Children.Add(lblApiPick);

            _cbSmoothMotionApi = new ComboBox() { Width = 148 };
            AddComboItem(_cbSmoothMotionApi, "DirectX 12 (推荐)", "d3d12", "魔兽推荐，RTX 20 / 30 通用。");
            AddComboItem(_cbSmoothMotionApi, "DirectX 11 (RTX 30+)", "d3d11", "仅 RTX 30 支持；RTX 20 不支持 DX11。");
            _cbSmoothMotionApi.SelectedIndex = 0;
            _cbSmoothMotionApi.SelectionChanged += delegate { OnApiDropdownChanged(); };
            apiPickPanel.Children.Add(_cbSmoothMotionApi);

            Grid.SetColumn(apiPickPanel, 1);
            advTopGrid.Children.Add(apiPickPanel);
            advStack.Children.Add(advTopGrid);

            Border advBtnBorder = new Border() { BorderBrush = P.Line, BorderThickness = new Thickness(0, 1, 0, 0), Margin = new Thickness(0, 8, 0, 8), Padding = new Thickness(0, 8, 0, 0) };
            StackPanel advBtnRow = new StackPanel() { Orientation = Orientation.Horizontal };

            Button btnViewCfg = PrismButton("查看配置 (.jsonc)", P.BtnSecBg, P.BtnSecBorder, P.Accent, P.Ink, 26, false);
            btnViewCfg.Width = 118;
            btnViewCfg.Click += delegate {
                if (string.IsNullOrEmpty(_jsoncPath) || !File.Exists(_jsoncPath))
                {
                    MessageBox.Show("当前客户端尚未生成 rtx-encore.jsonc，请先开启补帧。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                Process.Start("notepad.exe", _jsoncPath);
            };
            advBtnRow.Children.Add(btnViewCfg);

            Button btnLogDir = PrismButton("打开日志目录", P.BtnSecBg, P.BtnSecBorder, P.AccentGold, P.AccentGold, 26, false);
            btnLogDir.Width = 98;
            btnLogDir.Margin = new Thickness(8, 0, 0, 0);
            btnLogDir.Click += delegate {
                if (!string.IsNullOrEmpty(_encoreLogsDir) && Directory.Exists(_encoreLogsDir))
                    Process.Start("explorer.exe", _encoreLogsDir);
                else if (!string.IsNullOrEmpty(_currentClientDir) && Directory.Exists(_currentClientDir))
                    Process.Start("explorer.exe", _currentClientDir);
                else
                    MessageBox.Show("请先选择有效的魔兽世界客户端目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            advBtnRow.Children.Add(btnLogDir);

            Button btnCopyLog = PrismButton("复制全部日志", P.BtnSecBg, P.BtnSecBorder, P.AccentCyan, P.Ink, 26, false);
            btnCopyLog.Width = 96;
            btnCopyLog.Margin = new Thickness(8, 0, 0, 0);
            btnCopyLog.Click += delegate {
                try
                {
                    string txt = ManagerLogger.GetSessionLogText();
                    Clipboard.SetText(string.IsNullOrEmpty(txt) ? "(空)" : txt);
                    SetBottomStatus("已将本次会话日志复制到剪贴板。", P.AccentCyan);
                }
                catch (Exception ex)
                {
                    AddLog("复制日志失败: " + ex.Message);
                }
            };
            advBtnRow.Children.Add(btnCopyLog);

            advBtnBorder.Child = advBtnRow;
            advStack.Children.Add(advBtnBorder);

            _txtLogBox = new TextBox();
            _txtLogBox.Height = 124;
            _txtLogBox.IsReadOnly = true;
            _txtLogBox.AcceptsReturn = true;
            _txtLogBox.TextWrapping = TextWrapping.Wrap;
            _txtLogBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _txtLogBox.Background = P.Make("#08090C");
            _txtLogBox.Foreground = P.Muted;
            _txtLogBox.BorderBrush = P.Line;
            _txtLogBox.BorderThickness = new Thickness(1);
            _txtLogBox.Padding = new Thickness(8, 6, 8, 6);
            _txtLogBox.FontFamily = P.Mono;
            _txtLogBox.FontSize = 10.5;
            advStack.Children.Add(_txtLogBox);

            _advDrawer.Child = advStack;
            bodyStack.Children.Add(_advDrawer);

            // 6. 底部单行状态条
            Border bottomBar = new Border() { BorderBrush = P.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 7, 0, 0) };
            _txtBottomStatus = Txt("检测中...", P.Muted, 11, false);
            _txtBottomStatus.TextTrimming = TextTrimming.CharacterEllipsis;
            bottomBar.Child = _txtBottomStatus;
            bodyStack.Children.Add(bottomBar);

            Content = root;
        }

        private void ToggleAdvancedDrawer()
        {
            _advExpanded = !_advExpanded;
            _advDrawer.Visibility = _advExpanded ? Visibility.Visible : Visibility.Collapsed;
            _btnAdvToggle.Content = _advExpanded ? "高级 ▴" : "高级 ▾";
        }

        private static string GetFriendlyBranchTitle(string dirName)
        {
            if (dirName.Equals("_retail_", StringComparison.OrdinalIgnoreCase)) return "正式服 (_retail_)";
            if (dirName.Equals("_forever_", StringComparison.OrdinalIgnoreCase)) return "无限服 (_forever_)";
            if (dirName.Equals("_classic_", StringComparison.OrdinalIgnoreCase)) return "怀旧服 (_classic_)";
            if (dirName.Equals("_classic_era_", StringComparison.OrdinalIgnoreCase)) return "永久60 (_classic_era_)";
            if (dirName.Equals("_anniversary_", StringComparison.OrdinalIgnoreCase)) return "周年服 (_anniversary_)";
            if (dirName.Equals("_ptr_", StringComparison.OrdinalIgnoreCase)) return "测试服 (_ptr_)";
            if (dirName.Equals("_beta_", StringComparison.OrdinalIgnoreCase)) return "Beta (_beta_)";
            if (dirName.Equals("_classic_ptr_", StringComparison.OrdinalIgnoreCase)) return "怀旧测试服 (_classic_ptr_)";
            if (dirName.Equals("_classic_beta_", StringComparison.OrdinalIgnoreCase)) return "怀旧Beta (_classic_beta_)";
            if (dirName.Equals("_xptr_", StringComparison.OrdinalIgnoreCase)) return "XPTR (_xptr_)";
            return dirName;
        }

        private void ScanAndPopulateBranches()
        {
            _branches.Clear();
            List<string> candidateDirs = new List<string>();

            if (!string.IsNullOrEmpty(_currentClientDir) && FindWowExeInDir(_currentClientDir) != null)
            {
                candidateDirs.Add(_currentClientDir);
            }

            if (!string.IsNullOrEmpty(_wowRootDir) && Directory.Exists(_wowRootDir))
            {
                foreach (string sub in WOW_BRANCH_SUBDIRS)
                {
                    string p = Path.Combine(_wowRootDir, sub);
                    if (FindWowExeInDir(p) != null && !ContainsPathIgnoreCase(candidateDirs, p))
                    {
                        candidateDirs.Add(p);
                    }
                }

                try
                {
                    foreach (string d in Directory.GetDirectories(_wowRootDir))
                    {
                        if (FindWowExeInDir(d) != null && !ContainsPathIgnoreCase(candidateDirs, d))
                        {
                            candidateDirs.Add(d);
                        }
                    }
                }
                catch { }
            }

            foreach (string dir in candidateDirs)
            {
                string dirName = Path.GetFileName(dir.TrimEnd('\\', '/'));
                string exeName = FindWowExeInDir(dir) ?? "Wow.exe";
                WoWBranchInfo b = new WoWBranchInfo()
                {
                    Key = dirName.ToLowerInvariant(),
                    Title = GetFriendlyBranchTitle(dirName),
                    DirPath = dir,
                    ExeName = exeName,
                    ExePath = Path.Combine(dir, exeName),
                    Exists = true
                };
                _branches.Add(b);
            }

            _suppressUiEvents = true;
            try
            {
                _cbBranches.Items.Clear();
                if (_branches.Count == 0)
                {
                    AddComboItem(_cbBranches, "未检测到（点浏览选择）", "");
                    _cbBranches.SelectedIndex = 0;
                    _cbBranches.IsEnabled = false;
                }
                else
                {
                    _cbBranches.IsEnabled = true;
                    foreach (WoWBranchInfo branch in _branches)
                    {
                        AddComboItem(_cbBranches, branch.Title, branch.DirPath, branch.DirPath + " (" + branch.ExeName + ")");
                    }
                    if (!string.IsNullOrEmpty(_currentClientDir))
                    {
                        SetComboByValue(_cbBranches, _currentClientDir);
                    }
                    if (_cbBranches.SelectedIndex < 0 && _cbBranches.Items.Count > 0)
                    {
                        _cbBranches.SelectedIndex = 0;
                    }
                }
            }
            finally
            {
                _suppressUiEvents = false;
            }
        }

        private static bool ContainsPathIgnoreCase(List<string> list, string path)
        {
            foreach (string item in list)
            {
                if (item.Equals(path, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private void SwitchToClientDir(string targetDir)
        {
            UpdatePathsForClientDir(targetDir);
            _txtWowDir.Text = string.IsNullOrEmpty(_currentClientDir) ? "（未检测到客户端，请点右侧浏览选择）" : _currentClientDir;
            SetTip(_txtWowDir, string.IsNullOrEmpty(_currentClientDir) ? "当前未选定客户端目录" : (_currentClientDir + "\\" + _currentExeName + " (" + _currentExeArch + ")"));
            LoadConfigFromJsonc();
            RefreshAllStatus();
            AddLog("已切换目标客户端: " + _currentClientDir + " (" + _currentExeName + ", " + _currentExeArch + ")");
        }

        private void SetComboByValue(ComboBox cb, object value)
        {
            if (value == null) return;
            string targetStr = value.ToString();
            for (int i = 0; i < cb.Items.Count; i++)
            {
                ComboBoxItem item = cb.Items[i] as ComboBoxItem;
                if (item != null && item.Tag != null)
                {
                    if (item.Tag.ToString().Equals(targetStr, StringComparison.OrdinalIgnoreCase))
                    {
                        cb.SelectedIndex = i;
                        return;
                    }
                }
            }
        }

        private object GetComboValue(ComboBox cb, object fallback)
        {
            ComboBoxItem item = cb.SelectedItem as ComboBoxItem;
            if (item != null && item.Tag != null) return item.Tag;
            return fallback;
        }

        private void LoadConfigFromJsonc()
        {
            _loadedSmoothMotionEnabled = true;
            _loadedSmoothMotionApi = "d3d12";
            _loadedLogPerformance = false;

            try
            {
                if (!string.IsNullOrEmpty(_jsoncPath) && File.Exists(_jsoncPath))
                {
                    using (FileStream fs = new FileStream(_jsoncPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                    {
                        string text = sr.ReadToEnd();
                        Match mEnabled = Regex.Match(text, @"(?m)^\s*""smoothMotionEnabled""\s*:\s*(true|false)\b");
                        if (mEnabled.Success) _loadedSmoothMotionEnabled = mEnabled.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);

                        Match mApi = Regex.Match(text, @"(?m)^\s*""smoothMotionApi""\s*:\s*""([^""]+)""");
                        if (mApi.Success) _loadedSmoothMotionApi = mApi.Groups[1].Value;

                        Match mPerf = Regex.Match(text, @"(?m)^\s*""logPerformance""\s*:\s*(true|false)\b");
                        if (mPerf.Success) _loadedLogPerformance = mPerf.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch { }

            _suppressUiEvents = true;
            try
            {
                SetComboByValue(_cbSmoothMotionApi, _loadedSmoothMotionApi);
                if (_cbSmoothMotionApi.SelectedIndex < 0) _cbSmoothMotionApi.SelectedIndex = 0;
                _chkLogPerformance.IsChecked = _loadedLogPerformance;
            }
            finally
            {
                _suppressUiEvents = false;
            }
        }

        private bool WriteConfigToJsonc(bool smoothMotionEnabled, string smoothMotionApi, bool logPerformance, bool showLog)
        {
            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
            {
                if (showLog) AddLog("当前客户端目录无效，无法写入 rtx-encore.jsonc。");
                return false;
            }

            try
            {
                string content;
                if (File.Exists(_jsoncPath))
                {
                    content = File.ReadAllText(_jsoncPath, Encoding.UTF8);
                }
                else
                {
                    content = ReadEmbeddedDefaultJsonc();
                    if (string.IsNullOrEmpty(content))
                    {
                        if (showLog) AddLog("无法读取内置默认配置模板 rtx_encore_default.jsonc。");
                        return false;
                    }
                }

                string smEnabledStr = smoothMotionEnabled ? "true" : "false";
                string smApiStr = string.IsNullOrEmpty(smoothMotionApi) ? "d3d12" : smoothMotionApi.Trim().ToLowerInvariant();
                string logPerfStr = logPerformance ? "true" : "false";

                content = Regex.Replace(content, @"(?m)^(\s*""smoothMotionEnabled""\s*:\s*)(true|false)(,?)", "${1}" + smEnabledStr + "$3");
                content = Regex.Replace(content, @"(?m)^(\s*""smoothMotionApi""\s*:\s*)""[^""]+""(,?)", "${1}\"" + smApiStr + "\"$2");
                content = Regex.Replace(content, @"(?m)^(\s*""disableInGameMenu""\s*:\s*)(true|false)(,?)", "${1}true$3");
                content = Regex.Replace(content, @"(?m)^(\s*""logPerformance""\s*:\s*)(true|false)(,?)", "${1}" + logPerfStr + "$3");

                File.WriteAllText(_jsoncPath, content, new UTF8Encoding(false));
                _loadedSmoothMotionEnabled = smoothMotionEnabled;
                _loadedSmoothMotionApi = smApiStr;
                _loadedLogPerformance = logPerformance;

                if (showLog)
                {
                    AddLog(string.Format("已写入 rtx-encore.jsonc (smoothMotion={0}, api={1}, disableInGameMenu=true, logPerformance={2})。",
                        smEnabledStr, smApiStr, logPerfStr));
                }
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                AddLog("【权限不足】写入 rtx-encore.jsonc 被拒绝。若游戏安装在受保护目录（如 Program Files），请右键以管理员身份运行本工具。");
                MessageBox.Show("写入配置文件时权限不足。\n\n若游戏安装在 Program Files 等受保护目录，请右键本工具选择「以管理员身份运行」后再试。",
                    "权限提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            catch (Exception ex)
            {
                if (showLog) AddLog("保存 rtx-encore.jsonc 失败: " + ex.Message);
                return false;
            }
        }

        private void OnPerformanceCheckboxToggled()
        {
            if (_suppressUiEvents) return;
            bool desiredPerf = (_chkLogPerformance.IsChecked == true);
            _loadedLogPerformance = desiredPerf;

            if (!string.IsNullOrEmpty(_jsoncPath) && File.Exists(_jsoncPath))
            {
                if (SafeCheckBeforeAction())
                {
                    _suppressUiEvents = true;
                    _chkLogPerformance.IsChecked = !desiredPerf;
                    _loadedLogPerformance = !desiredPerf;
                    _suppressUiEvents = false;
                    return;
                }
                WriteConfigToJsonc(_loadedSmoothMotionEnabled, _loadedSmoothMotionApi, desiredPerf, true);
                RefreshAllStatus();
            }
            else
            {
                AddLog("已调整帧时间性能日志开关: " + (desiredPerf ? "开启" : "关闭") + "（将在部署时写入配置）。");
            }
        }

        private void OnApiDropdownChanged()
        {
            if (_suppressUiEvents) return;
            string chosenApi = GetComboValue(_cbSmoothMotionApi, "d3d12").ToString();

            if (chosenApi.Equals("d3d11", StringComparison.OrdinalIgnoreCase) && !CompatibilityEngine.SupportsDx11SmoothMotion(_gpuClass) && _gpuClass != "unknown")
            {
                MessageBox.Show("RTX 20（Turing）仅支持 DirectX 12（实验性），不支持 DirectX 11。",
                    "接口限制", MessageBoxButton.OK, MessageBoxImage.Warning);
                _suppressUiEvents = true;
                SetComboByValue(_cbSmoothMotionApi, "d3d12");
                _suppressUiEvents = false;
                return;
            }

            if (SafeCheckBeforeAction())
            {
                _suppressUiEvents = true;
                SetComboByValue(_cbSmoothMotionApi, _loadedSmoothMotionApi);
                _suppressUiEvents = false;
                return;
            }

            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir)) return;

            string wtfApiValue = chosenApi.Equals("d3d11", StringComparison.OrdinalIgnoreCase) ? "D3D11" : "D3D12";
            EnsureGameGxApi(wtfApiValue);
            if (File.Exists(_jsoncPath) || File.Exists(_winmmPath) || File.Exists(_disabledWinmmPath))
            {
                WriteConfigToJsonc(_loadedSmoothMotionEnabled, chosenApi, (_chkLogPerformance.IsChecked == true), true);
            }
            else
            {
                _loadedSmoothMotionApi = chosenApi;
                AddLog("已将魔兽 Config.wtf 图形接口同步为 " + wtfApiValue + "。");
            }
            RefreshAllStatus();
        }

        private void DetectHardware()
        {
            _gpuName = "";
            _gpuClass = "unknown";
            _driverShortVer = "";
            _driverSupported = false;
            _hasIntegratedGpu = false;

            _winBuildNum = CompatibilityEngine.GetWindowsBuildNumber();
            _hagsRawMode = CompatibilityEngine.ReadHagsRegistryValue();
            _hagsState = CompatibilityEngine.EvaluateHagsStatus(_winBuildNum, _hagsRawMode, out _hagsSeverity, out _hagsGuidance);

            try
            {
                string foundNvName = "";
                string foundNvRawDrv = "";
                string foundNvClass = "unknown";
                int bestNvPriority = -1;
                string anyGpuName = "";

                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name, DriverVersion FROM Win32_VideoController");
                foreach (ManagementObject mo in searcher.Get())
                {
                    string name = mo["Name"] != null ? mo["Name"].ToString().Trim() : "";
                    string drv = mo["DriverVersion"] != null ? mo["DriverVersion"].ToString().Trim() : "";
                    if (string.IsNullOrEmpty(anyGpuName) && !string.IsNullOrEmpty(name)) anyGpuName = name;

                    if (CompatibilityEngine.LooksLikeRealIntegratedGpu(name))
                    {
                        _hasIntegratedGpu = true;
                    }

                    string cls = CompatibilityEngine.ClassifyGpu(name);
                    if (cls != "non_nvidia")
                    {
                        int prio = CompatibilityEngine.GetGpuSelectionPriority(cls);
                        if (prio > bestNvPriority)
                        {
                            bestNvPriority = prio;
                            foundNvName = name;
                            foundNvRawDrv = drv;
                            foundNvClass = cls;
                        }
                    }
                }

                if (string.IsNullOrEmpty(foundNvName))
                {
                    _gpuName = string.IsNullOrEmpty(anyGpuName) ? "未检测到独立显卡" : anyGpuName;
                    _gpuClass = "non_nvidia";
                    AddLog("【硬件检测】未检测到 NVIDIA 显卡（当前: " + _gpuName + "），不支持 Smooth Motion。");
                    return;
                }

                _gpuName = foundNvName;
                _gpuClass = foundNvClass;
                _driverShortVer = CompatibilityEngine.ParseNvidiaDriverShortVersion(foundNvRawDrv);
                _driverSupported = CompatibilityEngine.IsDriverSupported(_gpuClass, _driverShortVer);

                AddLog(string.Format("硬件检测: {0} ({1}) | 驱动: {2} | 白名单: {3} | HAGS: {4} (Build {5})",
                    _gpuName, _gpuClass, string.IsNullOrEmpty(_driverShortVer) ? "未知" : _driverShortVer, _driverSupported, _hagsState, _winBuildNum));
            }
            catch (Exception ex)
            {
                _gpuName = "显卡检测失败";
                _gpuClass = "unknown";
                AddLog("硬件检测异常: " + ex.Message);
            }
        }

        private bool EnsureGameGxApi(string targetGxApiValue)
        {
            if (string.IsNullOrEmpty(_currentClientDir)) return false;
            try
            {
                string wtfDir = Path.Combine(_currentClientDir, "WTF");
                if (!Directory.Exists(wtfDir)) Directory.CreateDirectory(wtfDir);
                string wtfPath = Path.Combine(wtfDir, "Config.wtf");

                List<string> lines = new List<string>();
                bool found = false;
                if (File.Exists(wtfPath))
                {
                    lines.AddRange(File.ReadAllLines(wtfPath, Encoding.UTF8));
                    for (int i = 0; i < lines.Count; i++)
                    {
                        if (Regex.IsMatch(lines[i], @"^\s*SET\s+GxApi\b", RegexOptions.IgnoreCase))
                        {
                            lines[i] = "SET GxApi \"" + targetGxApiValue + "\"";
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    lines.Add("SET GxApi \"" + targetGxApiValue + "\"");
                }

                File.WriteAllLines(wtfPath, lines.ToArray(), new UTF8Encoding(false));
                AddLog("已写入 Config.wtf 图形接口: SET GxApi \"" + targetGxApiValue + "\"。");
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                AddLog("【权限不足】修改 WTF\\Config.wtf 被拒绝，请尝试以管理员身份运行本工具。");
                return false;
            }
            catch (Exception ex)
            {
                AddLog("写入 Config.wtf 异常: " + ex.Message);
                return false;
            }
        }

        private void RefreshSessionStatusOnly(bool triggerFullRefresh)
        {
            string prevState = _lastSessionState ?? "";
            _lastSessionState = "";
            _lastSessionDrv = "";
            _lastSessionExe = "";
            _lastSessionTimeLabel = "";

            if (string.IsNullOrEmpty(_encoreStatusJsonPath) || !File.Exists(_encoreStatusJsonPath))
            {
                _valSessionStatus.Text = "尚未运行（进游戏后自动生成）";
                _valSessionStatus.Foreground = P.Muted;
                if (triggerFullRefresh && !string.IsNullOrEmpty(prevState))
                {
                    RefreshAllStatus();
                }
                return;
            }

            try
            {
                string json;
                using (FileStream fs = new FileStream(_encoreStatusJsonPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    json = sr.ReadToEnd();
                }

                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> root = ser.Deserialize<Dictionary<string, object>>(json);
                if (root != null && root.ContainsKey("smoothMotion"))
                {
                    Dictionary<string, object> sm = root["smoothMotion"] as Dictionary<string, object>;
                    if (sm != null)
                    {
                        string state = sm.ContainsKey("state") && sm["state"] != null ? sm["state"].ToString() : "unknown";
                        string drv = sm.ContainsKey("driverProfile") && sm["driverProfile"] != null ? sm["driverProfile"].ToString() : "";
                        string exe = "";
                        if (root.ContainsKey("process"))
                        {
                            Dictionary<string, object> proc = root["process"] as Dictionary<string, object>;
                            if (proc != null && proc.ContainsKey("executable") && proc["executable"] != null)
                                exe = proc["executable"].ToString();
                        }

                        string timeLabel = "";
                        if (root.ContainsKey("updatedAt") && root["updatedAt"] != null)
                        {
                            DateTime dtUtc;
                            if (DateTime.TryParse(root["updatedAt"].ToString(), CultureInfo.InvariantCulture,
                                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dtUtc))
                            {
                                timeLabel = dtUtc.ToLocalTime().ToString("MM-dd HH:mm");
                            }
                        }
                        if (string.IsNullOrEmpty(timeLabel))
                        {
                            try { timeLabel = File.GetLastWriteTime(_encoreStatusJsonPath).ToString("MM-dd HH:mm"); } catch { }
                        }

                        _lastSessionState = state.Trim().ToLowerInvariant();
                        _lastSessionDrv = drv;
                        _lastSessionExe = exe;
                        _lastSessionTimeLabel = timeLabel;

                        string timeSuffix = string.IsNullOrEmpty(timeLabel) ? "" : (" · " + timeLabel);

                        if (_lastSessionState == "active")
                        {
                            _valSessionStatus.Text = string.Format("✓ 已激活 active ({0}, 驱动 {1}{2})",
                                string.IsNullOrEmpty(exe) ? "WoW" : exe, string.IsNullOrEmpty(drv) ? "未知" : drv, timeSuffix);
                            _valSessionStatus.Foreground = P.AccentGreen;
                        }
                        else if (_lastSessionState == "waiting")
                        {
                            _valSessionStatus.Text = string.Format("⚠ 未激活 waiting (驱动 {0}{1} — 补丁已加载但驱动未启动补帧)",
                                string.IsNullOrEmpty(drv) ? "未知" : drv, timeSuffix);
                            _valSessionStatus.Foreground = P.AccentGold;
                        }
                        else if (_lastSessionState == "wrong-api")
                        {
                            _valSessionStatus.Text = string.Format("✕ 接口不匹配 wrong-api ({0} — 请核对游戏内是否为 DX12)",
                                string.IsNullOrEmpty(timeLabel) ? "最近" : timeLabel);
                            _valSessionStatus.Foreground = P.AccentRed;
                        }
                        else if (_lastSessionState == "driver-not-inspected")
                        {
                            _valSessionStatus.Text = string.Format("✕ 驱动未通过校验 ({0} — 请核对精确驱动白名单)",
                                string.IsNullOrEmpty(timeLabel) ? "最近" : timeLabel);
                            _valSessionStatus.Foreground = P.AccentRed;
                        }
                        else if (_lastSessionState == "off")
                        {
                            _valSessionStatus.Text = string.Format("⚠ 已加载但未激活 off ({0} — 请核对配置或重启游戏)",
                                string.IsNullOrEmpty(timeLabel) ? "最近" : timeLabel);
                            _valSessionStatus.Foreground = P.AccentGold;
                        }
                        else
                        {
                            _valSessionStatus.Text = state + (string.IsNullOrEmpty(drv) ? "" : (" (驱动 " + drv + timeSuffix + ")"));
                            _valSessionStatus.Foreground = P.AccentGold;
                        }

                        if (triggerFullRefresh && !prevState.Equals(_lastSessionState, StringComparison.OrdinalIgnoreCase))
                        {
                            RefreshAllStatus();
                        }
                        return;
                    }
                }
            }
            catch { }

            _valSessionStatus.Text = "日志读取中...";
            _valSessionStatus.Foreground = P.Muted;
        }

        private void SetBadge(string bgHex, string borderHex, Brush fg, string text)
        {
            _badgeStatus.Background = P.Make(bgHex);
            _badgeStatus.BorderBrush = P.Make(borderHex);
            _dotStatus.Fill = fg;
            _txtStatusText.Text = text;
            _txtStatusText.Foreground = fg;
        }

        private void ShowAlertBanner(string type, string text)
        {
            ShowAlertBanner(type, text, null, "");
        }

        private void ShowAlertBanner(string type, string text, string actionLabel, string actionKind)
        {
            if (string.IsNullOrEmpty(text))
            {
                _alertBanner.Visibility = Visibility.Collapsed;
                _btnBannerAction.Visibility = Visibility.Collapsed;
                _bannerActionKind = "";
                return;
            }

            if (type == "error")
            {
                _alertBanner.Background = P.Make("#3A1414");
                _alertBanner.BorderBrush = P.Make("#6E2424");
                _txtAlertBanner.Foreground = P.Make("#E6A0A0");
                _btnBannerAction.BorderBrush = P.AccentRed;
            }
            else if (type == "info")
            {
                _alertBanner.Background = P.Make("#0E2436");
                _alertBanner.BorderBrush = P.Make("#1785D1");
                _txtAlertBanner.Foreground = P.AccentCyan;
                _btnBannerAction.BorderBrush = P.Accent;
            }
            else
            {
                _alertBanner.Background = P.Make("#282312");
                _alertBanner.BorderBrush = P.Make("#5C4E1B");
                _txtAlertBanner.Foreground = P.AccentGold;
                _btnBannerAction.BorderBrush = P.AccentGold;
            }

            _txtAlertBanner.Text = text;
            if (!string.IsNullOrEmpty(actionLabel) && !string.IsNullOrEmpty(actionKind))
            {
                _btnBannerAction.Content = actionLabel;
                _bannerActionKind = actionKind;
                _btnBannerAction.Visibility = Visibility.Visible;
            }
            else
            {
                _btnBannerAction.Visibility = Visibility.Collapsed;
                _bannerActionKind = "";
            }
            _alertBanner.Visibility = Visibility.Visible;
        }

        private void RemoveIntegratedGxAdapterFromConfigWtf(string wtfPath, string curAdapter)
        {
            if (string.IsNullOrEmpty(wtfPath) || !File.Exists(wtfPath)) return;
            try
            {
                string[] lines = File.ReadAllLines(wtfPath, Encoding.UTF8);
                List<string> kept = new List<string>();
                bool removed = false;
                foreach (string line in lines)
                {
                    if (Regex.IsMatch(line, @"^\s*SET\s+GxAdapter\b", RegexOptions.IgnoreCase))
                    {
                        removed = true;
                        continue;
                    }
                    kept.Add(line);
                }
                if (removed)
                {
                    File.WriteAllLines(wtfPath, kept.ToArray(), new UTF8Encoding(false));
                    AddLog("已移除 Config.wtf 中指向核显的 GxAdapter（" + curAdapter + "），使游戏优先使用高性能显卡。");
                }
            }
            catch (UnauthorizedAccessException)
            {
                AddLog("【权限不足】移除 Config.wtf 中核显 GxAdapter 被拒绝，请在游戏内「选项 → 图形 → 图形卡」手动选为 NVIDIA RTX 显卡。");
            }
            catch (Exception ex)
            {
                AddLog("清理 Config.wtf GxAdapter 异常: " + ex.Message);
            }
        }

        private void HandleBannerActionClick()
        {
            if (_bannerActionKind == "open_hags")
            {
                try
                {
                    Process.Start(new ProcessStartInfo("ms-settings:display-advancedgraphics") { UseShellExecute = true });
                    AddLog("已打开 Windows 显示卡设置，请开启「硬件加速 GPU 调度/计划」并重启电脑。");
                }
                catch (Exception ex)
                {
                    AddLog("打开系统显示卡设置失败: " + ex.Message);
                    MessageBox.Show(
                        "未能自动调起系统设置。\n\n请按 Win + I 打开系统设置，顶部直接搜索「硬件加速」，在结果中打开「硬件加速 GPU 调度 / 计划」并重启电脑。",
                        "手动开启指引", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else if (_bannerActionKind == "bind_high_perf_gpu")
            {
                if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
                {
                    MessageBox.Show("请先选择有效的魔兽世界客户端目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                string exeFull = Path.Combine(_currentClientDir, _currentExeName);
                string errMsg;
                if (!CompatibilityEngine.WriteWindowsHighPerfGpuPreference(exeFull, out errMsg))
                {
                    AddLog("【错误】写入 Windows 高性能显卡偏好失败: " + errMsg);
                    MessageBox.Show("写入 Windows 高性能显卡偏好失败：\n" + errMsg, "绑定失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                string wtfPath = Path.Combine(_currentClientDir, @"WTF\Config.wtf");
                string curAdapter = CompatibilityEngine.ParseConfigWtfGxAdapter(wtfPath);
                if (CompatibilityEngine.IsAdapterPointingToIntegratedGpu(curAdapter))
                {
                    RemoveIntegratedGxAdapterFromConfigWtf(wtfPath, curAdapter);
                }
                AddLog("已为当前客户端绑定 Windows 高性能显卡（GpuPreference=2），请重启游戏生效。");
                RefreshAllStatus();
            }
        }

        private void SetBottomStatus(string text, Brush color)
        {
            if (_txtBottomStatus == null) return;
            _txtBottomStatus.Text = text ?? "";
            _txtBottomStatus.Foreground = color ?? P.Ink;
        }

        private void AddLog(string text)
        {
            ManagerLogger.Log(text);
            if (_txtLogBox != null)
            {
                _txtLogBox.Text = ManagerLogger.GetSessionLogText();
                _txtLogBox.ScrollToEnd();
            }

            Brush col = P.Ink;
            if (text.Contains("成功") || text.Contains("就绪") || text.Contains("写入") || text.Contains("部署") || text.Contains("激活") || text.Contains("恢复"))
                col = P.AccentGreen;
            else if (text.Contains("暂停") || text.Contains("警告") || text.Contains("提示") || text.Contains("切换") || text.Contains("旧版"))
                col = P.AccentGold;
            else if (text.Contains("卸载") || text.Contains("失败") || text.Contains("错误") || text.Contains("拦截") || text.Contains("拒绝") || text.Contains("不足"))
                col = P.AccentRed;

            SetBottomStatus(text, col);
        }

        private bool CheckGameProcess()
        {
            string[] procNames = new string[] { "Wow", "WowClassic", "WowT", "WowB", "WowClassicT", "WowClassicB" };
            foreach (string pn in procNames)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(pn);
                    if (procs != null && procs.Length > 0) return true;
                }
                catch { }
            }
            return false;
        }

        private bool SafeCheckBeforeAction()
        {
            if (CheckGameProcess())
            {
                AddLog("【拦截】检测到魔兽世界正在运行中，请先完全退出游戏后再修改 DLL 或配置。");
                MessageBox.Show("检测到魔兽世界客户端正在运行中！\n\n为防止 DLL 被系统占用导致替换失败，请先退出游戏后再执行此操作。",
                                "进程占用警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                return true;
            }
            return false;
        }

        private void RefreshAllStatus()
        {
            // 1. 显卡与驱动显示
            if (_gpuClass == "non_nvidia" || _gpuClass == "gtx" || _gpuClass == "non_rtx_nv")
            {
                _valGpuDriver.Text = string.Format("{0}（不支持 Smooth Motion）", _gpuName);
                _valGpuDriver.Foreground = P.AccentRed;
            }
            else if (_gpuClass == "rtx40" || _gpuClass == "rtx50")
            {
                _valGpuDriver.Text = string.Format("{0} · 驱动 {1}（原生支持 · 请用 NVIDIA App）",
                    _gpuName, string.IsNullOrEmpty(_driverShortVer) ? "未知" : _driverShortVer);
                _valGpuDriver.Foreground = P.AccentCyan;
            }
            else if (_gpuClass == "unknown")
            {
                _valGpuDriver.Text = "显卡检测未完成或异常";
                _valGpuDriver.Foreground = P.AccentGold;
            }
            else
            {
                string verDisp = string.IsNullOrEmpty(_driverShortVer) ? "未知" : _driverShortVer;
                if (_driverSupported)
                {
                    _valGpuDriver.Text = string.Format("{0} · 驱动 {1} (✓ 白名单支持)", _gpuName, verDisp);
                    _valGpuDriver.Foreground = P.AccentGreen;
                }
                else
                {
                    _valGpuDriver.Text = string.Format("{0} · 驱动 {1} (⚠ 不在白名单)", _gpuName, verDisp);
                    _valGpuDriver.Foreground = P.AccentGold;
                }
            }

            // 2. 运行会话与目录基础检查
            RefreshSessionStatusOnly(false);

            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
            {
                SetBadge("#181920", "#2A303F", P.Muted, "未选择游戏目录");
                _valProxy.Text = "请先选择包含 Wow.exe 的客户端目录";
                _valProxy.Foreground = P.Muted;
                _valGxApi.Text = "等待选择目录";
                _valGxApi.Foreground = P.Muted;
                _btnPrimary.Content = "请先选择目录";
                _btnPrimary.Background = P.BtnSecBg;
                _btnPrimary.BorderBrush = P.BtnSecBorder;
                _btnPrimary.Foreground = P.Muted;
                _primaryMode = "blocked";
                _btnUninstall.IsEnabled = false;
                _btnUninstall.Opacity = 0.45;
                ShowAlertBanner(null, "");
                return;
            }

            bool hasAnyResidue = File.Exists(_winmmPath) || File.Exists(_disabledWinmmPath) ||
                                 File.Exists(_oldBakWinmmPath) || File.Exists(_jsoncPath) ||
                                 File.Exists(_legacyIniPath) || Directory.Exists(_encoreLogsDir);
            _btnUninstall.IsEnabled = hasAnyResidue;
            _btnUninstall.Opacity = hasAnyResidue ? 1.0 : 0.45;

            bool winmmExists = File.Exists(_winmmPath);
            bool disabledExists = File.Exists(_disabledWinmmPath);
            bool isV270Exact = false;
            FileInfo winmmInfo = null;
            if (winmmExists)
            {
                winmmInfo = new FileInfo(_winmmPath);
                string hash = ComputeFileSha256(_winmmPath);
                isV270Exact = hash.Equals(EXPECTED_WINMM_SHA256, StringComparison.OrdinalIgnoreCase);
            }

            string wtfPath = Path.Combine(_currentClientDir, @"WTF\Config.wtf");
            string gameGxApi = CompatibilityEngine.ParseConfigWtfGxApi(wtfPath);
            string apiSeverity;
            string apiEvalText = CompatibilityEngine.EvaluateApiStatus(
                _gpuClass, gameGxApi, _loadedSmoothMotionApi, winmmExists, out apiSeverity);

            _valGxApi.Text = apiEvalText;
            if (apiSeverity == "error") _valGxApi.Foreground = P.AccentRed;
            else if (apiSeverity == "warn") _valGxApi.Foreground = P.AccentGold;
            else _valGxApi.Foreground = P.AccentGreen;

            // 3. 硬拦截资格评估 & 顶部警示条（含 v6.1 环境预检与 waiting 精准排错）
            string blockCode, blockTitle, blockMessage;
            bool canDeploy = CompatibilityEngine.CanDeploy(
                _gpuClass, _driverShortVer, _driverSupported, _currentExeArch,
                out blockCode, out blockTitle, out blockMessage);

            string bnetD3d11Arg = CompatibilityEngine.DetectBattleNetD3d11Arg(_currentClientDir, null);
            List<string> conflictFiles = CompatibilityEngine.ScanConflictFiles(_currentClientDir, false);
            string gxAdapter = CompatibilityEngine.ParseConfigWtfGxAdapter(wtfPath);
            string exeFullPath = Path.Combine(_currentClientDir, _currentExeName);
            string gpuPrefVal = CompatibilityEngine.ReadWindowsGpuPreference(exeFullPath);
            bool isHighPerfPref = CompatibilityEngine.IsHighPerfGpuPreference(gpuPrefVal);

            if (!canDeploy)
            {
                if (blockCode == "x86" || blockCode == "unsupported_gpu")
                    ShowAlertBanner("error", "硬拦截：" + blockMessage);
                else if (blockCode == "rtx40_50_native")
                    ShowAlertBanner("info", blockMessage);
                else
                    ShowAlertBanner("warn", "硬拦截：" + blockMessage.Replace("\n\n", " ").Replace("\n", " "));
            }
            else if (_hagsState == "unsupported_os")
            {
                ShowAlertBanner("error", _hagsGuidance);
            }
            else if (_hagsState == "disabled" || _hagsState == "default_off_win10")
            {
                ShowAlertBanner("warn", _hagsGuidance, "打开显示卡设置", "open_hags");
            }
            else if (!string.IsNullOrEmpty(bnetD3d11Arg))
            {
                ShowAlertBanner("warn", "检测到战网启动参数包含 " + bnetD3d11Arg + "，会强制覆盖 DX12 设置导致补帧失效。请到战网「游戏设置 → 额外命令行参数」中删除后重启游戏。");
            }
            else if (apiSeverity == "warn" && winmmExists)
            {
                ShowAlertBanner("warn", apiEvalText + "。点下方「修复接口并启用」可同步处理。");
            }
            else if (conflictFiles.Count > 0)
            {
                ShowAlertBanner("warn", "检测到魔兽目录存在可能冲突的第三方 DLL：" + string.Join("、", conflictFiles.ToArray()) + "。如补帧未生效，建议先备份移出后重启游戏。");
            }
            else if (winmmExists && _lastSessionState == "waiting")
            {
                List<string> overlays = CompatibilityEngine.DetectRunningOverlayProcesses();
                if (_hasIntegratedGpu && (CompatibilityEngine.IsAdapterPointingToIntegratedGpu(gxAdapter) || !isHighPerfPref))
                {
                    ShowAlertBanner("warn",
                        "上次运行卡在 waiting：检测到核显与独显共存且未锁定高性能显卡，可先绑定高性能独显并在游戏内确认图形卡选为 NVIDIA RTX，再重启游戏。",
                        "绑定高性能独显", "bind_high_perf_gpu");
                }
                else if (_hagsState == "default_os")
                {
                    ShowAlertBanner("warn",
                        "上次运行卡在 waiting：请确认 Windows「硬件加速 GPU 调度/计划」已开启并重启过电脑，且已进入角色 3D 画面。",
                        "打开显示卡设置", "open_hags");
                }
                else if (overlays.Count > 0)
                {
                    ShowAlertBanner("warn",
                        "上次运行卡在 waiting：检测到后台叠加层（" + string.Join("、", overlays.ToArray()) + "），建议临时关闭后重启游戏；如刚开启硬件加速 GPU 调度，请先重启电脑。");
                }
                else
                {
                    ShowAlertBanner("warn",
                        "上次运行卡在 waiting：如刚修改「硬件加速 GPU 调度/计划」请先重启电脑；确认进到角色 3D 画面且游戏内为 DirectX 12 + NVIDIA 独显。",
                        "打开显示卡设置", "open_hags");
                }
            }
            else if (_hasIntegratedGpu && CompatibilityEngine.IsAdapterPointingToIntegratedGpu(gxAdapter))
            {
                ShowAlertBanner("warn",
                    "检测到 Config.wtf 当前图形卡指向核显（" + gxAdapter + "），会导致 Smooth Motion 无法启动，建议绑定高性能独显。",
                    "绑定高性能独显", "bind_high_perf_gpu");
            }
            else if (_gpuClass == "rtx20")
            {
                ShowAlertBanner("warn", "RTX 20（Turing）为实验性支持：仅支持 DirectX 12（不支持 DX11），要求驱动 621.47 / 621.40 / 621.35 / 621.24 / 621.14 / 621.01。");
            }
            else
            {
                ShowAlertBanner(null, "");
            }

            // 4. 补帧核心状态与唯一主按钮计算（安全不变量：已部署时暂停/卸载永不拦截）
            string archBadge = (_currentExeArch == "x64") ? "64 位 ✓" : (_currentExeArch == "x86" ? "32 位 ✕" : "架构未知");

            if (winmmExists)
            {
                if (!isV270Exact)
                {
                    SetBadge("#282312", "#5C4E1B", P.AccentGold, "检测到旧版核心");
                    _valProxy.Text = string.Format("winmm.dll ({0:F2} MB · 非 v2.7.0 · {1})", winmmInfo.Length / (1024.0 * 1024.0), archBadge);
                    _valProxy.Foreground = P.AccentGold;

                    if (canDeploy)
                    {
                        _primaryMode = "upgrade";
                        _btnPrimary.Content = "升级补帧 (v2.7.0)";
                        _btnPrimary.Background = P.BtnPrimaryBg;
                        _btnPrimary.BorderBrush = P.Accent;
                        _btnPrimary.Foreground = Brushes.White;
                    }
                    else
                    {
                        _primaryMode = "pause";
                        _btnPrimary.Content = "暂停补帧 (恢复原生)";
                        _btnPrimary.Background = P.BtnStopBg;
                        _btnPrimary.BorderBrush = P.BtnStopBorder;
                        _btnPrimary.Foreground = P.Make("#E6A0A0");
                    }
                }
                else if (!_loadedSmoothMotionEnabled || apiSeverity == "warn" || apiSeverity == "error")
                {
                    SetBadge("#282312", "#5C4E1B", P.AccentGold, "配置需同步");
                    _valProxy.Text = string.Format("winmm.dll ({0:F1} MB · v2.7.0 · {1})", winmmInfo.Length / (1024.0 * 1024.0), archBadge);
                    _valProxy.Foreground = P.AccentGold;

                    if (canDeploy)
                    {
                        _primaryMode = "fix_api";
                        _btnPrimary.Content = "修复接口并启用";
                        _btnPrimary.Background = P.BtnPrimaryBg;
                        _btnPrimary.BorderBrush = P.Accent;
                        _btnPrimary.Foreground = Brushes.White;
                    }
                    else
                    {
                        _primaryMode = "pause";
                        _btnPrimary.Content = "暂停补帧 (恢复原生)";
                        _btnPrimary.Background = P.BtnStopBg;
                        _btnPrimary.BorderBrush = P.BtnStopBorder;
                        _btnPrimary.Foreground = P.Make("#E6A0A0");
                    }
                }
                else
                {
                    if (!canDeploy)
                    {
                        SetBadge("#282312", "#5C4E1B", P.AccentGold, blockTitle);
                        _valProxy.Text = string.Format("已部署 v2.7.0，但当前环境受限 ({0})", blockTitle);
                        _valProxy.Foreground = P.AccentGold;
                    }
                    else
                    {
                        if (_lastSessionState == "active")
                        {
                            SetBadge("#102416", "#1B5C2A", P.AccentGreen, "已激活 · v2.7.0");
                            _valProxy.Text = string.Format("已部署 RTX Encore v2.7.0 ({0:F1} MB · {1})", winmmInfo.Length / (1024.0 * 1024.0), archBadge);
                            _valProxy.Foreground = P.AccentGreen;
                        }
                        else if (_lastSessionState == "waiting" || _lastSessionState == "off" ||
                                 _lastSessionState == "wrong-api" || _lastSessionState == "failed" ||
                                 _lastSessionState == "driver-not-inspected")
                        {
                            SetBadge("#282312", "#5C4E1B", P.AccentGold, "已部署 · 未激活");
                            _valProxy.Text = string.Format("已部署 RTX Encore v2.7.0 ({0:F1} MB · {1} · 未激活)", winmmInfo.Length / (1024.0 * 1024.0), archBadge);
                            _valProxy.Foreground = P.AccentGold;
                        }
                        else
                        {
                            SetBadge("#0E2436", "#1785D1", P.AccentCyan, "已部署 · 待进游戏验证");
                            _valProxy.Text = string.Format("已部署 RTX Encore v2.7.0 ({0:F1} MB · {1})", winmmInfo.Length / (1024.0 * 1024.0), archBadge);
                            _valProxy.Foreground = P.AccentGreen;
                        }
                    }

                    _primaryMode = "pause";
                    _btnPrimary.Content = "暂停补帧";
                    _btnPrimary.Background = P.BtnStopBg;
                    _btnPrimary.BorderBrush = P.BtnStopBorder;
                    _btnPrimary.Foreground = P.Make("#E6A0A0");
                }
            }
            else if (disabledExists)
            {
                SetBadge("#282312", "#5C4E1B", P.AccentGold, "已暂停 (原生模式)");
                _valProxy.Text = "已暂停 (winmm.dll.disabled · " + archBadge + ")";
                _valProxy.Foreground = P.AccentGold;

                if (canDeploy)
                {
                    _primaryMode = "resume";
                    _btnPrimary.Content = "恢复补帧";
                    _btnPrimary.Background = P.BtnPrimaryBg;
                    _btnPrimary.BorderBrush = P.Accent;
                    _btnPrimary.Foreground = Brushes.White;
                }
                else
                {
                    _primaryMode = "blocked";
                    _btnPrimary.Content = blockTitle;
                    _btnPrimary.Background = P.Make("#181920");
                    _btnPrimary.BorderBrush = P.Line2;
                    _btnPrimary.Foreground = P.Muted;
                }
            }
            else
            {
                if (!canDeploy)
                {
                    SetBadge(blockCode == "rtx40_50_native" ? "#0E2436" : (blockCode == "unsupported_driver" ? "#282312" : "#3A1414"),
                             blockCode == "rtx40_50_native" ? "#1785D1" : (blockCode == "unsupported_driver" ? "#5C4E1B" : "#6E2424"),
                             blockCode == "rtx40_50_native" ? P.AccentCyan : (blockCode == "unsupported_driver" ? P.AccentGold : P.AccentRed),
                             blockTitle);
                    _valProxy.Text = "未部署（" + blockTitle + " · " + archBadge + "）";
                    _valProxy.Foreground = (blockCode == "rtx40_50_native") ? P.AccentCyan : P.AccentGold;
                    _primaryMode = "blocked";
                    _btnPrimary.Content = (blockCode == "rtx40_50_native") ? "请改用 NVIDIA App" : "无法部署（环境不符）";
                    _btnPrimary.Background = P.Make("#181920");
                    _btnPrimary.BorderBrush = P.Line2;
                    _btnPrimary.Foreground = P.Dim;
                }
                else
                {
                    SetBadge("#181920", "#2A303F", P.Muted, "未安装");
                    _valProxy.Text = "未部署（" + archBadge + "，点击下方一键开启）";
                    _valProxy.Foreground = P.Muted;
                    _primaryMode = "deploy";
                    _btnPrimary.Content = "一键开启补帧";
                    _btnPrimary.Background = P.BtnPrimaryBg;
                    _btnPrimary.BorderBrush = P.Accent;
                    _btnPrimary.Foreground = Brushes.White;
                }
            }
        }

        private void HandlePrimaryButtonClick()
        {
            if (_primaryMode == "pause" || _primaryMode == "resume")
            {
                DoToggle();
            }
            else if (_primaryMode == "blocked")
            {
                if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
                {
                    MessageBox.Show("请先通过上方「浏览...」选择有效的魔兽世界客户端目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                string blockCode, blockTitle, blockMessage;
                CompatibilityEngine.CanDeploy(_gpuClass, _driverShortVer, _driverSupported, _currentExeArch, out blockCode, out blockTitle, out blockMessage);
                MessageBox.Show(blockMessage, blockTitle, MessageBoxButton.OK,
                    blockCode == "rtx40_50_native" ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            else
            {
                DoDeployOrFix();
            }
        }

        private void DoToggle()
        {
            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
            {
                MessageBox.Show("请先选择有效的魔兽世界客户端目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (SafeCheckBeforeAction()) return;

            try
            {
                if (File.Exists(_winmmPath))
                {
                    if (File.Exists(_disabledWinmmPath)) File.Delete(_disabledWinmmPath);
                    File.Move(_winmmPath, _disabledWinmmPath);
                    AddLog("已暂停补帧：已将 winmm.dll 重命名为 winmm.dll.disabled（保留配置与日志）。");
                }
                else if (File.Exists(_disabledWinmmPath))
                {
                    string blockCode, blockTitle, blockMessage;
                    if (!CompatibilityEngine.CanDeploy(_gpuClass, _driverShortVer, _driverSupported, _currentExeArch, out blockCode, out blockTitle, out blockMessage))
                    {
                        AddLog("【硬拦截】无法恢复补帧: " + blockTitle);
                        MessageBox.Show(blockMessage, blockTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    File.Move(_disabledWinmmPath, _winmmPath);
                    AddLog("已恢复启用补帧：winmm.dll 已就位。");
                }
                else
                {
                    DoDeployOrFix();
                    return;
                }
            }
            catch (UnauthorizedAccessException)
            {
                AddLog("【权限不足】重命名 winmm.dll 被拒绝，请以管理员身份运行本工具。");
                MessageBox.Show("修改目录文件权限不足。\n\n若游戏安装在 Program Files 等受保护目录，请右键本工具选择「以管理员身份运行」。",
                    "权限提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                AddLog("切换状态异常: " + ex.Message);
            }
            RefreshAllStatus();
        }

        private void DoDeployOrFix()
        {
            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir) || FindWowExeInDir(_currentClientDir) == null)
            {
                AddLog("【错误】当前目录无效或不包含魔兽客户端主程序: " + _currentClientDir);
                MessageBox.Show("请先通过上方「浏览...」选择包含 Wow.exe / WowClassic.exe 的魔兽客户端目录！", "目录无效", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SafeCheckBeforeAction()) return;

            string blockCode, blockTitle, blockMessage;
            if (!CompatibilityEngine.CanDeploy(_gpuClass, _driverShortVer, _driverSupported, _currentExeArch, out blockCode, out blockTitle, out blockMessage))
            {
                AddLog("【硬拦截】" + blockTitle + " (" + blockCode + ")");
                MessageBox.Show(blockMessage, blockTitle, MessageBoxButton.OK,
                    blockCode == "rtx40_50_native" ? MessageBoxImage.Information : MessageBoxImage.Warning);
                return;
            }

            try
            {
                string wtfPath = Path.Combine(_currentClientDir, @"WTF\Config.wtf");
                string gameApi = CompatibilityEngine.ParseConfigWtfGxApi(wtfPath);
                string targetApi = "d3d12";

                if (_gpuClass == "rtx20")
                {
                    targetApi = "d3d12";
                    if (gameApi != "d3d12" && gameApi != "d3d12_default")
                    {
                        EnsureGameGxApi("D3D12");
                    }
                }
                else if (gameApi == "d3d9" || gameApi == "opengl" || gameApi.StartsWith("unknown:"))
                {
                    targetApi = "d3d12";
                    EnsureGameGxApi("D3D12");
                    AddLog("检测到不支持的旧版图形接口 (" + gameApi + ")，已自动切为 DirectX 12。");
                }
                else if (gameApi == "d3d11")
                {
                    MessageBoxResult apiChoice = MessageBox.Show(
                        "检测到当前游戏 Config.wtf 设置为 DirectX 11。\n\n" +
                        "RTX 30 支持 DX11 与 DX12，但魔兽世界使用 DirectX 12 性能与稳定性更佳：\n" +
                        "• 点击「是」：切换为 DirectX 12 并同步配置（推荐）\n" +
                        "• 点击「否」：保留游戏 DirectX 11，并将补帧配置同步设为 d3d11\n" +
                        "• 点击「取消」：取消本次操作",
                        "DirectX 11 / 12 同步选择",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);

                    if (apiChoice == MessageBoxResult.Cancel)
                    {
                        AddLog("用户取消了部署操作。");
                        return;
                    }
                    else if (apiChoice == MessageBoxResult.Yes)
                    {
                        targetApi = "d3d12";
                        EnsureGameGxApi("D3D12");
                    }
                    else
                    {
                        targetApi = "d3d11";
                    }
                }
                else
                {
                    targetApi = "d3d12";
                    EnsureGameGxApi("D3D12");
                }

                if (File.Exists(_disabledWinmmPath))
                {
                    File.Delete(_disabledWinmmPath);
                }

                bool needExtract = true;
                if (File.Exists(_winmmPath))
                {
                    string existingHash = ComputeFileSha256(_winmmPath);
                    if (existingHash.Equals(EXPECTED_WINMM_SHA256, StringComparison.OrdinalIgnoreCase))
                    {
                        needExtract = false;
                        AddLog("核心文件 winmm.dll 已是 " + ENCORE_VERSION + "（SHA-256 校验通过）。");
                    }
                    else
                    {
                        if (!File.Exists(_oldBakWinmmPath))
                        {
                            File.Copy(_winmmPath, _oldBakWinmmPath, true);
                            AddLog("检测到旧版 winmm.dll，已备份为 winmm.dll.old_bak。");
                        }
                    }
                }

                if (needExtract)
                {
                    string errMsg;
                    if (!ExtractEmbeddedWinmm(_winmmPath, out errMsg))
                    {
                        AddLog("【错误】释放 winmm.dll 失败: " + errMsg);
                        MessageBox.Show("释放核心文件失败：\n" + errMsg, "部署失败", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    FileInfo fi = new FileInfo(_winmmPath);
                    AddLog(string.Format("已释放并校验 {0} 核心: winmm.dll ({1:F1} MB)", ENCORE_VERSION, fi.Length / (1024.0 * 1024.0)));
                }

                if (File.Exists(_legacyIniPath))
                {
                    try { File.Delete(_legacyIniPath); AddLog("已清理旧版残留配置文件 dlssg_sm86.ini。"); } catch { }
                }

                bool perfOn = (_chkLogPerformance.IsChecked == true);
                WriteConfigToJsonc(true, targetApi, perfOn, true);

                _suppressUiEvents = true;
                SetComboByValue(_cbSmoothMotionApi, targetApi);
                _suppressUiEvents = false;

                AddLog("【部署就绪】请通过战网或游戏启动，确保游戏内图形 API 为 " + targetApi.ToUpperInvariant() + "。");
            }
            catch (UnauthorizedAccessException)
            {
                AddLog("【权限不足】写入游戏目录被拒绝，请右键以管理员身份运行本工具。");
                MessageBox.Show("写入游戏目录时权限不足。\n\n若游戏安装在 Program Files 等受保护目录，请右键本工具选择「以管理员身份运行」后再试。",
                    "权限提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                ManagerLogger.LogException("DoDeployOrFix", ex);
                AddLog("部署异常: " + ex.Message);
                MessageBox.Show("部署过程发生异常: " + ex.Message, "部署异常", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            RefreshAllStatus();
        }

        private void DoUninstall()
        {
            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
            {
                MessageBox.Show("请先选择有效的魔兽世界客户端目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (SafeCheckBeforeAction()) return;

            MessageBoxResult res = MessageBox.Show(
                "确定要从当前客户端彻底卸载补帧模块并还原吗？\n\n将清理：\n• winmm.dll / winmm.dll.disabled / winmm.dll.old_bak\n• rtx-encore.jsonc\n• rtx-encore-logs 目录\n• 旧版遗留 dlssg_sm86.ini（若有）\n\n清理后客户端恢复官方纯净状态。",
                "确认卸载还原",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes) return;

            try
            {
                if (File.Exists(_winmmPath)) File.Delete(_winmmPath);
                if (File.Exists(_disabledWinmmPath)) File.Delete(_disabledWinmmPath);
                if (File.Exists(_oldBakWinmmPath)) File.Delete(_oldBakWinmmPath);
                if (File.Exists(_jsoncPath)) File.Delete(_jsoncPath);
                if (File.Exists(_legacyIniPath)) File.Delete(_legacyIniPath);
                if (Directory.Exists(_encoreLogsDir)) Directory.Delete(_encoreLogsDir, true);

                AddLog("【卸载还原完成】已清除所有补帧文件、旧备份与日志，客户端已恢复纯净状态。");
            }
            catch (UnauthorizedAccessException)
            {
                AddLog("【权限不足】删除游戏目录文件被拒绝，请以管理员身份运行本工具。");
                MessageBox.Show("删除文件时权限不足，请右键本工具选择「以管理员身份运行」后再试。", "权限提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                AddLog("卸载过程发生异常: " + ex.Message);
            }
            LoadConfigFromJsonc();
            RefreshAllStatus();
        }

        private void DoExportDiagnostics()
        {
            try
            {
                List<string> branchDirs = new List<string>();
                foreach (WoWBranchInfo b in _branches)
                {
                    if (!string.IsNullOrEmpty(b.DirPath))
                    {
                        branchDirs.Add(b.DirPath);
                    }
                }

                AddLog("正在生成诊断包 (.zip)...");
                string zipPath = DiagnosticExporter.ExportBundle(
                    null,
                    _wowRootDir,
                    _currentClientDir,
                    _currentExeName,
                    _gpuClass,
                    _driverShortVer,
                    _driverSupported,
                    EXPECTED_WINMM_SHA256,
                    ENCORE_VERSION,
                    branchDirs);

                FileInfo fi = new FileInfo(zipPath);
                double kb = fi.Length / 1024.0;
                AddLog(string.Format("【导出诊断包成功】已生成: {0} ({1:F1} KB)", zipPath, kb));

                try
                {
                    Process.Start("explorer.exe", "/select,\"" + zipPath + "\"");
                }
                catch { }

                MessageBox.Show(
                    string.Format("诊断包已生成到桌面：\n{0}\n（大小: {1:F1} KB）\n\n仅包含显卡/驱动/PE/接口检测摘要、图像设置、管理器日志与 rtx-encore 运行日志，不含战网账号或插件存档。",
                        zipPath, kb),
                    "诊断包导出成功",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ManagerLogger.LogException("DoExportDiagnostics", ex);
                AddLog("导出诊断包失败: " + ex.Message);
                MessageBox.Show("导出诊断包失败：\n" + ex.Message, "导出失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
