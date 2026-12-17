using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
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
    // 显示拓扑 / 运行日志 / 统一诊断数据模型
    // ==========================================
    public class DisplayOutputInfo
    {
        public string DeviceName { get; set; }
        public string AdapterName { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int RefreshHz { get; set; }
        public bool IsPrimary { get; set; }
        public int StateFlags { get; set; }
        public bool IsIntegratedGpu { get; set; }
        public bool IsNvidiaGpu { get; set; }
    }

    public class EncoreRuntimeSnapshot
    {
        public bool StatusExists { get; set; }
        public DateTime StatusLastWriteUtc { get; set; }
        public string State { get; set; }
        public string DriverProfile { get; set; }
        public string Executable { get; set; }
        public string UpdatedAtRaw { get; set; }
        public string UpdatedAtLocal { get; set; }
        public List<string> Errors { get; set; }

        public bool LogExists { get; set; }
        public DateTime LogLastWriteUtc { get; set; }
        public int CudaKernelOk { get; set; }
        public int CudaKernelFailed { get; set; }
        public bool EncoreMenuArmed { get; set; }
        public bool HasNvPresentFailure { get; set; }
        public bool HasHookFailure { get; set; }
        public bool HasCudaFailure { get; set; }
        public bool HasDriverProfileMismatch { get; set; }
        public List<string> KeyLines { get; set; }

        public EncoreRuntimeSnapshot()
        {
            State = "";
            DriverProfile = "";
            Executable = "";
            UpdatedAtRaw = "";
            UpdatedAtLocal = "";
            Errors = new List<string>();
            KeyLines = new List<string>();
        }
    }

    public class DiagnosticFinding
    {
        public string Severity { get; set; }   // error, warn, info
        public string Code { get; set; }
        public string Message { get; set; }
        public string ActionLabel { get; set; }
        public string ActionKind { get; set; } // open_hags, bind_high_perf_gpu, reset_gxadapter_auto, fix_api, disable_menu_hook, relaunch_admin, open_nv_drivers, ""

        public DiagnosticFinding()
        {
            Severity = "info";
            Code = "";
            Message = "";
            ActionLabel = "";
            ActionKind = "";
        }
    }

    public class DiagnosticContext
    {
        public string ClientDir { get; set; }
        public string ExeName { get; set; }
        public string ExeArch { get; set; }
        public string GpuClass { get; set; }
        public string DriverShortVer { get; set; }
        public bool DriverSupported { get; set; }
        public bool CanDeploy { get; set; }
        public string BlockCode { get; set; }
        public string BlockTitle { get; set; }
        public string BlockMessage { get; set; }
        public bool IsAdmin { get; set; }
        public bool ClientDirWritable { get; set; }
        public bool HasIntegratedGpu { get; set; }
        public bool IsLikelyLaptop { get; set; }
        public DisplayOutputInfo PrimaryDisplay { get; set; }
        public string HagsState { get; set; }
        public string HagsGuidance { get; set; }
        public string BnetD3d11Arg { get; set; }
        public string GxAdapter { get; set; }
        public bool IsHighPerfPref { get; set; }
        public string ApiSeverity { get; set; }
        public string ApiEvalText { get; set; }
        public bool WinmmExists { get; set; }
        public string JsoncSmoothMotionApi { get; set; }
        public string JsoncDisableInGameMenu { get; set; }
        public List<string> ConflictFiles { get; set; }
        public List<string> OverlayProcesses { get; set; }
        public bool WowRunning { get; set; }
        public double WowRunningSeconds { get; set; }
        public bool ProxyLogStaleOrMissing { get; set; }
        public bool ForDiagnosticExport { get; set; }
        public EncoreRuntimeSnapshot Runtime { get; set; }

        public DiagnosticContext()
        {
            ClientDirWritable = true;
            JsoncSmoothMotionApi = "";
            JsoncDisableInGameMenu = "";
            ConflictFiles = new List<string>();
            OverlayProcesses = new List<string>();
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

        public static readonly string[] SUPPORTED_DRIVERS_LEGACY_RTX30 = new string[] {
            "620.12", "617.42", "617.14", "616.92", "616.64", "591.86"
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

            // 工作站专业卡优先识别，避免 Ada / Quadro 被消费级正则误分代
            if (Regex.IsMatch(gpuName, @"\bAda\b", RegexOptions.IgnoreCase) &&
                gpuName.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0) return "rtx40";
            if (Regex.IsMatch(gpuName, @"\bQuadro\s+RTX\b", RegexOptions.IgnoreCase)) return "rtx20";
            if (Regex.IsMatch(gpuName, @"\bRTX\s*A\d{3,4}\b", RegexOptions.IgnoreCase)) return "rtx30";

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

        public static bool IsLegacySupportedDriver(string gpuClass, string driverShortVer)
        {
            if (string.IsNullOrEmpty(driverShortVer)) return false;
            if (!IsDriverSupported(gpuClass, driverShortVer)) return false;
            string trimmed = driverShortVer.Trim();
            foreach (string item in SUPPORTED_DRIVERS_LEGACY_RTX30)
            {
                if (item.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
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

            string lastResult = "d3d12_default";
            try
            {
                using (FileStream fs = new FileStream(configWtfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        Match m = Regex.Match(line, @"^\s*SET\s+GxApi\s+(?:""([^""]*)""|(\S+))", RegexOptions.IgnoreCase);
                        if (m.Success)
                        {
                            string val = (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim();
                            if (string.IsNullOrEmpty(val) ||
                                val.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
                                val.Equals("default", StringComparison.OrdinalIgnoreCase))
                            {
                                lastResult = "d3d12_default";
                            }
                            else if (val.IndexOf("D3D12", StringComparison.OrdinalIgnoreCase) >= 0) lastResult = "d3d12";
                            else if (val.IndexOf("D3D11", StringComparison.OrdinalIgnoreCase) >= 0) lastResult = "d3d11";
                            else if (val.IndexOf("D3D9", StringComparison.OrdinalIgnoreCase) >= 0) lastResult = "d3d9";
                            else if (val.IndexOf("OpenGL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     val.Equals("GL", StringComparison.OrdinalIgnoreCase)) lastResult = "opengl";
                            else lastResult = "unknown:" + val;
                        }
                    }
                }
            }
            catch { }

            return lastResult;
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

            // 排除明确的 AMD / Intel 独立显卡（避免双独显台式机被误叫“核显”）
            if (Regex.IsMatch(gpuName, @"\bRX\s*\d{3,4}\b", RegexOptions.IgnoreCase) ||
                Regex.IsMatch(gpuName, @"\bArc(?:\s*\(TM\)|\s*™)?\s*[AB]\d{3}\b", RegexOptions.IgnoreCase) ||
                gpuName.IndexOf("Radeon Pro", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpuName.IndexOf("Radeon VII", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpuName.IndexOf("FirePro", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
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
            string lastVal = "";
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
                            lastVal = (v ?? "").Trim();
                        }
                    }
                }
            }
            catch { }
            return lastVal;
        }

        public static bool IsAdapterPointingToIntegratedGpu(string gxAdapterValue)
        {
            if (string.IsNullOrEmpty(gxAdapterValue)) return false;
            return LooksLikeRealIntegratedGpu(gxAdapterValue);
        }

        public static bool IsExplicitNonIntegratedGxAdapter(string gxAdapterValue)
        {
            if (string.IsNullOrEmpty(gxAdapterValue)) return false;
            string trimmed = gxAdapterValue.Trim();
            if (trimmed.Length == 0) return false;
            if (trimmed.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("auto detect", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("自动检测", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("0", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (IsAdapterPointingToIntegratedGpu(trimmed)) return false;
            return true;
        }

        public static bool RemoveGxAdapterFromConfigWtfFile(
            string wtfPath,
            out string removedValue,
            out bool unauthorized,
            out string errMsg)
        {
            removedValue = "";
            unauthorized = false;
            errMsg = "";
            if (string.IsNullOrEmpty(wtfPath) || !File.Exists(wtfPath)) return false;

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
                        if (string.IsNullOrEmpty(removedValue))
                        {
                            Match m = Regex.Match(line, @"^\s*SET\s+GxAdapter\s+(?:""([^""]*)""|(\S+))", RegexOptions.IgnoreCase);
                            if (m.Success)
                            {
                                removedValue = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                            }
                        }
                        continue;
                    }
                    kept.Add(line);
                }
                if (!removed) return false;

                File.WriteAllLines(wtfPath, kept.ToArray(), new UTF8Encoding(false));
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                unauthorized = true;
                errMsg = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                errMsg = ex.Message;
                return false;
            }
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

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        private const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x1;
        private const int DISPLAY_DEVICE_PRIMARY_DEVICE = 0x4;
        private const int DISPLAY_DEVICE_MIRRORING_DRIVER = 0x8;
        private const int ENUM_CURRENT_SETTINGS = -1;

        public static List<DisplayOutputInfo> EnumerateActiveDisplays()
        {
            List<DisplayOutputInfo> primaries = new List<DisplayOutputInfo>();
            List<DisplayOutputInfo> others = new List<DisplayOutputInfo>();
            try
            {
                for (uint i = 0; i < 64; i++)
                {
                    DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
                    dd.cb = Marshal.SizeOf(dd);
                    if (!EnumDisplayDevices(null, i, ref dd, 0)) break;

                    bool attached = (dd.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) != 0;
                    bool mirroring = (dd.StateFlags & DISPLAY_DEVICE_MIRRORING_DRIVER) != 0;
                    if (!attached || mirroring) continue;

                    string adapter = (dd.DeviceString ?? "").Trim();
                    DEVMODE dm = new DEVMODE();
                    dm.dmSize = (short)Marshal.SizeOf(dm);
                    int w = 0, h = 0, hz = 0;
                    if (EnumDisplaySettings(dd.DeviceName, ENUM_CURRENT_SETTINGS, ref dm))
                    {
                        w = dm.dmPelsWidth;
                        h = dm.dmPelsHeight;
                        hz = (dm.dmDisplayFrequency > 1) ? dm.dmDisplayFrequency : 0;
                    }

                    bool isPrimary = (dd.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0;
                    DisplayOutputInfo info = new DisplayOutputInfo();
                    info.DeviceName = (dd.DeviceName ?? "").Trim();
                    info.AdapterName = adapter;
                    info.Width = w;
                    info.Height = h;
                    info.RefreshHz = hz;
                    info.IsPrimary = isPrimary;
                    info.StateFlags = dd.StateFlags;
                    info.IsIntegratedGpu = LooksLikeRealIntegratedGpu(adapter);
                    info.IsNvidiaGpu = (ClassifyGpu(adapter) != "non_nvidia");

                    if (isPrimary) primaries.Add(info);
                    else others.Add(info);
                }
            }
            catch { }

            primaries.AddRange(others);
            return primaries;
        }

        public static DisplayOutputInfo GetPrimaryDisplay(List<DisplayOutputInfo> displays)
        {
            if (displays == null || displays.Count == 0) return null;
            foreach (DisplayOutputInfo d in displays)
            {
                if (d != null && d.IsPrimary) return d;
            }
            return displays[0];
        }

        private static bool IsPortableChassisCode(int code)
        {
            return (code == 8 || code == 9 || code == 10 || code == 11 ||
                    code == 12 || code == 14 || code == 18 || code == 21 ||
                    code == 30 || code == 31 || code == 32);
        }

        private static bool IsDesktopChassisCode(int code)
        {
            return (code == 3 || code == 4 || code == 5 || code == 6 ||
                    code == 7 || code == 15 || code == 16);
        }

        public static bool IsLikelyLaptop()
        {
            try
            {
                using (ManagementObjectSearcher batt = new ManagementObjectSearcher("SELECT Name FROM Win32_Battery"))
                {
                    foreach (ManagementObject mo in batt.Get())
                    {
                        return true;
                    }
                }

                bool sawDesktop = false;
                using (ManagementObjectSearcher enc = new ManagementObjectSearcher("SELECT ChassisTypes FROM Win32_SystemEnclosure"))
                {
                    foreach (ManagementObject mo in enc.Get())
                    {
                        ushort[] uTypes = mo["ChassisTypes"] as ushort[];
                        if (uTypes != null)
                        {
                            foreach (ushort ct in uTypes)
                            {
                                if (IsPortableChassisCode((int)ct)) return true;
                                if (IsDesktopChassisCode((int)ct)) sawDesktop = true;
                            }
                        }
                        else
                        {
                            int[] iTypes = mo["ChassisTypes"] as int[];
                            if (iTypes != null)
                            {
                                foreach (int ct in iTypes)
                                {
                                    if (IsPortableChassisCode(ct)) return true;
                                    if (IsDesktopChassisCode(ct)) sawDesktop = true;
                                }
                            }
                        }
                    }
                }
                if (sawDesktop) return false;
            }
            catch { }
            return true;
        }

        public static void ParseConfigWtfMaxFps(string configWtfPath, out bool useMaxFps, out int maxFps)
        {
            useMaxFps = false;
            maxFps = 0;
            if (string.IsNullOrEmpty(configWtfPath) || !File.Exists(configWtfPath)) return;
            try
            {
                using (FileStream fs = new FileStream(configWtfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        Match mUse = Regex.Match(line, @"^\s*SET\s+useMaxFPS\s+(?:""([^""]*)""|(\S+))", RegexOptions.IgnoreCase);
                        if (mUse.Success)
                        {
                            string v = (mUse.Groups[1].Success ? mUse.Groups[1].Value : mUse.Groups[2].Value).Trim();
                            useMaxFps = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                        }
                        Match mMax = Regex.Match(line, @"^\s*SET\s+maxFPS\s+(?:""([^""]*)""|(\S+))", RegexOptions.IgnoreCase);
                        if (mMax.Success)
                        {
                            string v = (mMax.Groups[1].Success ? mMax.Groups[1].Value : mMax.Groups[2].Value).Trim();
                            int p = 0;
                            double d = 0;
                            if (int.TryParse(v, out p)) maxFps = p;
                            else if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out d)) maxFps = (int)Math.Round(d);
                        }
                    }
                }
            }
            catch { }
        }

        public static string BuildRefreshTipText(DisplayOutputInfo primary, bool useMaxFps, int maxFps)
        {
            if (primary == null || primary.RefreshHz <= 1)
            {
                return "游戏内建议保持 DirectX 12；前台帧数上限可按需设为刷新率一半（如 144Hz 锁 72）以对齐刷新率并降功耗，追求低延迟且显卡未满载也可放宽。";
            }
            if (primary.RefreshHz <= 65)
            {
                return string.Format(
                    "当前主屏 {0}Hz：原生可稳 60 帧通常无需开补帧（不建议锁 30 补 60）；仅主城/团本原生不足 60 帧时开启。",
                    primary.RefreshHz);
            }
            int half = primary.RefreshHz / 2;
            if (useMaxFps && maxFps > 0 && maxFps > half + 5)
            {
                return string.Format(
                    "当前主屏 {0}Hz · 前台已锁 {1} FPS（侧重低延迟；若出现画面撕裂、帧节奏不稳或风扇偏吵，可降至约 {2} FPS 对齐刷新率）。",
                    primary.RefreshHz, maxFps, half);
            }
            if (useMaxFps && maxFps > 0)
            {
                return string.Format(
                    "当前主屏 {0}Hz · 前台已锁 {1} FPS（已对齐刷新率，兼顾流畅与低功耗；若追求更低操作延迟可适当放宽）。",
                    primary.RefreshHz, maxFps);
            }
            return string.Format(
                "当前主屏 {0}Hz · 未设前台帧数上限（显卡未满载且无明显撕裂可保持；若想对齐刷新率、防撕裂或降低发热噪音，可锁在约 {1} FPS）。",
                primary.RefreshHz, half);
        }

        public static bool CanWriteToDirectory(string dirPath)
        {
            if (string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath)) return true;
            string probe = Path.Combine(dirPath, ".wow_sm_write_probe_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            try
            {
                using (FileStream fs = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.WriteByte(0);
                }
                try { File.Delete(probe); } catch { }
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch
            {
                return true;
            }
        }

        private static readonly string[] WOW_PROCESS_NAMES = new string[] {
            "Wow", "WowClassic", "WowT", "WowB", "WowClassicT", "WowClassicB"
        };

        public static bool GetRunningWowProcessInfo(
            string currentClientDir,
            string currentExeName,
            out DateTime earliestStartUtc,
            out bool matchesCurrentClient,
            out string processSummary)
        {
            earliestStartUtc = DateTime.MinValue;
            matchesCurrentClient = false;
            processSummary = "";

            string normClientDir = string.IsNullOrEmpty(currentClientDir) ? "" : currentClientDir.TrimEnd('\\', '/');
            List<string> labels = new List<string>();
            DateTime matchedEarliest = DateTime.MaxValue;
            DateTime unknownPathMatchedNameEarliest = DateTime.MaxValue;
            bool sawMatchedPath = false;
            bool sawUnmatchedKnownPath = false;
            bool sawUnknownPathWithMatchingName = false;

            foreach (string pn in WOW_PROCESS_NAMES)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(pn);
                    if (procs == null || procs.Length == 0) continue;
                    foreach (Process p in procs)
                    {
                        try
                        {
                            labels.Add(string.Format("{0} (PID={1})", p.ProcessName, p.Id));

                            DateTime pStartUtc = DateTime.MinValue;
                            try { pStartUtc = p.StartTime.ToUniversalTime(); } catch { }

                            string modPath = "";
                            bool pathKnown = false;
                            try
                            {
                                if (p.MainModule != null && !string.IsNullOrEmpty(p.MainModule.FileName))
                                {
                                    modPath = p.MainModule.FileName;
                                    pathKnown = true;
                                }
                            }
                            catch { }

                            if (pathKnown && !string.IsNullOrEmpty(normClientDir))
                            {
                                string procDir = Path.GetDirectoryName(modPath);
                                if (!string.IsNullOrEmpty(procDir) &&
                                    procDir.TrimEnd('\\', '/').Equals(normClientDir, StringComparison.OrdinalIgnoreCase))
                                {
                                    sawMatchedPath = true;
                                    if (pStartUtc > DateTime.MinValue && pStartUtc < matchedEarliest)
                                    {
                                        matchedEarliest = pStartUtc;
                                    }
                                }
                                else
                                {
                                    sawUnmatchedKnownPath = true;
                                }
                            }
                            else
                            {
                                if (!string.IsNullOrEmpty(currentExeName) &&
                                    (p.ProcessName + ".exe").Equals(currentExeName, StringComparison.OrdinalIgnoreCase))
                                {
                                    sawUnknownPathWithMatchingName = true;
                                    if (pStartUtc > DateTime.MinValue && pStartUtc < unknownPathMatchedNameEarliest)
                                    {
                                        unknownPathMatchedNameEarliest = pStartUtc;
                                    }
                                }
                                else if (string.IsNullOrEmpty(normClientDir) &&
                                         pStartUtc > DateTime.MinValue && pStartUtc < unknownPathMatchedNameEarliest)
                                {
                                    sawUnknownPathWithMatchingName = true;
                                    unknownPathMatchedNameEarliest = pStartUtc;
                                }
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
            }

            if (labels.Count == 0) return false;

            processSummary = string.Join(", ", labels.ToArray());
            if (sawMatchedPath)
            {
                matchesCurrentClient = true;
                if (matchedEarliest < DateTime.MaxValue) earliestStartUtc = matchedEarliest;
            }
            else if (string.IsNullOrEmpty(normClientDir) && !sawUnmatchedKnownPath && sawUnknownPathWithMatchingName)
            {
                matchesCurrentClient = true;
                if (unknownPathMatchedNameEarliest < DateTime.MaxValue) earliestStartUtc = unknownPathMatchedNameEarliest;
            }
            return true;
        }

        public static bool IsProxyLogStaleForRunningProcess(EncoreRuntimeSnapshot runtime, DateTime wowStartUtc)
        {
            if (runtime == null || wowStartUtc <= DateTime.MinValue) return false;
            DateTime cutoff = wowStartUtc.AddSeconds(-5);
            bool logFresh = runtime.LogExists && runtime.LogLastWriteUtc >= cutoff;
            bool statusFresh = runtime.StatusExists && runtime.StatusLastWriteUtc >= cutoff;
            return !(logFresh || statusFresh);
        }

        public static void ReadJsoncAllFields(
            string jsoncPath,
            out string smEnabled,
            out string smApi,
            out string disableInGameMenu,
            out string logPerformance)
        {
            smEnabled = "(missing)";
            smApi = "";
            disableInGameMenu = "";
            logPerformance = "";
            if (string.IsNullOrEmpty(jsoncPath) || !File.Exists(jsoncPath)) return;
            try
            {
                using (FileStream fs = new FileStream(jsoncPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string text = sr.ReadToEnd();
                    Match mE = Regex.Match(text, @"(?m)(?:^|[{,])\s*""smoothMotionEnabled""\s*:\s*(true|false)\b");
                    if (mE.Success) smEnabled = mE.Groups[1].Value;
                    Match mA = Regex.Match(text, @"(?m)(?:^|[{,])\s*""smoothMotionApi""\s*:\s*""([^""]+)""");
                    if (mA.Success) smApi = mA.Groups[1].Value;
                    Match mMenu = Regex.Match(text, @"(?m)(?:^|[{,])\s*""disableInGameMenu""\s*:\s*(true|false)\b");
                    if (mMenu.Success) disableInGameMenu = mMenu.Groups[1].Value;
                    Match mPerf = Regex.Match(text, @"(?m)(?:^|[{,])\s*""logPerformance""\s*:\s*(true|false)\b");
                    if (mPerf.Success) logPerformance = mPerf.Groups[1].Value;
                }
            }
            catch { }
        }

        public static bool IsNonSmDiagnosticLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            return line.IndexOf("[RUNTIME] ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[LOAD] ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[NR ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[DLSS-PRESET]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[XeSS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[XEFG", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[UE]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[STARTUP]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("[FLIP-METERING]", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsNvPresentFailureLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            if (line.IndexOf("NvPresent", StringComparison.OrdinalIgnoreCase) < 0) return false;
            if (IsNonSmDiagnosticLine(line)) return false;
            if (line.IndexOf("version_status=", StringComparison.OrdinalIgnoreCase) >= 0) return false;

            string[] safeLines = new string[] {
                "NvPresent source:",
                "NvPresent candidate:",
                "Verified NvPresent path:",
                "NvPresent D3D11 backend initialized",
                "NvPresent D3D12 backend initialized",
                "NvPresent initializes when",
                "Vulkan init trace unavailable: NvPresent is not loaded"
            };
            foreach (string safe in safeLines)
            {
                if (line.IndexOf(safe, StringComparison.OrdinalIgnoreCase) >= 0) return false;
            }

            string[] explicitFailures = new string[] {
                "NvPresent D3D gate did not activate",
                "Loaded NvPresent64.dll path unavailable",
                "NvPresent discovery refused",
                "NvPresent discovery failed",
                "NvPresent refused",
                "NvPresent signature validation failed",
                "NvPresent verification failed"
            };
            foreach (string pat in explicitFailures)
            {
                if (line.IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }

            return Regex.IsMatch(line,
                @"\b(fail(?:ed|ure)?|missing|refused|rejected|not found|invalid|corrupt|unable|unavailable)\b|did not activate|(?:\berror\b(?!\s*=\s*0x?0+\b))",
                RegexOptions.IgnoreCase);
        }

        public static bool IsDriverProfileMismatchLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            if (IsNonSmDiagnosticLine(line)) return false;
            if (line.IndexOf("Matched driver profile", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (line.IndexOf("driver-not-inspected", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (line.IndexOf("driver profile", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return line.IndexOf("not supported", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       line.IndexOf("unsupported", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       line.IndexOf("mismatch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       line.IndexOf("reject", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       line.IndexOf("unrecognized", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       line.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return false;
        }

        public static bool IsHookFailureLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            if (IsNonSmDiagnosticLine(line)) return false;
            // XeFG 功能的 DXGI 阻塞日志不代表 Smooth Motion 失效
            if (line.IndexOf("xefg-blocked-by-dxgi-hook", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return line.IndexOf("blocked-by-dxgi-hook", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("nvapi-hook-failed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("nvapi_QueryInterface could not be hooked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("Move DLSSG-SM86", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("system-dxgi-hook-install-failed", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsExplicitCudaFailureLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            if (IsNonSmDiagnosticLine(line)) return false;
            string[] pats = new string[] {
                "CUDA fatbin rewrite failed",
                "CUDA dispatch resolver failed",
                "Refused malformed or unreadable CUDA fatbin",
                "Refused FP8 or invalid CUDA fatbin",
                "CUDA load slot is not trusted executable driver code",
                "CUDA load slot changed during installation"
            };
            foreach (string p in pats)
            {
                if (line.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public static EncoreRuntimeSnapshot ParseEncoreRuntimeSnapshot(string clientDir)
        {
            EncoreRuntimeSnapshot snap = new EncoreRuntimeSnapshot();
            if (string.IsNullOrEmpty(clientDir) || !Directory.Exists(clientDir)) return snap;

            string logsDir = Path.Combine(clientDir, "rtx-encore-logs");
            string statusPath = Path.Combine(logsDir, "rtx-encore-status.json");
            string logPath = Path.Combine(logsDir, "rtx-encore.log");

            if (File.Exists(statusPath))
            {
                snap.StatusExists = true;
                try { snap.StatusLastWriteUtc = File.GetLastWriteTimeUtc(statusPath); } catch { }
                try
                {
                    string json;
                    using (FileStream fs = new FileStream(statusPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                    {
                        json = sr.ReadToEnd();
                    }

                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> root = ser.Deserialize<Dictionary<string, object>>(json);
                    if (root != null)
                    {
                        if (root.ContainsKey("updatedAt") && root["updatedAt"] != null)
                        {
                            snap.UpdatedAtRaw = root["updatedAt"].ToString();
                            DateTime dtUtc;
                            if (DateTime.TryParse(snap.UpdatedAtRaw, CultureInfo.InvariantCulture,
                                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dtUtc))
                            {
                                snap.UpdatedAtLocal = dtUtc.ToLocalTime().ToString("MM-dd HH:mm");
                            }
                        }
                        if (string.IsNullOrEmpty(snap.UpdatedAtLocal) && snap.StatusLastWriteUtc > DateTime.MinValue)
                        {
                            snap.UpdatedAtLocal = snap.StatusLastWriteUtc.ToLocalTime().ToString("MM-dd HH:mm");
                        }

                        if (root.ContainsKey("process"))
                        {
                            Dictionary<string, object> proc = root["process"] as Dictionary<string, object>;
                            if (proc != null && proc.ContainsKey("executable") && proc["executable"] != null)
                            {
                                snap.Executable = proc["executable"].ToString();
                            }
                        }

                        if (root.ContainsKey("smoothMotion"))
                        {
                            Dictionary<string, object> sm = root["smoothMotion"] as Dictionary<string, object>;
                            if (sm != null)
                            {
                                if (sm.ContainsKey("state") && sm["state"] != null)
                                    snap.State = sm["state"].ToString().Trim().ToLowerInvariant();
                                if (sm.ContainsKey("driverProfile") && sm["driverProfile"] != null)
                                    snap.DriverProfile = sm["driverProfile"].ToString().Trim();
                            }
                        }

                        if (root.ContainsKey("errors") && root["errors"] != null)
                        {
                            IList errList = root["errors"] as IList;
                            if (errList != null)
                            {
                                foreach (object item in errList)
                                {
                                    if (item == null) continue;
                                    string es = item.ToString().Trim();
                                    if (!string.IsNullOrEmpty(es)) snap.Errors.Add(es);
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            if (File.Exists(logPath))
            {
                snap.LogExists = true;
                try { snap.LogLastWriteUtc = File.GetLastWriteTimeUtc(logPath); } catch { }
                try
                {
                    const int MAX_TAIL_BYTES = 256 * 1024;
                    string tailText;
                    using (FileStream fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        if (fs.Length > MAX_TAIL_BYTES)
                        {
                            fs.Seek(fs.Length - MAX_TAIL_BYTES, SeekOrigin.Begin);
                        }
                        using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
                        {
                            tailText = sr.ReadToEnd();
                        }
                    }

                    string[] lines = tailText.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    bool sawCudaSummaryLine = false;
                    foreach (string rawLine in lines)
                    {
                        string line = rawLine.Trim();
                        if (string.IsNullOrEmpty(line)) continue;

                        if (line.IndexOf("ENCORE_MENU renderer-imports result=armed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("Native multiplier overlay hooks installed: 1", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            snap.EncoreMenuArmed = true;
                        }

                        // 跳过模块清点、普通 LoadLibrary 追踪及其他无关子系统日志
                        bool isNonSmDiagnosticLine = IsNonSmDiagnosticLine(line);
                        if (isNonSmDiagnosticLine) continue;

                        if (IsHookFailureLine(line))
                        {
                            snap.HasHookFailure = true;
                        }

                        Match mCuda = Regex.Match(line, @"CUDA status=(-?\d+)", RegexOptions.IgnoreCase);
                        if (mCuda.Success)
                        {
                            if (mCuda.Groups[1].Value == "0")
                            {
                                snap.CudaKernelOk++;
                            }
                            else
                            {
                                snap.CudaKernelFailed++;
                                snap.HasCudaFailure = true;
                            }
                        }
                        else if (IsExplicitCudaFailureLine(line))
                        {
                            snap.HasCudaFailure = true;
                        }

                        if (IsNvPresentFailureLine(line))
                        {
                            snap.HasNvPresentFailure = true;
                        }

                        if (IsDriverProfileMismatchLine(line))
                        {
                            snap.HasDriverProfileMismatch = true;
                        }

                        bool isKey =
                            line.IndexOf("RTX Encore v", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("[SM startup]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("GPU architecture:", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("[SM86]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("[SM75]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("NvPresent", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("ENCORE_MENU renderer-imports", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("blocked-by-dxgi-hook", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("nvapi-hook-failed", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (isKey)
                        {
                            if (mCuda.Success)
                            {
                                if (mCuda.Groups[1].Value != "0" && snap.KeyLines.Count < 15)
                                {
                                    snap.KeyLines.Add(line);
                                }
                                else if (!sawCudaSummaryLine)
                                {
                                    sawCudaSummaryLine = true;
                                }
                                continue;
                            }
                            if (snap.KeyLines.Count < 14 && !snap.KeyLines.Contains(line))
                            {
                                snap.KeyLines.Add(line);
                            }
                        }
                    }

                    if ((snap.CudaKernelOk > 0 || snap.CudaKernelFailed > 0) && snap.KeyLines.Count < 15)
                    {
                        snap.KeyLines.Add(string.Format("[Summary] CUDAKernels: {0} ok, {1} failed",
                            snap.CudaKernelOk, snap.CudaKernelFailed));
                    }
                }
                catch { }
            }

            return snap;
        }
    }

    // ==========================================
    // 统一日志与环境自检引擎（UI 外显与诊断包同源）
    // ==========================================
    public static class DiagnosticEngine
    {
        private static void AddUniqueFinding(
            List<DiagnosticFinding> list,
            string severity,
            string code,
            string message,
            string actionLabel,
            string actionKind)
        {
            foreach (DiagnosticFinding existing in list)
            {
                if (existing.Code == code) return;
            }
            DiagnosticFinding f = new DiagnosticFinding();
            f.Severity = severity;
            f.Code = code;
            f.Message = message;
            f.ActionLabel = actionLabel ?? "";
            f.ActionKind = actionKind ?? "";
            list.Add(f);
        }

        private static bool HasFindingCode(List<DiagnosticFinding> list, string code)
        {
            foreach (DiagnosticFinding existing in list)
            {
                if (existing.Code == code) return true;
            }
            return false;
        }

        private static int SeverityRank(string severity)
        {
            if (severity == "error") return 0;
            if (severity == "warn") return 1;
            return 2;
        }

        public static List<DiagnosticFinding> Evaluate(DiagnosticContext ctx)
        {
            List<DiagnosticFinding> raw = new List<DiagnosticFinding>();
            if (ctx == null) return raw;

            EncoreRuntimeSnapshot rt = ctx.Runtime;
            bool proxyNotLoaded = ctx.WinmmExists && ctx.WowRunning && ctx.WowRunningSeconds >= 30.0 && ctx.ProxyLogStaleOrMissing;
            bool isSessionActive = ctx.WinmmExists && !proxyNotLoaded && rt != null && rt.StatusExists && rt.State == "active";

            // 1. 硬件 / 32位 / 驱动精确白名单硬拦截
            if (!ctx.CanDeploy)
            {
                if (ctx.BlockCode == "x86" || ctx.BlockCode == "unsupported_gpu")
                {
                    AddUniqueFinding(raw, "error", "hard_block_" + ctx.BlockCode,
                        "硬拦截：" + (ctx.BlockMessage ?? ctx.BlockTitle), "", "");
                }
                else if (ctx.BlockCode == "rtx40_50_native")
                {
                    AddUniqueFinding(raw, "info", "rtx40_50_native",
                        ctx.BlockMessage ?? "请直接在 NVIDIA App 中开启 Smooth Motion。", "", "");
                }
                else if (ctx.BlockCode == "unsupported_driver")
                {
                    string compactMsg = (ctx.BlockMessage ?? "").Replace("\n\n", " ").Replace("\n", " ");
                    AddUniqueFinding(raw, "warn", "unsupported_driver",
                        "硬拦截：" + compactMsg, "打开 NVIDIA 驱动官网", "open_nv_drivers");
                }
                else
                {
                    string compactMsg = (ctx.BlockMessage ?? ctx.BlockTitle ?? "").Replace("\n\n", " ").Replace("\n", " ");
                    AddUniqueFinding(raw, "warn", "hard_block_" + (ctx.BlockCode ?? "unknown"),
                        "硬拦截：" + compactMsg, "", "");
                }
            }

            // 2. 受保护目录写入权限检测
            if (!ctx.IsAdmin && !ctx.ClientDirWritable)
            {
                AddUniqueFinding(raw, "warn", "no_write_permission",
                    "当前魔兽目录缺少写入权限（常见于 Program Files 或受系统保护路径），部署或修改配置将失败。",
                    "以管理员重启", "relaunch_admin");
            }

            // 3. Windows HAGS 硬件加速 GPU 调度（已确认 active 时 UI 不误报，诊断包保留参考记录）
            if (ctx.CanDeploy)
            {
                if (ctx.HagsState == "unsupported_os")
                {
                    AddUniqueFinding(raw, "error", "hags_unsupported_os", ctx.HagsGuidance, "", "");
                }
                else if (ctx.HagsState == "disabled" || ctx.HagsState == "default_off_win10")
                {
                    if (!isSessionActive)
                    {
                        AddUniqueFinding(raw, "warn", "hags_disabled", ctx.HagsGuidance, "打开显示卡设置", "open_hags");
                    }
                    else if (ctx.ForDiagnosticExport)
                    {
                        AddUniqueFinding(raw, "info", "hags_registry_note_active",
                            "参考：Smooth Motion 当前已激活（active），但注册表 HwSchMode 状态为 " + ctx.HagsState + "（可能受读取权限或系统默认策略影响）。",
                            "", "");
                    }
                }
            }

            // 4. 战网 -d3d11 启动参数（若 RTX 30 已主动同步为 DX11 模式，或运行态已 active，则 UI 不误报）
            if (!string.IsNullOrEmpty(ctx.BnetD3d11Arg))
            {
                bool intentionalDx11 = (ctx.GpuClass != "rtx20") &&
                    "d3d11".Equals(ctx.JsoncSmoothMotionApi, StringComparison.OrdinalIgnoreCase);
                if (!intentionalDx11)
                {
                    if (!isSessionActive)
                    {
                        AddUniqueFinding(raw, "warn", "bnet_d3d11_arg",
                            "检测到战网启动参数包含 " + ctx.BnetD3d11Arg + "，会强制覆盖 DX12 设置导致补帧失效。请到战网「游戏设置 → 额外命令行参数」删除后重启游戏。",
                            "", "");
                    }
                    else if (ctx.ForDiagnosticExport)
                    {
                        AddUniqueFinding(raw, "info", "bnet_d3d11_note_active",
                            "参考：检测到战网配置含 " + ctx.BnetD3d11Arg + "，但当前 Smooth Motion 已激活（active）。",
                            "", "");
                    }
                }
            }

            // 5. 同目录进程运行满 30 秒且 log 与 status.json 均未更新（注入被拦截）
            if (proxyNotLoaded)
            {
                AddUniqueFinding(raw, "error", "proxy_not_loaded",
                    "检测到魔兽已在运行但 winmm.dll 未产生本次运行日志：补丁未被游戏加载（常见原因：杀毒软件拦截，或曾对 Wow.exe 设置系统兼容模式/以管理员身份运行游戏）。",
                    "", "");
            }

            // 6. Config.wtf 与 rtx-encore.jsonc 图形接口状态
            if (ctx.ApiSeverity == "error" || (ctx.ApiSeverity == "warn" && ctx.WinmmExists))
            {
                bool canFix = ctx.CanDeploy;
                AddUniqueFinding(raw, ctx.ApiSeverity == "error" ? "error" : "warn", "api_mismatch",
                    (ctx.ApiEvalText ?? "图形接口需同步") + (canFix ? "。点击右侧「修复接口并启用」可同步处理。" : ""),
                    canFix ? "修复接口并启用" : "",
                    canFix ? "fix_api" : "");
            }

            // 7. 冲突 DLL / 重复代理副本（已确认 active 说明当前可共存，UI 不打扰，诊断包留档）
            if (ctx.ConflictFiles != null && ctx.ConflictFiles.Count > 0)
            {
                if (!isSessionActive)
                {
                    AddUniqueFinding(raw, "warn", "conflict_dlls",
                        "检测到魔兽目录存在可能冲突的第三方 DLL：" + string.Join("、", ctx.ConflictFiles.ToArray()) + "。如补帧未生效，建议先备份移出后重启游戏。",
                        "", "");
                }
                else if (ctx.ForDiagnosticExport)
                {
                    AddUniqueFinding(raw, "info", "conflict_dlls_coexisting",
                        "参考：目录存在第三方 DLL（" + string.Join("、", ctx.ConflictFiles.ToArray()) + "），当前会话已正常激活共存。",
                        "", "");
                }
            }

            // 8. RTX Encore 运行日志与状态文件解析（以 active 为权威，避免对健康会话和已修复旧日志误报）
            if (ctx.WinmmExists && rt != null)
            {
                if (rt.Errors != null && rt.Errors.Count > 0)
                {
                    if (!isSessionActive)
                    {
                        AddUniqueFinding(raw, "error", "encore_runtime_errors",
                            "rtx-encore-status.json 报告运行错误：" + string.Join("；", rt.Errors.ToArray()),
                            "", "");
                    }
                    else if (ctx.ForDiagnosticExport)
                    {
                        AddUniqueFinding(raw, "info", "encore_nonfatal_errors_active",
                            "参考：Smooth Motion 已激活（active），但 status.json 含其他组件记录：" + string.Join("；", rt.Errors.ToArray()),
                            "", "");
                    }
                }

                if (rt.HasHookFailure)
                {
                    if (!isSessionActive)
                    {
                        AddUniqueFinding(raw, "error", "encore_hook_failure",
                            "rtx-encore.log 检测到 DXGI / NVAPI 挂钩失败或阻塞（blocked-by-dxgi-hook / nvapi-hook-failed），请排查 ReShade 伴生插件、微星小飞机统计/Overwolf 等叠加层或目录冲突 DLL。",
                            "", "");
                    }
                    else if (ctx.ForDiagnosticExport)
                    {
                        AddUniqueFinding(raw, "info", "encore_hook_note_active",
                            "参考：rtx-encore.log 含挂钩告警特征，但 Smooth Motion 已激活（active）。",
                            "", "");
                    }
                }

                if (rt.HasCudaFailure)
                {
                    string cudaMsg = rt.CudaKernelFailed > 0
                        ? string.Format("rtx-encore.log 检测到 Smooth Motion CUDA 内核加载失败（{0} 失败 / {1} 成功），请尝试干净重装推荐版本显卡驱动。",
                            rt.CudaKernelFailed, rt.CudaKernelOk)
                        : "rtx-encore.log 检测到 Smooth Motion CUDA 初始化异常（如 fatbin 重写失败或调度解析失败），请尝试干净重装推荐版本显卡驱动。";
                    AddUniqueFinding(raw, isSessionActive ? "warn" : "error", "encore_cuda_failure",
                        cudaMsg, "", "");
                }

                if (rt.HasNvPresentFailure)
                {
                    if (!isSessionActive)
                    {
                        AddUniqueFinding(raw, "warn", "encore_nvpresent_failure",
                            "rtx-encore.log 检测到 NvPresent 驱动模块校验或加载异常，建议核对精确驱动白名单或以清洁安装重装驱动。",
                            "打开 NVIDIA 驱动官网", "open_nv_drivers");
                    }
                    else if (ctx.ForDiagnosticExport)
                    {
                        AddUniqueFinding(raw, "info", "encore_nvpresent_note_active",
                            "参考：rtx-encore.log 含 NvPresent 异常字样，但 Smooth Motion 已激活（active）。",
                            "", "");
                    }
                }

                if (rt.State == "wrong-api")
                {
                    if (ctx.ApiSeverity == "ok")
                    {
                        AddUniqueFinding(raw, "info", "session_stale_fixed_api",
                            "上次运行因图形接口不匹配（wrong-api）未生效；当前配置已对齐，重新进入游戏后将自动刷新运行状态。",
                            "", "");
                    }
                    else
                    {
                        AddUniqueFinding(raw, "error", "session_wrong_api",
                            "上次运行状态为 wrong-api：游戏实际启动的图形接口与 Smooth Motion 配置不一致，请确认游戏内为 DirectX 12 并重启游戏。",
                            ctx.CanDeploy ? "修复接口并启用" : "", ctx.CanDeploy ? "fix_api" : "");
                    }
                }
                else if (!isSessionActive && (rt.State == "driver-not-inspected" || rt.HasDriverProfileMismatch))
                {
                    bool driverAlreadyChangedToSupported =
                        ctx.DriverSupported &&
                        !string.IsNullOrEmpty(ctx.DriverShortVer) &&
                        (string.IsNullOrEmpty(rt.DriverProfile) ||
                         !ctx.DriverShortVer.Equals(rt.DriverProfile, StringComparison.OrdinalIgnoreCase));

                    if (driverAlreadyChangedToSupported)
                    {
                        AddUniqueFinding(raw, "info", "session_stale_driver_upgraded",
                            "上次运行驱动未通过校验，但当前已检测到白名单驱动 " + ctx.DriverShortVer + "；重新进入游戏后将自动刷新运行状态。",
                            "", "");
                    }
                    else
                    {
                        AddUniqueFinding(raw, "error", "session_driver_rejected",
                            "上次运行驱动未通过 RTX Encore 签名校验（driver-not-inspected），请检查驱动是否为完整版官方白名单版本（推荐 621.47）。",
                            "打开 NVIDIA 驱动官网", "open_nv_drivers");
                    }
                }
                else if (rt.State == "waiting" || rt.State == "off")
                {
                    int waitingSpecificCount = 0;

                    if (ctx.HasIntegratedGpu && (CompatibilityEngine.IsAdapterPointingToIntegratedGpu(ctx.GxAdapter) || !ctx.IsHighPerfPref))
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_igpu",
                            "上次运行卡在 " + rt.State + "：检测到核显与独显共存且未锁定高性能显卡，请先绑定高性能独显并在游戏内确认图形卡选为 NVIDIA RTX，再重启游戏。",
                            "绑定高性能独显", "bind_high_perf_gpu");
                        waitingSpecificCount++;
                    }
                    if (!ctx.IsLikelyLaptop && ctx.PrimaryDisplay != null && ctx.PrimaryDisplay.IsIntegratedGpu)
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_desktop_primary_igpu",
                            "上次运行卡在 " + rt.State + "：检测到台式机主显示器当前接在核显接口（" + ctx.PrimaryDisplay.AdapterName + "），可能导致独显未接管渲染；建议将主屏视频线直接插到 RTX 显卡口或先绑定高性能独显。",
                            "绑定高性能独显", "bind_high_perf_gpu");
                        waitingSpecificCount++;
                    }
                    if (CompatibilityEngine.IsExplicitNonIntegratedGxAdapter(ctx.GxAdapter))
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_locked_adapter",
                            "上次运行卡在 " + rt.State + "：检测到当前客户端 Config.wtf 手动锁定了图形卡（" + ctx.GxAdapter + "）。若游戏内存在同名重复显卡条目或多屏枚举差异，手动指定可能导致补帧无法激活，建议改为「自动检测」后重启游戏。",
                            "改为自动检测", "reset_gxadapter_auto");
                        waitingSpecificCount++;
                    }
                    if (ctx.DriverSupported && CompatibilityEngine.IsLegacySupportedDriver(ctx.GpuClass, ctx.DriverShortVer))
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_legacy_driver",
                            "上次运行卡在 " + rt.State + "：当前驱动 " + ctx.DriverShortVer + " 为较早的白名单版本，部分机型/笔记本环境下可能存在兼容差异，建议升级至推荐驱动 621.47 并重启电脑后重试。",
                            "打开 NVIDIA 驱动官网", "open_nv_drivers");
                        waitingSpecificCount++;
                    }
                    if (ctx.OverlayProcesses != null && ctx.OverlayProcesses.Count > 0)
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_overlays",
                            "上次运行卡在 " + rt.State + "：检测到后台叠加层（" + string.Join("、", ctx.OverlayProcesses.ToArray()) + "），建议临时关闭后重启游戏；如刚开启硬件加速 GPU 调度，请先重启电脑。",
                            "", "");
                        waitingSpecificCount++;
                    }
                    if (ctx.HagsState == "default_os")
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_hags_default",
                            "上次运行卡在 " + rt.State + "：请确认 Windows「硬件加速 GPU 调度/计划」已开启并重启过电脑，且已进入角色 3D 画面。",
                            "打开显示卡设置", "open_hags");
                        waitingSpecificCount++;
                    }

                    if (waitingSpecificCount == 0)
                    {
                        AddUniqueFinding(raw, "warn", "session_waiting_generic",
                            "上次运行卡在 " + rt.State + "：如刚开启「硬件加速 GPU 调度/计划」请先重启电脑；确认进到角色 3D 画面且游戏内为 DirectX 12 + NVIDIA 独显。",
                            "打开显示卡设置", "open_hags");
                    }
                }
                else if (!string.IsNullOrEmpty(rt.State) && !isSessionActive)
                {
                    AddUniqueFinding(raw, "warn", "session_state_unknown",
                        "上次运行返回未识别状态（" + rt.State + "）：补帧可能未正常激活，建议导出诊断包查看 rtx-encore.log 进一步排查。",
                        "", "");
                }
            }

            // 9. Config.wtf GxAdapter 明确指向核显（未激活时提示）
            if (!isSessionActive &&
                ctx.HasIntegratedGpu &&
                CompatibilityEngine.IsAdapterPointingToIntegratedGpu(ctx.GxAdapter) &&
                !HasFindingCode(raw, "session_waiting_igpu"))
            {
                AddUniqueFinding(raw, "warn", "gxadapter_igpu",
                    "检测到 Config.wtf 当前图形卡指向核显（" + ctx.GxAdapter + "），会导致 Smooth Motion 无法启动，建议绑定高性能独显。",
                    "绑定高性能独显", "bind_high_perf_gpu");
            }

            // 10. 台式机主屏接在核显输出口（已确认 active 时 UI 不打扰，诊断包仍保留供延迟排查）
            if (!ctx.IsLikelyLaptop &&
                ctx.PrimaryDisplay != null &&
                ctx.PrimaryDisplay.IsIntegratedGpu &&
                !HasFindingCode(raw, "session_waiting_desktop_primary_igpu") &&
                (!isSessionActive || ctx.ForDiagnosticExport))
            {
                AddUniqueFinding(raw, "info", "desktop_primary_on_igpu",
                    "提示：检测到台式机主显示器（" + ctx.PrimaryDisplay.DeviceName + "）接在核显（" + ctx.PrimaryDisplay.AdapterName + "）上，会多一跳跨卡输出延迟；若非刻意核显带屏省电，建议将主屏视频线改插回 RTX 显卡接口。",
                    "", "");
            }

            // 11. 旧配置遗留 disableInGameMenu: false
            if (ctx.WinmmExists &&
                "false".Equals(ctx.JsoncDisableInGameMenu, StringComparison.OrdinalIgnoreCase))
            {
                AddUniqueFinding(raw, "info", "stale_ingame_menu",
                    "检测到 rtx-encore.jsonc 中游戏内菜单挂钩仍为开启状态（disableInGameMenu=false，旧配置遗留），在魔兽内无效且会增加冗余 Hook。",
                    "关闭冗余挂钩", "disable_menu_hook");
            }

            // 12. RTX 20 实验性支持提示（已激活时 UI 保持全绿简洁，未激活与诊断包仍显示说明）
            if (ctx.CanDeploy && ctx.GpuClass == "rtx20" && (!isSessionActive || ctx.ForDiagnosticExport))
            {
                AddUniqueFinding(raw, "info", "rtx20_experimental",
                    "RTX 20（Turing）为实验性支持：仅支持 DirectX 12（不支持 DX11），要求驱动 621.47 / 621.40 / 621.35 / 621.24 / 621.14 / 621.01。",
                    "", "");
            }

            // 稳定按严重度排序: error(0) -> warn(1) -> info(2)
            List<DiagnosticFinding> sorted = new List<DiagnosticFinding>();
            for (int rank = 0; rank <= 2; rank++)
            {
                foreach (DiagnosticFinding item in raw)
                {
                    if (SeverityRank(item.Severity) == rank)
                    {
                        sorted.Add(item);
                    }
                }
            }
            return sorted;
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
                    sb.AppendLine("Windows: " + DiagnosticExporter.ReadWindowsVersionSummary() + " | Is64BitProcess: " + Environment.Is64BitProcess);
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

        public static string RedactUserProfilePath(string text)
        {
            string userProfile = "";
            try { userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } catch { }
            return RedactUserProfilePath(text, userProfile);
        }

        public static string RedactUserProfilePath(string text, string userProfilePath)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (string.IsNullOrEmpty(userProfilePath)) return text;

            string clean = userProfilePath.Trim().TrimEnd('\\', '/');
            if (clean.Length < 4) return text;

            string res = text;
            string fwd = clean.Replace('\\', '/');
            string dbl = clean.Replace("\\", "\\\\");

            res = Regex.Replace(res, Regex.Escape(dbl), "%USERPROFILE%", RegexOptions.IgnoreCase);
            res = Regex.Replace(res, Regex.Escape(clean), "%USERPROFILE%", RegexOptions.IgnoreCase);
            res = Regex.Replace(res, Regex.Escape(fwd), "%USERPROFILE%", RegexOptions.IgnoreCase);
            return res;
        }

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
            string unusedSummary;
            return ExportBundle(
                outputZipPath, wowRootDir, clientDir, exeName, gpuClass, driverShortVer,
                driverSupported, expectedWinmmSha256, encoreVersion, branchDirs, out unusedSummary);
        }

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
            List<string> branchDirs,
            out string exportedSummaryText)
        {
            exportedSummaryText = "";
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
                    exportedSummaryText = summary;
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
                string[] allFiles = Directory.GetFiles(currentDir);
                List<string> normalFiles = new List<string>();
                List<string> crashFiles = new List<string>();

                foreach (string filePath in allFiles)
                {
                    if (filePath.EndsWith(".crash.log", StringComparison.OrdinalIgnoreCase))
                    {
                        crashFiles.Add(filePath);
                    }
                    else
                    {
                        normalFiles.Add(filePath);
                    }
                }

                normalFiles.Sort(StringComparer.OrdinalIgnoreCase);
                foreach (string filePath in normalFiles)
                {
                    string rel = filePath.Substring(baseDir.Length).TrimStart('\\', '/').Replace('\\', '/');
                    string entryName = archivePrefix + "/" + rel;
                    AddFileEntrySafe(zip, filePath, entryName, notes, 5 * 1024 * 1024, 512 * 1024);
                }

                if (crashFiles.Count > 0)
                {
                    crashFiles.Sort(delegate(string a, string b)
                    {
                        DateTime ta = DateTime.MinValue;
                        DateTime tb = DateTime.MinValue;
                        try { ta = File.GetLastWriteTimeUtc(a); } catch { }
                        try { tb = File.GetLastWriteTimeUtc(b); } catch { }
                        return tb.CompareTo(ta);
                    });

                    string latestCrash = crashFiles[0];
                    string relLatest = latestCrash.Substring(baseDir.Length).TrimStart('\\', '/').Replace('\\', '/');
                    AddFileEntrySafe(zip, latestCrash, archivePrefix + "/" + relLatest, notes, 512 * 1024, 512 * 1024);
                    notes.Add(string.Format(
                        "Note: rtx-encore-*.crash.log is a benign First-Chance Exception observer log (not proof of a crash); kept latest 1 of {0} file(s).",
                        crashFiles.Count));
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
            string sanitized = RedactUserProfilePath(text ?? "");
            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using (Stream es = entry.Open())
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(sanitized);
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
                        if (isTextLike)
                        {
                            string rawText;
                            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
                            {
                                rawText = sr.ReadToEnd();
                            }
                            AddTextEntry(zip, entryName, rawText);
                        }
                        else
                        {
                            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                            using (Stream es = entry.Open())
                            {
                                fs.CopyTo(es);
                            }
                        }
                        notes.Add(string.Format("Included: {0} ({1} B)", entryName, len));
                    }
                    else if (isTextLike)
                    {
                        long startPos = Math.Max(0, len - tailBytesIfLarge);
                        fs.Seek(startPos, SeekOrigin.Begin);
                        string tailText;
                        using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
                        {
                            tailText = sr.ReadToEnd();
                        }
                        string header = string.Format(
                            "=== TRUNCATED: original size {0} B exceeds limit {1} B; showing last {2} B ==={3}",
                            len, maxFullBytes, len - startPos, Environment.NewLine);
                        AddTextEntry(zip, entryName, header + tailText);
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

        public static string ReadWindowsVersionSummary()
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

        public static bool IsRunningAsAdmin()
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
            string unusedMenu, unusedPerf;
            CompatibilityEngine.ReadJsoncAllFields(jsoncPath, out smEnabled, out smApi, out unusedMenu, out unusedPerf);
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
            bool isAdmin = IsRunningAsAdmin();

            sb.AppendLine("============================================================");
            sb.AppendLine("WoW Smooth Motion 诊断包摘要 (00_summary.txt)");
            sb.AppendLine("============================================================");
            sb.AppendLine();

            sb.AppendLine("[Meta]");
            sb.AppendLine(string.Format("ExportTimeLocal: {0:yyyy-MM-dd HH:mm:ss zzz}", DateTime.Now));
            sb.AppendLine(string.Format("ExportTimeUtc: {0:yyyy-MM-dd HH:mm:ss}Z", DateTime.UtcNow));
            sb.AppendLine("ManagerTarget: v6.2.2 Single-File | " + (encoreVersion ?? ""));
            sb.AppendLine("ManagerExePath: " + exeLoc);
            sb.AppendLine("IsAdministrator: " + isAdmin);
            sb.AppendLine();

            sb.AppendLine("[OS & Runtime]");
            sb.AppendLine("Windows: " + ReadWindowsVersionSummary());
            sb.AppendLine("Is64BitOS: " + Environment.Is64BitOperatingSystem + " | Is64BitProcess: " + Environment.Is64BitProcess);
            sb.AppendLine("DotNet: " + ReadDotNetRelease());
            DateTime wowStartUtc;
            bool wowMatchesClient;
            string runningWowSummary;
            bool wowRunning = CompatibilityEngine.GetRunningWowProcessInfo(
                clientDir, exeName, out wowStartUtc, out wowMatchesClient, out runningWowSummary);
            sb.AppendLine("RunningWoWProcesses: " + (wowRunning ? runningWowSummary : "(none)"));
            sb.AppendLine();

            sb.AppendLine("[GPU & Drivers]");
            sb.AppendLine(string.Format("DetectedSummary: gpuClass={0}, driverShortVer={1}, inExactAllowlist={2}, supportsDx11={3}",
                gpuClass ?? "", driverShortVer ?? "", driverSupported, CompatibilityEngine.SupportsDx11SmoothMotion(gpuClass)));
            bool hasIntegratedGpu = false;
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
                    if (CompatibilityEngine.LooksLikeRealIntegratedGpu(name)) hasIntegratedGpu = true;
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
            string jsoncEnabled, jsoncApi, jsoncDisableMenu, jsoncLogPerf;
            CompatibilityEngine.ReadJsoncAllFields(jsoncFile, out jsoncEnabled, out jsoncApi, out jsoncDisableMenu, out jsoncLogPerf);
            bool proxyExists = !string.IsNullOrEmpty(clientDir) && File.Exists(Path.Combine(clientDir, "winmm.dll"));
            string apiSeverity;
            string apiEval = CompatibilityEngine.EvaluateApiStatus(gpuClass, gameGxApi, jsoncApi, proxyExists, out apiSeverity);

            sb.AppendLine("ClientExeArch: " + exeArch);
            sb.AppendLine("DeployEligibility: " + canDeploy + " (code=" + blockCode + ")");
            sb.AppendLine("GameGxApi: " + gameGxApi);
            sb.AppendLine("JsoncSmoothMotionEnabled: " + jsoncEnabled);
            sb.AppendLine("JsoncSmoothMotionApi: " + (string.IsNullOrEmpty(jsoncApi) ? "(missing)" : jsoncApi));
            sb.AppendLine("JsoncDisableInGameMenu: " + (string.IsNullOrEmpty(jsoncDisableMenu) ? "(missing)" : jsoncDisableMenu));
            sb.AppendLine("JsoncLogPerformance: " + (string.IsNullOrEmpty(jsoncLogPerf) ? "(missing)" : jsoncLogPerf));
            sb.AppendLine("ApiEvaluation: [" + apiSeverity + "] " + apiEval);
            sb.AppendLine();

            sb.AppendLine("[Environment Preflight (v6.2)]");
            int winBuild = CompatibilityEngine.GetWindowsBuildNumber();
            int hagsRaw = CompatibilityEngine.ReadHagsRegistryValue();
            string hagsSev, hagsGuide;
            string hagsEval = CompatibilityEngine.EvaluateHagsStatus(winBuild, hagsRaw, out hagsSev, out hagsGuide);
            bool isLikelyLaptop = CompatibilityEngine.IsLikelyLaptop();
            bool clientWritable = CompatibilityEngine.CanWriteToDirectory(clientDir);
            string bnetKey = CompatibilityEngine.MapClientDirToBnetGameKey(clientDir);
            string bnetD3d11 = CompatibilityEngine.DetectBattleNetD3d11Arg(clientDir, null);
            string wtfAdapter = CompatibilityEngine.ParseConfigWtfGxAdapter(wtfPath);
            string gpuPref = CompatibilityEngine.ReadWindowsGpuPreference(fullExePath);
            bool isHighPerfPref = CompatibilityEngine.IsHighPerfGpuPreference(gpuPref);
            List<string> overlayProcs = CompatibilityEngine.DetectRunningOverlayProcesses();
            List<DisplayOutputInfo> displays = CompatibilityEngine.EnumerateActiveDisplays();
            DisplayOutputInfo primaryDisplay = CompatibilityEngine.GetPrimaryDisplay(displays);

            sb.AppendLine("WindowsBuildNumber: " + (winBuild > 0 ? winBuild.ToString() : "(unknown)"));
            sb.AppendLine(string.Format("HagsStatus: {0} (HwSchMode={1})", hagsEval, hagsRaw));
            sb.AppendLine("HasIntegratedGpu: " + hasIntegratedGpu);
            sb.AppendLine("IsLikelyLaptop: " + isLikelyLaptop);
            sb.AppendLine("ClientDirWritable: " + clientWritable);
            sb.AppendLine("BattleNetBranchKey: " + (string.IsNullOrEmpty(bnetKey) ? "(unmapped)" : bnetKey));
            sb.AppendLine("BattleNetD3d11Arg: " + (string.IsNullOrEmpty(bnetD3d11) ? "(none)" : bnetD3d11));
            sb.AppendLine("ConfigWtfGxAdapter: " + (string.IsNullOrEmpty(wtfAdapter) ? "(auto/unset)" : wtfAdapter));
            sb.AppendLine("WindowsGpuPreference: " + (string.IsNullOrEmpty(gpuPref) ? "(unset)" : gpuPref));
            sb.AppendLine("RunningOverlayProcesses: " + (overlayProcs.Count > 0 ? string.Join(", ", overlayProcs.ToArray()) : "(none)"));
            sb.AppendLine("ActiveDisplaysCount: " + displays.Count);
            for (int i = 0; i < displays.Count; i++)
            {
                DisplayOutputInfo d = displays[i];
                string modeStr = (d.Width > 0 && d.Height > 0)
                    ? string.Format("{0}x{1}@{2}Hz", d.Width, d.Height, d.RefreshHz)
                    : "(unknown mode)";
                sb.AppendLine(string.Format("Display#{0}: {1}{2}: {3} -> {4} (flags=0x{5:X}, iGPU={6})",
                    i + 1, d.DeviceName, d.IsPrimary ? " [PRIMARY]" : "", modeStr, d.AdapterName, d.StateFlags, d.IsIntegratedGpu));
            }
            sb.AppendLine();

            EncoreRuntimeSnapshot runtime = CompatibilityEngine.ParseEncoreRuntimeSnapshot(clientDir);
            sb.AppendLine("[Last Session & Encore Core Extract]");
            sb.AppendLine("StatusJsonExists: " + runtime.StatusExists);
            sb.AppendLine("StatusJsonState: " + (string.IsNullOrEmpty(runtime.State) ? "(none)" : runtime.State));
            sb.AppendLine("StatusJsonDriverProfile: " + (string.IsNullOrEmpty(runtime.DriverProfile) ? "(none)" : runtime.DriverProfile));
            sb.AppendLine("StatusJsonUpdatedAtLocal: " + (string.IsNullOrEmpty(runtime.UpdatedAtLocal) ? "(none)" : runtime.UpdatedAtLocal));
            sb.AppendLine("StatusJsonErrors: " + (runtime.Errors.Count > 0 ? string.Join("; ", runtime.Errors.ToArray()) : "(none)"));
            sb.AppendLine("EncoreLogExists: " + runtime.LogExists);
            sb.AppendLine("EncoreLogLastWriteLocal: " + (runtime.LogExists && runtime.LogLastWriteUtc > DateTime.MinValue
                ? runtime.LogLastWriteUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                : "(none)"));
            sb.AppendLine("EncoreLogMenuArmed: " + runtime.EncoreMenuArmed);
            sb.AppendLine(string.Format("EncoreLogCudaKernels: ok={0}, failed={1}", runtime.CudaKernelOk, runtime.CudaKernelFailed));
            if (runtime.KeyLines.Count > 0)
            {
                sb.AppendLine("EncoreLogKeyLines:");
                foreach (string kl in runtime.KeyLines)
                {
                    sb.AppendLine("  " + kl);
                }
            }
            sb.AppendLine();

            List<string> foundConflicts = (!string.IsNullOrEmpty(clientDir) && Directory.Exists(clientDir))
                ? CompatibilityEngine.ScanConflictFiles(clientDir, true)
                : new List<string>();
            List<string> conflictNamesForEval = (!string.IsNullOrEmpty(clientDir) && Directory.Exists(clientDir))
                ? CompatibilityEngine.ScanConflictFiles(clientDir, false)
                : new List<string>();

            DiagnosticContext diagCtx = new DiagnosticContext();
            diagCtx.ClientDir = clientDir;
            diagCtx.ExeName = exeName;
            diagCtx.ExeArch = exeArch;
            diagCtx.GpuClass = gpuClass;
            diagCtx.DriverShortVer = driverShortVer;
            diagCtx.DriverSupported = driverSupported;
            diagCtx.CanDeploy = canDeploy;
            diagCtx.BlockCode = blockCode;
            diagCtx.BlockTitle = blockTitle;
            diagCtx.BlockMessage = blockMsg;
            diagCtx.IsAdmin = isAdmin;
            diagCtx.ClientDirWritable = clientWritable;
            diagCtx.HasIntegratedGpu = hasIntegratedGpu;
            diagCtx.IsLikelyLaptop = isLikelyLaptop;
            diagCtx.PrimaryDisplay = primaryDisplay;
            diagCtx.HagsState = hagsEval;
            diagCtx.HagsGuidance = hagsGuide;
            diagCtx.BnetD3d11Arg = bnetD3d11;
            diagCtx.GxAdapter = wtfAdapter;
            diagCtx.IsHighPerfPref = isHighPerfPref;
            diagCtx.ApiSeverity = apiSeverity;
            diagCtx.ApiEvalText = apiEval;
            diagCtx.WinmmExists = proxyExists;
            diagCtx.JsoncSmoothMotionApi = jsoncApi;
            diagCtx.JsoncDisableInGameMenu = jsoncDisableMenu;
            diagCtx.ConflictFiles = conflictNamesForEval;
            diagCtx.OverlayProcesses = overlayProcs;
            diagCtx.WowRunning = wowRunning && wowMatchesClient;
            if (diagCtx.WowRunning && wowStartUtc > DateTime.MinValue)
            {
                diagCtx.WowRunningSeconds = (DateTime.UtcNow - wowStartUtc).TotalSeconds;
                diagCtx.ProxyLogStaleOrMissing = CompatibilityEngine.IsProxyLogStaleForRunningProcess(runtime, wowStartUtc);
            }
            diagCtx.ForDiagnosticExport = true;
            diagCtx.Runtime = runtime;

            List<DiagnosticFinding> diagFindings = DiagnosticEngine.Evaluate(diagCtx);
            sb.AppendLine("[Auto Diagnosis (Same Engine as UI)]");
            if (diagFindings.Count == 0)
            {
                sb.AppendLine("(none — all detected checks look healthy)");
            }
            else
            {
                foreach (DiagnosticFinding f in diagFindings)
                {
                    string actionSuffix = !string.IsNullOrEmpty(f.ActionLabel) ? (" | SuggestedAction=" + f.ActionLabel) : "";
                    sb.AppendLine(string.Format("[{0}] ({1}) {2}{3}", f.Severity, f.Code, f.Message, actionSuffix));
                }
            }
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

            return RedactUserProfilePath(sb.ToString());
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

        public static void ReleaseSingleInstanceMutex()
        {
            if (_appMutex != null)
            {
                try { _appMutex.ReleaseMutex(); } catch { }
                try { _appMutex.Close(); } catch { }
                _appMutex = null;
            }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            bool waitMutex = false;
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (a != null && a.Equals("--wait-mutex", StringComparison.OrdinalIgnoreCase))
                    {
                        waitMutex = true;
                        break;
                    }
                }
            }

            bool createdNew = false;
            int maxAttempts = waitMutex ? 30 : 1;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                try
                {
                    _appMutex = new Mutex(true, "Local\\Prism-WoW-RTX-SmoothMotion-Manager-V6", out createdNew);
                }
                catch (AbandonedMutexException)
                {
                    createdNew = true;
                }

                if (createdNew) break;

                if (_appMutex != null)
                {
                    try { _appMutex.Close(); } catch { }
                    _appMutex = null;
                }
                if (attempt + 1 < maxAttempts) Thread.Sleep(100);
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
                ReleaseSingleInstanceMutex();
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

        // 硬件、显示拓扑与驱动状态
        private string _gpuName = "";
        private string _gpuClass = "unknown";
        private string _driverShortVer = "";
        private bool _driverSupported = false;
        private bool _hasIntegratedGpu = false;
        private bool _isLikelyLaptop = true;
        private bool _isAdmin = false;
        private List<DisplayOutputInfo> _activeDisplays = new List<DisplayOutputInfo>();
        private DisplayOutputInfo _primaryDisplay = null;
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
        private DateTime _lastKnownLogWriteUtc = DateTime.MinValue;
        private bool _lastProxyNotLoaded = false;

        // 配置状态
        private bool _loadedSmoothMotionEnabled = true;
        private string _loadedSmoothMotionApi = "d3d12";
        private string _loadedDisableInGameMenu = "";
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
        private StackPanel _bannerRootStack;
        private TextBlock _txtAlertBanner;
        private Button _btnBannerExpand;
        private StackPanel _bannerExtraPanel;
        private Button _btnBannerAction;
        private string _bannerActionKind = "";
        private bool _bannerExtraExpanded = false;
        private List<DiagnosticFinding> _lastFindings = new List<DiagnosticFinding>();
        private TextBlock _valProxy;
        private TextBlock _valGxApi;
        private TextBlock _valSessionStatus;
        private TextBlock _txtRefreshTip;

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
            contentFactory.SetValue(ContentPresenter.MarginProperty, new TemplateBindingExtension(Button.PaddingProperty));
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
            TextBlock verSub = Txt("v6.2.2 · " + ENCORE_VERSION, P.Muted, 11.5, false);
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
            dirGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(206) });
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

            _bannerRootStack = new StackPanel();

            Grid bannerGrid = new Grid();
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            _txtAlertBanner = Txt("", P.AccentGold, 11.5, false);
            _txtAlertBanner.TextWrapping = TextWrapping.Wrap;
            _txtAlertBanner.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_txtAlertBanner, 0);
            bannerGrid.Children.Add(_txtAlertBanner);

            StackPanel bannerBtnStack = new StackPanel()
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _btnBannerExpand = PrismButton("另有 1 项 ▾", P.BtnSecBg, P.Line2, P.AccentCyan, P.Ink, 24, false);
            _btnBannerExpand.Margin = new Thickness(10, 0, 0, 0);
            _btnBannerExpand.Padding = new Thickness(8, 0, 8, 0);
            _btnBannerExpand.FontSize = 11;
            _btnBannerExpand.Visibility = Visibility.Collapsed;
            _btnBannerExpand.Click += delegate {
                _bannerExtraExpanded = !_bannerExtraExpanded;
                UpdateBannerExpandUi();
            };
            bannerBtnStack.Children.Add(_btnBannerExpand);

            _btnBannerAction = PrismButton("", P.BtnSecBg, P.AccentGold, P.AccentCyan, P.Ink, 24, true);
            _btnBannerAction.Margin = new Thickness(8, 0, 0, 0);
            _btnBannerAction.Padding = new Thickness(10, 0, 10, 0);
            _btnBannerAction.FontSize = 11;
            _btnBannerAction.Visibility = Visibility.Collapsed;
            _btnBannerAction.Click += delegate { ExecuteBannerAction(_bannerActionKind); };
            bannerBtnStack.Children.Add(_btnBannerAction);

            Grid.SetColumn(bannerBtnStack, 1);
            bannerGrid.Children.Add(bannerBtnStack);

            _bannerRootStack.Children.Add(bannerGrid);

            _bannerExtraPanel = new StackPanel();
            _bannerExtraPanel.Margin = new Thickness(0, 7, 0, 0);
            _bannerExtraPanel.Visibility = Visibility.Collapsed;
            _bannerRootStack.Children.Add(_bannerExtraPanel);

            _alertBanner.Child = _bannerRootStack;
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
            _txtRefreshTip = Txt("游戏内建议保持 DirectX 12；前台帧数上限可按需设为刷新率一半（如 144Hz 锁 72）以对齐刷新率并降功耗，追求低延迟且显卡未满载也可放宽。", P.Muted, 11, false);
            _txtRefreshTip.TextWrapping = TextWrapping.Wrap;
            tipDivider.Child = _txtRefreshTip;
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
                        string statusTag = "";
                        if (File.Exists(Path.Combine(branch.DirPath, "winmm.dll")))
                        {
                            statusTag = " · 已开启";
                        }
                        else if (File.Exists(Path.Combine(branch.DirPath, "winmm.dll.disabled")))
                        {
                            statusTag = " · 已暂停";
                        }
                        AddComboItem(_cbBranches, branch.Title + statusTag, branch.DirPath, branch.DirPath + " (" + branch.ExeName + ")" + statusTag);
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
            _bannerExtraExpanded = false;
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
            _loadedDisableInGameMenu = "";
            _loadedLogPerformance = false;

            if (!string.IsNullOrEmpty(_jsoncPath) && File.Exists(_jsoncPath))
            {
                string smEnabled, smApi, disableMenu, logPerf;
                CompatibilityEngine.ReadJsoncAllFields(_jsoncPath, out smEnabled, out smApi, out disableMenu, out logPerf);
                if (smEnabled.Equals("true", StringComparison.OrdinalIgnoreCase) || smEnabled.Equals("false", StringComparison.OrdinalIgnoreCase))
                {
                    _loadedSmoothMotionEnabled = smEnabled.Equals("true", StringComparison.OrdinalIgnoreCase);
                }
                if (!string.IsNullOrEmpty(smApi)) _loadedSmoothMotionApi = smApi;
                _loadedDisableInGameMenu = disableMenu ?? "";
                if (!string.IsNullOrEmpty(logPerf))
                {
                    _loadedLogPerformance = logPerf.Equals("true", StringComparison.OrdinalIgnoreCase);
                }
            }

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
                _loadedDisableInGameMenu = "true";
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
                AddLog("【权限不足】写入 rtx-encore.jsonc 被拒绝。若游戏安装在受保护目录（如 Program Files），请以管理员身份运行本工具。");
                PromptAdminRelaunchOnAccessDenied("写入配置文件");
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
            _isAdmin = DiagnosticExporter.IsRunningAsAdmin();
            _activeDisplays = CompatibilityEngine.EnumerateActiveDisplays();
            _primaryDisplay = CompatibilityEngine.GetPrimaryDisplay(_activeDisplays);
            _isLikelyLaptop = CompatibilityEngine.IsLikelyLaptop();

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

                string primDesc = (_primaryDisplay != null && _primaryDisplay.RefreshHz > 1)
                    ? string.Format("{0}@{1}Hz ({2})", _primaryDisplay.DeviceName, _primaryDisplay.RefreshHz, _primaryDisplay.AdapterName)
                    : "未知";
                AddLog(string.Format("硬件检测: {0} ({1}) | 驱动: {2} | 白名单: {3} | HAGS: {4} (Build {5}) | 主屏: {6}",
                    _gpuName, _gpuClass, string.IsNullOrEmpty(_driverShortVer) ? "未知" : _driverShortVer,
                    _driverSupported, _hagsState, _winBuildNum, primDesc));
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

        private EncoreRuntimeSnapshot RefreshSessionStatusOnly(bool triggerFullRefresh)
        {
            string prevState = _lastSessionState ?? "";
            bool prevProxyNotLoaded = _lastProxyNotLoaded;
            DateTime prevLogWrite = _lastKnownLogWriteUtc;

            _lastSessionState = "";
            _lastSessionDrv = "";
            _lastSessionExe = "";
            _lastSessionTimeLabel = "";
            _lastProxyNotLoaded = false;
            _lastKnownLogWriteUtc = DateTime.MinValue;

            if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
            {
                _valSessionStatus.Text = "尚未运行（进游戏后自动生成）";
                _valSessionStatus.Foreground = P.Muted;
                return new EncoreRuntimeSnapshot();
            }

            EncoreRuntimeSnapshot runtime = CompatibilityEngine.ParseEncoreRuntimeSnapshot(_currentClientDir);
            _lastKnownLogWriteUtc = runtime.LogLastWriteUtc;

            bool winmmExists = !string.IsNullOrEmpty(_winmmPath) && File.Exists(_winmmPath);
            DateTime wowStartUtc;
            bool wowMatchesClient;
            string procSummary;
            bool wowRunning = CompatibilityEngine.GetRunningWowProcessInfo(
                _currentClientDir, _currentExeName, out wowStartUtc, out wowMatchesClient, out procSummary);
            bool wowRunningHere = wowRunning && wowMatchesClient;

            bool proxyLogStaleOrMissing = false;
            double runningSeconds = 0.0;
            if (winmmExists && wowRunningHere && wowStartUtc > DateTime.MinValue)
            {
                runningSeconds = (DateTime.UtcNow - wowStartUtc).TotalSeconds;
                proxyLogStaleOrMissing = CompatibilityEngine.IsProxyLogStaleForRunningProcess(runtime, wowStartUtc);
                if (runningSeconds >= 30.0 && proxyLogStaleOrMissing)
                {
                    _lastProxyNotLoaded = true;
                }
            }

            if (runtime.StatusExists && !string.IsNullOrEmpty(runtime.State))
            {
                _lastSessionState = runtime.State;
                _lastSessionDrv = runtime.DriverProfile;
                _lastSessionExe = runtime.Executable;
                _lastSessionTimeLabel = runtime.UpdatedAtLocal;
            }

            if (_lastProxyNotLoaded)
            {
                _valSessionStatus.Text = "✕ 本次游戏未加载 winmm.dll（可能被安全软件拦截或启用了兼容模式）";
                _valSessionStatus.Foreground = P.AccentRed;
            }
            else if (winmmExists && wowRunningHere && proxyLogStaleOrMissing && runningSeconds >= 0 && runningSeconds < 30.0)
            {
                _valSessionStatus.Text = "⏳ 游戏启动中 · 正在等待生成运行日志并检测补帧状态...";
                _valSessionStatus.Foreground = P.AccentCyan;
            }
            else if (!runtime.StatusExists || string.IsNullOrEmpty(runtime.State))
            {
                _valSessionStatus.Text = runtime.StatusExists ? "日志读取中..." : "尚未运行（进游戏后自动生成）";
                _valSessionStatus.Foreground = P.Muted;
            }
            else
            {
                string timeSuffix = string.IsNullOrEmpty(_lastSessionTimeLabel) ? "" : (" · " + _lastSessionTimeLabel);
                if (_lastSessionState == "active")
                {
                    _valSessionStatus.Text = string.Format("✓ 已激活 active ({0}, 驱动 {1}{2})",
                        string.IsNullOrEmpty(_lastSessionExe) ? "WoW" : _lastSessionExe,
                        string.IsNullOrEmpty(_lastSessionDrv) ? "未知" : _lastSessionDrv,
                        timeSuffix);
                    _valSessionStatus.Foreground = P.AccentGreen;
                }
                else if (_lastSessionState == "waiting")
                {
                    _valSessionStatus.Text = string.Format("⚠ 未激活 waiting (驱动 {0}{1} — 补丁已加载但驱动未启动补帧)",
                        string.IsNullOrEmpty(_lastSessionDrv) ? "未知" : _lastSessionDrv, timeSuffix);
                    _valSessionStatus.Foreground = P.AccentGold;
                }
                else if (_lastSessionState == "wrong-api")
                {
                    _valSessionStatus.Text = string.Format("✕ 接口不匹配 wrong-api ({0} — 请核对游戏内是否为 DX12)",
                        string.IsNullOrEmpty(_lastSessionTimeLabel) ? "最近" : _lastSessionTimeLabel);
                    _valSessionStatus.Foreground = P.AccentRed;
                }
                else if (_lastSessionState == "driver-not-inspected")
                {
                    _valSessionStatus.Text = string.Format("✕ 驱动未通过校验 ({0} — 请核对精确驱动白名单)",
                        string.IsNullOrEmpty(_lastSessionTimeLabel) ? "最近" : _lastSessionTimeLabel);
                    _valSessionStatus.Foreground = P.AccentRed;
                }
                else if (_lastSessionState == "off")
                {
                    _valSessionStatus.Text = string.Format("⚠ 已加载但未激活 off ({0} — 请核对配置或重启游戏)",
                        string.IsNullOrEmpty(_lastSessionTimeLabel) ? "最近" : _lastSessionTimeLabel);
                    _valSessionStatus.Foreground = P.AccentGold;
                }
                else
                {
                    _valSessionStatus.Text = _lastSessionState + (string.IsNullOrEmpty(_lastSessionDrv) ? "" : (" (驱动 " + _lastSessionDrv + timeSuffix + ")"));
                    _valSessionStatus.Foreground = P.AccentGold;
                }
            }

            if (triggerFullRefresh &&
                (!prevState.Equals(_lastSessionState, StringComparison.OrdinalIgnoreCase) ||
                 prevProxyNotLoaded != _lastProxyNotLoaded ||
                 prevLogWrite != _lastKnownLogWriteUtc))
            {
                RefreshAllStatus();
            }
            return runtime;
        }

        private void SetBadge(string bgHex, string borderHex, Brush fg, string text)
        {
            _badgeStatus.Background = P.Make(bgHex);
            _badgeStatus.BorderBrush = P.Make(borderHex);
            _dotStatus.Fill = fg;
            _txtStatusText.Text = text;
            _txtStatusText.Foreground = fg;
        }

        private void UpdateBannerExpandUi()
        {
            if (_lastFindings == null || _lastFindings.Count <= 1)
            {
                _btnBannerExpand.Visibility = Visibility.Collapsed;
                _bannerExtraPanel.Visibility = Visibility.Collapsed;
                _bannerExtraExpanded = false;
                return;
            }

            int extraCount = _lastFindings.Count - 1;
            _btnBannerExpand.Content = _bannerExtraExpanded
                ? string.Format("收起其余 {0} 项 ▴", extraCount)
                : string.Format("另有 {0} 项 ▾", extraCount);
            _btnBannerExpand.Visibility = Visibility.Visible;
            _bannerExtraPanel.Visibility = _bannerExtraExpanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ShowDiagnosticFindings(List<DiagnosticFinding> findings)
        {
            _lastFindings = findings ?? new List<DiagnosticFinding>();
            _bannerExtraPanel.Children.Clear();

            if (_lastFindings.Count == 0)
            {
                _alertBanner.Visibility = Visibility.Collapsed;
                _btnBannerAction.Visibility = Visibility.Collapsed;
                _btnBannerExpand.Visibility = Visibility.Collapsed;
                _bannerExtraPanel.Visibility = Visibility.Collapsed;
                _bannerActionKind = "";
                _bannerExtraExpanded = false;
                return;
            }

            DiagnosticFinding top = _lastFindings[0];
            if (top.Severity == "error")
            {
                _alertBanner.Background = P.Make("#3A1414");
                _alertBanner.BorderBrush = P.Make("#6E2424");
                _txtAlertBanner.Foreground = P.Make("#E6A0A0");
                _btnBannerAction.BorderBrush = P.AccentRed;
            }
            else if (top.Severity == "info")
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

            _txtAlertBanner.Text = top.Message ?? "";
            if (!string.IsNullOrEmpty(top.ActionLabel) && !string.IsNullOrEmpty(top.ActionKind))
            {
                _btnBannerAction.Content = top.ActionLabel;
                _bannerActionKind = top.ActionKind;
                _btnBannerAction.Visibility = Visibility.Visible;
            }
            else
            {
                _btnBannerAction.Visibility = Visibility.Collapsed;
                _bannerActionKind = "";
            }

            for (int i = 1; i < _lastFindings.Count; i++)
            {
                DiagnosticFinding f = _lastFindings[i];
                Border sep = new Border();
                sep.BorderBrush = P.Line2;
                sep.BorderThickness = new Thickness(0, 1, 0, 0);
                sep.Margin = new Thickness(0, i == 1 ? 0 : 6, 0, 0);
                sep.Padding = new Thickness(0, 6, 0, 0);

                Grid rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

                string sevPrefix = "[提示] ";
                Brush sevColor = P.AccentCyan;
                Brush actBorder = P.Accent;
                if (f.Severity == "error")
                {
                    sevPrefix = "[阻断] ";
                    sevColor = P.Make("#E6A0A0");
                    actBorder = P.AccentRed;
                }
                else if (f.Severity == "warn")
                {
                    sevPrefix = "[警告] ";
                    sevColor = P.AccentGold;
                    actBorder = P.AccentGold;
                }

                TextBlock txt = Txt(sevPrefix + (f.Message ?? ""), sevColor, 11, false);
                txt.TextWrapping = TextWrapping.Wrap;
                txt.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(txt, 0);
                rowGrid.Children.Add(txt);

                if (!string.IsNullOrEmpty(f.ActionLabel) && !string.IsNullOrEmpty(f.ActionKind))
                {
                    string capturedKind = f.ActionKind;
                    Button btn = PrismButton(f.ActionLabel, P.BtnSecBg, actBorder, P.AccentCyan, P.Ink, 22, true);
                    btn.Margin = new Thickness(10, 0, 0, 0);
                    btn.Padding = new Thickness(8, 0, 8, 0);
                    btn.FontSize = 10.5;
                    btn.VerticalAlignment = VerticalAlignment.Center;
                    btn.Click += delegate { ExecuteBannerAction(capturedKind); };
                    Grid.SetColumn(btn, 1);
                    rowGrid.Children.Add(btn);
                }

                sep.Child = rowGrid;
                _bannerExtraPanel.Children.Add(sep);
            }

            UpdateBannerExpandUi();
            _alertBanner.Visibility = Visibility.Visible;
        }

        private void RemoveIntegratedGxAdapterFromConfigWtf(string wtfPath, string curAdapter)
        {
            string removedVal;
            bool unauthorized;
            string errMsg;
            if (CompatibilityEngine.RemoveGxAdapterFromConfigWtfFile(wtfPath, out removedVal, out unauthorized, out errMsg))
            {
                AddLog("已移除 Config.wtf 中指向核显的 GxAdapter（" + curAdapter + "），使游戏优先使用高性能显卡。");
            }
            else if (unauthorized)
            {
                AddLog("【权限不足】移除 Config.wtf 中核显 GxAdapter 被拒绝，请在游戏内「选项 → 图形 → 图形卡」手动选为 NVIDIA RTX 显卡。");
            }
            else if (!string.IsNullOrEmpty(errMsg))
            {
                AddLog("清理 Config.wtf GxAdapter 异常: " + errMsg);
            }
        }

        private bool RelaunchAsAdministrator()
        {
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                {
                    MessageBox.Show("无法定位当前可执行文件路径，请手动右键本程序选择「以管理员身份运行」。",
                        "提权提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.Arguments = "--wait-mutex";
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                string baseDir = Path.GetDirectoryName(exePath);
                if (!string.IsNullOrEmpty(baseDir)) psi.WorkingDirectory = baseDir;

                Process proc = Process.Start(psi);
                if (proc != null)
                {
                    try { proc.Dispose(); } catch { }
                }

                AddLog("已发起管理员权限重启，当前窗口即将退出。");
                Program.ReleaseSingleInstanceMutex();
                if (Application.Current != null)
                {
                    Application.Current.Shutdown();
                }
                else
                {
                    Close();
                }
                return true;
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                {
                    AddLog("已取消管理员权限提升（UAC 取消），当前窗口保持运行。");
                    return false;
                }
                AddLog("以管理员身份重启失败: " + ex.Message);
                MessageBox.Show("未能启动管理员实例：\n" + ex.Message + "\n\n请手动右键本程序选择「以管理员身份运行」。",
                    "提权失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            catch (Exception ex)
            {
                AddLog("以管理员身份重启异常: " + ex.Message);
                MessageBox.Show("未能启动管理员实例：\n" + ex.Message, "提权失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        private void PromptAdminRelaunchOnAccessDenied(string operationDesc)
        {
            MessageBoxResult res = MessageBox.Show(
                operationDesc + "时权限不足。\n\n若游戏安装在 Program Files 等受保护目录，点击「是」立即以管理员身份重启本工具；点击「否」保持当前窗口。",
                "权限提示",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                RelaunchAsAdministrator();
            }
        }

        private void ExecuteBannerAction(string actionKind)
        {
            if (actionKind == "open_hags")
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
            else if (actionKind == "bind_high_perf_gpu")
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
            else if (actionKind == "reset_gxadapter_auto")
            {
                if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir))
                {
                    MessageBox.Show("请先选择有效的魔兽世界客户端目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (SafeCheckBeforeAction()) return;
                string wtfPath = Path.Combine(_currentClientDir, @"WTF\Config.wtf");
                string removedVal;
                bool unauthorized;
                string errMsg;
                if (CompatibilityEngine.RemoveGxAdapterFromConfigWtfFile(wtfPath, out removedVal, out unauthorized, out errMsg))
                {
                    AddLog("已将 Config.wtf 图形卡设置重置为「自动检测」（已移除 GxAdapter: " +
                        (string.IsNullOrEmpty(removedVal) ? "原锁定项" : removedVal) + "），请重启游戏验证。");
                }
                else if (unauthorized)
                {
                    AddLog("【权限不足】修改 Config.wtf 图形卡设置被拒绝，需要管理员权限。");
                    PromptAdminRelaunchOnAccessDenied("修改 Config.wtf 图形卡设置");
                    return;
                }
                else if (!string.IsNullOrEmpty(errMsg))
                {
                    AddLog("重置 Config.wtf 图形卡异常: " + errMsg);
                    MessageBox.Show("修改 Config.wtf 失败：\n" + errMsg, "修改失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                else
                {
                    AddLog("当前 Config.wtf 未发现手动锁定的 GxAdapter 项（已处于自动检测状态）。");
                }
                RefreshAllStatus();
            }
            else if (actionKind == "fix_api")
            {
                DoDeployOrFix();
            }
            else if (actionKind == "disable_menu_hook")
            {
                if (string.IsNullOrEmpty(_currentClientDir) || !Directory.Exists(_currentClientDir)) return;
                if (SafeCheckBeforeAction()) return;
                if (WriteConfigToJsonc(_loadedSmoothMotionEnabled, _loadedSmoothMotionApi, _loadedLogPerformance, true))
                {
                    AddLog("已将旧配置 disableInGameMenu 同步更新为 true。");
                }
                RefreshAllStatus();
            }
            else if (actionKind == "relaunch_admin")
            {
                RelaunchAsAdministrator();
            }
            else if (actionKind == "open_nv_drivers")
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://www.nvidia.cn/geforce/drivers/") { UseShellExecute = true });
                    AddLog("已打开 NVIDIA 官方驱动下载页，请下载并安装支持列表中的驱动版本（推荐 621.47）。");
                }
                catch (Exception ex)
                {
                    AddLog("打开 NVIDIA 驱动官网失败: " + ex.Message);
                    MessageBox.Show("请手动在浏览器访问：\nhttps://www.nvidia.cn/geforce/drivers/\n\n下载并安装推荐版本（如 621.47）。",
                        "驱动下载提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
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
            EncoreRuntimeSnapshot runtime = RefreshSessionStatusOnly(false);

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
                if (_txtRefreshTip != null)
                {
                    _txtRefreshTip.Text = CompatibilityEngine.BuildRefreshTipText(_primaryDisplay, false, 0);
                }
                ShowDiagnosticFindings(new List<DiagnosticFinding>());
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

            bool useMaxFps;
            int maxFps;
            CompatibilityEngine.ParseConfigWtfMaxFps(wtfPath, out useMaxFps, out maxFps);
            if (_txtRefreshTip != null)
            {
                _txtRefreshTip.Text = CompatibilityEngine.BuildRefreshTipText(_primaryDisplay, useMaxFps, maxFps);
            }

            // 3. 统一日志与环境自检引擎（前端多项外显 + 诊断包同源）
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
            bool clientWritable = _isAdmin || CompatibilityEngine.CanWriteToDirectory(_currentClientDir);

            DateTime wowStartUtc;
            bool wowMatchesClient;
            string procSummary;
            bool wowRunning = CompatibilityEngine.GetRunningWowProcessInfo(
                _currentClientDir, _currentExeName, out wowStartUtc, out wowMatchesClient, out procSummary);
            bool wowRunningHere = wowRunning && wowMatchesClient;
            double wowRunningSec = 0.0;
            bool proxyLogStaleOrMissing = false;
            if (winmmExists && wowRunningHere && wowStartUtc > DateTime.MinValue)
            {
                wowRunningSec = (DateTime.UtcNow - wowStartUtc).TotalSeconds;
                proxyLogStaleOrMissing = CompatibilityEngine.IsProxyLogStaleForRunningProcess(runtime, wowStartUtc);
            }

            DiagnosticContext diagCtx = new DiagnosticContext();
            diagCtx.ClientDir = _currentClientDir;
            diagCtx.ExeName = _currentExeName;
            diagCtx.ExeArch = _currentExeArch;
            diagCtx.GpuClass = _gpuClass;
            diagCtx.DriverShortVer = _driverShortVer;
            diagCtx.DriverSupported = _driverSupported;
            diagCtx.CanDeploy = canDeploy;
            diagCtx.BlockCode = blockCode;
            diagCtx.BlockTitle = blockTitle;
            diagCtx.BlockMessage = blockMessage;
            diagCtx.IsAdmin = _isAdmin;
            diagCtx.ClientDirWritable = clientWritable;
            diagCtx.HasIntegratedGpu = _hasIntegratedGpu;
            diagCtx.IsLikelyLaptop = _isLikelyLaptop;
            diagCtx.PrimaryDisplay = _primaryDisplay;
            diagCtx.HagsState = _hagsState;
            diagCtx.HagsGuidance = _hagsGuidance;
            diagCtx.BnetD3d11Arg = bnetD3d11Arg;
            diagCtx.GxAdapter = gxAdapter;
            diagCtx.IsHighPerfPref = isHighPerfPref;
            diagCtx.ApiSeverity = apiSeverity;
            diagCtx.ApiEvalText = apiEvalText;
            diagCtx.WinmmExists = winmmExists;
            diagCtx.JsoncSmoothMotionApi = _loadedSmoothMotionApi;
            diagCtx.JsoncDisableInGameMenu = _loadedDisableInGameMenu;
            diagCtx.ConflictFiles = conflictFiles;
            diagCtx.OverlayProcesses = CompatibilityEngine.DetectRunningOverlayProcesses();
            diagCtx.WowRunning = wowRunningHere;
            diagCtx.WowRunningSeconds = wowRunningSec;
            diagCtx.ProxyLogStaleOrMissing = proxyLogStaleOrMissing;
            diagCtx.ForDiagnosticExport = false;
            diagCtx.Runtime = runtime;

            List<DiagnosticFinding> findings = DiagnosticEngine.Evaluate(diagCtx);
            ShowDiagnosticFindings(findings);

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
                        if (_lastProxyNotLoaded)
                        {
                            SetBadge("#3A1414", "#6E2424", P.AccentRed, "未加载 · 被拦截");
                            _valProxy.Text = string.Format("已部署 v2.7.0 ({0})，但当前游戏未加载", archBadge);
                            _valProxy.Foreground = P.AccentRed;
                        }
                        else if (_lastSessionState == "active" && !runtime.HasCudaFailure)
                        {
                            SetBadge("#102416", "#1B5C2A", P.AccentGreen, "已激活 · v2.7.0");
                            _valProxy.Text = string.Format("已部署 RTX Encore v2.7.0 ({0:F1} MB · {1})", winmmInfo.Length / (1024.0 * 1024.0), archBadge);
                            _valProxy.Foreground = P.AccentGreen;
                        }
                        else if (_lastSessionState == "waiting" || _lastSessionState == "off" ||
                                 _lastSessionState == "wrong-api" || _lastSessionState == "failed" ||
                                 _lastSessionState == "driver-not-inspected" ||
                                 (runtime.Errors != null && runtime.Errors.Count > 0) ||
                                 runtime.HasHookFailure || runtime.HasCudaFailure)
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
                PromptAdminRelaunchOnAccessDenied("切换补帧状态");
            }
            catch (Exception ex)
            {
                AddLog("切换状态异常: " + ex.Message);
            }
            ScanAndPopulateBranches();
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
                AddLog("【权限不足】写入游戏目录被拒绝，请以管理员身份运行本工具。");
                PromptAdminRelaunchOnAccessDenied("写入游戏目录文件");
            }
            catch (Exception ex)
            {
                ManagerLogger.LogException("DoDeployOrFix", ex);
                AddLog("部署异常: " + ex.Message);
                MessageBox.Show("部署过程发生异常: " + ex.Message, "部署异常", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            ScanAndPopulateBranches();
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
                PromptAdminRelaunchOnAccessDenied("卸载还原游戏目录文件");
            }
            catch (Exception ex)
            {
                AddLog("卸载过程发生异常: " + ex.Message);
            }
            LoadConfigFromJsonc();
            ScanAndPopulateBranches();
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
                string exportedSummary;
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
                    branchDirs,
                    out exportedSummary);

                FileInfo fi = new FileInfo(zipPath);
                double kb = fi.Length / 1024.0;
                AddLog(string.Format("【导出诊断包成功】已生成: {0} ({1:F1} KB)", zipPath, kb));

                try
                {
                    Process.Start("explorer.exe", "/select,\"" + zipPath + "\"");
                }
                catch { }

                MessageBoxResult copyRes = MessageBox.Show(
                    string.Format("诊断包已生成到桌面：\n{0}\n（大小: {1:F1} KB）\n\n仅包含显卡/驱动/显示拓扑/配置摘要与补帧日志（已自动隐藏用户目录名，不含战网账号或插件存档）。\n\n是否同时将诊断摘要 (00_summary.txt) 复制到剪贴板，方便直接粘贴反馈？",
                        zipPath, kb),
                    "诊断包导出成功",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (copyRes == MessageBoxResult.Yes && !string.IsNullOrEmpty(exportedSummary))
                {
                    try
                    {
                        Clipboard.SetText(exportedSummary);
                        AddLog("已将脱敏诊断摘要 (00_summary.txt) 复制到剪贴板，可直接粘贴反馈。");
                    }
                    catch (Exception clipEx)
                    {
                        AddLog("复制诊断摘要到剪贴板失败: " + clipEx.Message);
                    }
                }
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
