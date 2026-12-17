# WoW Smooth Motion 管理器 (`WoW_RTX20-30_帧生成管理.exe`)

[![最新版本](https://img.shields.io/github/v/release/tyujrtuy/wow-smooth-motion-manager?label=%E6%9C%80%E6%96%B0%E7%89%88%E6%9C%AC&color=1785D1)](https://github.com/tyujrtuy/wow-smooth-motion-manager/releases/latest)
[![总下载量](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Ftotal_downloads.json&cacheSeconds=1800)](https://github.com/tyujrtuy/wow-smooth-motion-manager/releases)
[![GitHub 下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Fgithub_downloads.json&cacheSeconds=1800)](https://github.com/tyujrtuy/wow-smooth-motion-manager/releases)
[![蓝奏云下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Flanzou_downloads.json&cacheSeconds=1800)](https://github.com/tyujrtuy/wow-smooth-motion-manager/releases/latest)

面向《魔兽世界》64 位客户端的单文件便携式 Windows 桌面工具，基于 **[RTX Encore v2.7.0](https://github.com/SilyNoMeta/rtx-encore/releases/tag/v2.7.0)** 为 GeForce RTX 30（以及实验性支持的 RTX 20）一键部署并管理 NVIDIA 驱动级 **Smooth Motion 2× 补帧**。

---

## 主要特性

- **单文件便携，免装额外运行库**：基于 Windows 10 / Windows 11 内置 `.NET Framework 4.x` 构建，内嵌经 GZip 压缩并带 SHA-256 校验的 `RTX Encore v2.7.0` (`winmm.dll`) 与默认配置，解压即用；常规部署不修改系统注册表（仅在双显卡设备主动点击「绑定高性能独显」时写入当前用户的 `HKCU\...\UserGpuPreferences` 偏好）。
- **不修改 NVIDIA DRS 驱动库**：常规游戏目录无需管理员权限（仅当游戏安装在 `Program Files` 等受系统保护目录时，需右键以管理员身份运行）。
- **多分支下拉切换**：自动扫描同级客户端目录并支持手动「浏览...」，涵盖正式服 (`_retail_`)、无限服 (`_forever_`)、怀旧服 (`_classic_`)、永久 60 (`_classic_era_`)、周年服 (`_anniversary_`) 及 PTR / Beta。
- **前置硬件、日志自检与环境预检（`CompatibilityEngine` + `DiagnosticEngine`）**：
  - 自动解析显卡型号（多 NVIDIA 卡按 RTX 30/20 优先级选取）、NVIDIA 精确驱动版本号、目标客户端 PE 架构（拦截 32 位 / DX9 老端）及 `WTF\Config.wtf` 图形接口与锁帧上限。
  - 双向对齐 `WTF\Config.wtf`（`GxApi`）与 `rtx-encore.jsonc`（`smoothMotionApi`）；RTX 30 下游戏为 DX11 时可自选切 DX12（推荐）或同步保留 DX11。
  - **v6.2.2 防误报加固与分层自检**：同一套 `DiagnosticEngine` 实行「**主界面保守零误报、诊断包保留全量线索**」分层策略——确立 `smoothMotion.state == "active"` 权威静默原则（已激活时 UI 不再弹出猜测性/非致命告警，诊断包仍完整留档）；日志解析精准过滤 `[RUNTIME]` / `[LOAD]` / 无关子系统与 `missing-resource` / `error=0`，修复正常环境下 `NvPresent64.dll` 误报；将未加载检测收紧为严格同目录进程匹配 + 30 秒阈值 + 双文件时间戳核验；旧日志的 `wrong-api` / `driver-not-inspected` 在用户已修好配置或升级驱动后自动降级为温和重启提示；兼容 `Config.wtf` 中 `SET GxApi "Auto"` 与末行生效规则，并修正工作站卡（Ada / Quadro）及 AMD/Intel 独显分类；`waiting`/`off` 未激活态并列展示全部命中原因（含手动锁显卡「改为自动检测」、较早白名单驱动升级提示等）并支持原地折叠展开与一键直达操作。
  - 下拉框直接标出各客户端分支当前状态（`· 已开启` / `· 已暂停`），状态卡底行联动主屏实际刷新率与 `maxFPS` 给出贴合魔兽 CPU 瓶颈工况的锁帧与低延迟参考。
  - 区分顶部状态胶囊的「已部署 · 待进游戏验证」「已部署 · 未激活」「未加载 · 被拦截」与真正运行生效后的「已激活 · v2.7.0」，`上次运行` 附带本地时间戳。
  - 内置「禁用游戏内菜单挂钩 (`disableInGameMenu: true`)」，跳过在魔兽客户端内无效且易冲突的浮层绘制挂钩。
- **安全可逆与便捷排查**：
  - 支持一键「暂停补帧」（重命名为 `winmm.dll.disabled`）与「卸载还原」（清除全部补帧文件、旧备份及日志目录）；卸载与暂停永不被硬件规则拦截。
  - 支持一键「导出诊断包」，在桌面生成不含战网账号与插件存档的 `.zip` 诊断包，导出后可直接一键复制已自动脱敏 `%USERPROFILE%` 路径的 `00_summary.txt` 摘要用于回帖反馈（摘要含硬件/活跃显示器映射/HAGS/战网参数/显卡偏好/核心日志摘录/自动诊断结论，`.crash.log` 仅附最新 1 份并注明观测性质）。

---

## 各版本下载量（GitHub + 蓝奏云双渠道动态统计）

| 版本 | 全渠道下载量（GitHub · 蓝奏云） |
| :--- | :--- |
| **v6.2.2** | ![v6.2.2 下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Fver_v6.2.2.json%3Fcb%3D20261217&cacheSeconds=1800) |
| **v6.2.1** | ![v6.2.1 下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Fver_v6.2.1.json%3Fcb%3D20261217&cacheSeconds=1800) |
| **v6.2.0** | ![v6.2.0 下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Fver_v6.2.0.json%3Fcb%3D20261217&cacheSeconds=1800) |
| **v6.1.0** | ![v6.1.0 下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Fver_v6.1.0.json%3Fcb%3D20261217&cacheSeconds=1800) |
| **v6.0.0** | ![v6.0.0 下载](https://img.shields.io/endpoint?url=https%3A%2F%2Fgist.githubusercontent.com%2Ftyujrtuy%2F5d77db24fabd8cfc9050fbb9d93c1ddb%2Fraw%2Fver_v6.0.0.json%3Fcb%3D20261217&cacheSeconds=1800) |

---

## 硬件与系统要求（严格对齐 RTX Encore v2.7.0）

RTX Encore 对 Smooth Motion 的底层驱动模块做了精确版本校验，不在白名单内的驱动会被直接拒绝生效，本工具会在部署前硬拦截不兼容组合：

| 显卡系列 | 支持的精确驱动版本 | 支持的魔兽图形接口 | 说明 |
| :--- | :--- | :--- | :--- |
| **GeForce RTX 30** | `621.47`、`621.40`、`621.35`、`621.24`、`621.14`、`621.01`、`620.12`、`617.42`、`617.14`、`616.92`、`616.64`、`591.86`（推荐 `621.47`） | **DirectX 12**（推荐并已实测）、DirectX 11（可选同步） | 支持全部 64 位客户端 |
| **GeForce RTX 20**（实验性） | `621.47`、`621.40`、`621.35`、`621.24`、`621.14`、`621.01` | **仅 DirectX 12**（不支持 DX11） | 由上游提供实验性支持，高级选项禁切 DX11 |
| **GeForce RTX 40 / 50** | — | — | NVIDIA App 已原生开放 Smooth Motion，管理器会拦截并引导直接使用官方开关 |
| **GTX / 非 NVIDIA 显卡** | — | — | 不支持 Smooth Motion |
| **32 位 / DX9 客户端** | — | — | RTX Encore 仅支持 64 位客户端与 DX11 / DX12 / Vulkan，不支持 32 位老端 |

---

## 快速使用

1. 前往 **[Releases](https://github.com/tyujrtuy/wow-smooth-motion-manager/releases)** 下载对应版本的 `WoW_RTX20-30_SmoothMotion_Manager_vX.Y.Z.exe`（本地源码编译默认名 `WoW_RTX20-30_帧生成管理.exe`，二者完全同源）与同附的 `THIRD-PARTY-NOTICES.md`。
   - `v6.2.2`（`WoW_RTX20-30_SmoothMotion_Manager_v6.2.2.exe`）SHA-256：`1258D08A50E896D588DA35EB0A76A39A9A500D012F72C6AD274621320CDC65E8`
2. 双击运行工具（无需提前退出战网，但操作前需保证《魔兽世界》游戏进程已关闭）。
3. 在顶部「客户端」下拉框选择目标版本，或点击「浏览...」选定任意魔兽客户端目录。
4. 确认「显卡与驱动」显示白名单支持后，点击 **「一键开启补帧」**；首次部署后推荐在游戏内保持 **DirectX 12**，并将**前台帧数上限设为显示器刷新率的一半**（例如 144Hz 锁 72、180Hz 锁 90），为 2× 补帧留出 GPU 余量。
5. 通过战网启动游戏即可生效（工具内「上次运行」栏会在进游戏后读取 `rtx-encore-logs\rtx-encore-status.json` 自动显示 `active`）。
6. 遇到问题需要协助排查时，点击 **「导出诊断包」**，将桌面生成的 `.zip` 发送给协助者即可。

---

## 从源码自行构建

本仓库仅托管 C# WPF 管理工具源码与编译脚本，不包含上游预编译二进制 DLL；如需自行打包：

1. 从官方发布页下载 **[RTX-Encore-v2.7.0.zip](https://github.com/SilyNoMeta/rtx-encore/releases/tag/v2.7.0)**，提取其中的 `alternative-proxies\winmm.dll`。
   - 预期大小：`56,360,448` 字节
   - 预期 SHA-256：`CE29D457BBB8D26F10293CEBA57C0A45DE2B386CD36CD0D42296CB2C8D993DD6`
2. 在仓库根目录使用 PowerShell 将 `winmm.dll` GZip 压缩到 `payloads\rtx_encore_v2.7.0\winmm_encore.dll.gz`：
   ```powershell
   $inPath = "你的路径\winmm.dll"
   $outPath = "payloads\rtx_encore_v2.7.0\winmm_encore.dll.gz"
   $inStream = [System.IO.File]::OpenRead($inPath)
   $outStream = [System.IO.File]::Create($outPath)
   $gz = New-Object System.IO.Compression.GZipStream($outStream, [System.IO.Compression.CompressionMode]::Compress)
   $inStream.CopyTo($gz); $gz.Dispose(); $outStream.Dispose(); $inStream.Dispose()
   ```
3. 运行编译脚本（调用 Windows 10/11 系统自带的 `.NET Framework 4.0 x64 csc.exe`，无需额外安装 Visual Studio）：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File scripts\compile_v6.ps1
   ```
   编译产物生成在 `build\WoW_RTX20-30_帧生成管理.exe`。

---

## 上游项目引用与致谢（Credits & Citations）

本项目的 Smooth Motion 核心实现与功能能力完全归功于以下上游项目及开源社区贡献者；本仓库仅作为面向《魔兽世界》场景的绿色图形化包装与兼容性检测管理器存在。

### 核心引擎引用

- **[RTX Encore](https://github.com/SilyNoMeta/rtx-encore)**（作者：**[SilyNoMeta](https://github.com/SilyNoMeta)**）
  - 本工具内嵌使用 **[RTX Encore v2.7.0](https://github.com/SilyNoMeta/rtx-encore/releases/tag/v2.7.0)** 的 `alternative-proxies\winmm.dll` 代理核心及其标准配置文件架构（`rtx-encore.jsonc`），用于在 RTX 30 / RTX 20 显卡上启用驱动级 Smooth Motion，并在文档与驱动兼容性校验中直接遵循其官方规范。
  - 官方配套管理器：**[RTX Encore Hub](https://github.com/SilyNoMeta/rtx-encore-hub)**。
  - 说明：RTX Encore 本身以闭源预编译发行包形式分发，随包附带并要求保留的第三方开源许可证声明已完整保留于本仓库根目录的 **[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)**。

### 上游依赖与研究致谢

依据 RTX Encore 官方文档及 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)，其构建与技术路径衍生自下列开源项目（此处列出关键上游项目与许可证，完整组件列表及许可证原文请查阅 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)）：

- **[DLSSG-Transfusion](https://github.com/TonyJoaca/DLSSG-Transfusion)**（TonyJoaca / Michael Robles — MIT License）
- **[RTX40MFG-Unlock](https://github.com/dashdogy/RTX40MFG-Unlock)**（dashdogy / Michael Robles — MIT License）
- **[dlssg_for_sm86](https://github.com/sdli1995/dlssg_for_sm86)**（sdli1995 — RTX 20/30 帧生成内核研究）
- **[Ultimate ASI Loader](https://github.com/ThirteenAG/Ultimate-ASI-Loader)**（ThirteenAG — MIT License）
- **[MinHook](https://github.com/TsudaKageyu/minhook)**（Tsuda Kageyu — BSD 2-Clause License）
- **[Microsoft Detours](https://github.com/microsoft/Detours)**（Microsoft Corporation — MIT License）
- **[Zstandard](https://github.com/facebook/zstd)**（Meta Platforms, Inc. — BSD 3-Clause License）

---

## 许可证与免责声明

- **许可证**：本仓库自研 C# WPF 管理器源码（[WoW_RTX30_Manager_WPF_Refined.cs](src/WoW_RTX30_Manager_WPF_Refined.cs)）及构建脚本（[compile_v6.ps1](scripts/compile_v6.ps1)）采用 **MIT License** 开源（见 [LICENSE](LICENSE)）；内嵌及分发的 RTX Encore v2.7.0 与相关第三方组件遵循各自原有许可条款（见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)）。
- **免责声明**：
  - 本项目为独立开源社区工具，与暴雪娱乐（Blizzard Entertainment）及英伟达（NVIDIA Corporation）无任何关联、合作或背书关系。
  - 本仓库及发行包均不包含任何 NVIDIA 驱动文件或暴雪游戏本体文件。
  - 遵循上游说明：通过代理 DLL 注入至游戏进程属于非官方修改行为，请自行评估联机游戏环境、版本更新与稳定性风险；如需还原，使用工具内「卸载还原」或手动删除客户端目录下的 `winmm.dll`、`rtx-encore.jsonc` 及 `rtx-encore-logs\` 即可恢复纯净状态。
