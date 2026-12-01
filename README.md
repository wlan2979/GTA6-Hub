# GTA6-Hub · VIctory 开源桌面启动器

一个专为 **VIctory** 社区转译层打造的轻量级原生 Windows 桌面控制台（纯 C# 编写，**零第三方运行库依赖**，单文件编译仅 ~67 KB），旨在解决多内核切换不便、后台显存占用导致掉帧、以及日志排查困难等痛点。

---

## 核心功能

1. **顶部实时硬件与显存仪表盘**
   - 自动检测 NVIDIA 显卡状态（温度、利用率、核心频率、实时已用/剩余显存进度条）、注册表 `TdrDelay` 状态及已预热管线缓存大小。
2. **① 启动与调优**
   - **多内核管理**：自动扫描同级目录及 `kernels\` 子目录下的多个 `victory*.exe`，支持一键导入本地内核，自动探测是否支持 `play` 子命令（DLSS / 帧生成）。
   - **目录配置**：内置游戏目录、着色器缓存目录、存档目录浏览选择与持久化保存（`hub-config.json`）。
   - **安全零花屏预设**：提供「流畅优先（Series S 360p + DLSS UltraPerformance + 3X 帧生成）」、「清晰画质（540p + DLSS Performance + 2X 帧生成）」与「自定义参数」，不注入破坏渲染一致性的实验性开关。
   - **一键维护**：防多开文件锁拦截、动态显存余量提醒、异步管线预热（按 CPU 核心与显存动态分配并发数）、一键压缩备份存档、一键提权设置 `TdrDelay=60`。
3. **② 显存腾空（后台清理）**
   - 结合 `nvidia-smi` 与系统进程列表识别占用 GPU 显存及高内存的后台程序，内置严格系统白名单保护，一键安全关闭浏览器/多余后台软件为游戏腾出显存。
4. **③ 社区高分内核榜单**
   - 自动拉取并解析 [GTA VI PC Race](https://vuyp.github.io/gta6-pc-race/) 社区榜单，按 NVIDIA 适配度、8GB 中端卡实测记录、Stage、速度与稳定性综合打分；支持 GitHub 官方与 `git.gtahub.st` 镜像切换及一键拉取 Windows 预编译 Release 到 `kernels\`。
5. **④ 帧率诊断与日志分析**
   - 自动扫描 `%LOCALAPPDATA%\victory\logs\` 下最近 20 份日志，汇总每局平均/最低/最高原生 FPS、CPU/GPU 平均耗时、爆显存次数、>100ms 掉帧次数并给出优化建议。

---

## 界面预览

### ① 启动与调优（多内核 + 路径设置 + 零花屏预设）
![启动与调优](docs/screenshots/01-launch.png)

### ② 显存腾空（GPU 进程识别 + 白名单保护）
![显存腾空](docs/screenshots/02-vram.png)

### ③ 社区高分内核榜单（智能评分 + 一键拉取 Release）
![社区高分内核榜单](docs/screenshots/03-race.png)

### ④ 帧率诊断与日志（自动统计 FPS / 耗时 / 爆显存告警）
![帧率诊断与日志](docs/screenshots/04-diag.png)

---

## 环境要求

- **操作系统**：Windows 10 / Windows 11 64 位
- **运行/编译环境**：系统内置 `.NET Framework 4.8`（无需额外安装 Rust、Node.js 或第三方 NuGet 包）
- **显卡监控（可选）**：NVIDIA 显卡驱动自带 `nvidia-smi`

---

## 本地一键编译与使用

1. 克隆或下载本仓库源码：
   ```powershell
   git clone https://github.com/wlan2979/GTA6-Hub.git
   cd GTA6-Hub
   ```
   > 也可以直接前往 [Releases](https://github.com/wlan2979/GTA6-Hub/releases) 下载云端自动编译好的单文件 `GTA6-Hub.exe`（约 70 KB，无需自己编译）。
2. 使用系统自带的 C# 编译器一键编译：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
   ```
   编译产物将输出到 `dist\GTA6-Hub.exe`。
3. 运行无头自检（可选）：
   ```powershell
   dist\GTA6-Hub.exe --self-test
   ```
4. 将 `dist\GTA6-Hub.exe` 放到你的 `victory.exe` 同级目录（或单独存放后通过界面「导入本地 EXE」及「浏览...」指定游戏/缓存/存档目录）即可双击使用。

---

## GitHub Actions 自动构建与发布

仓库已配置 `.github\workflows\release.yml`：
- 每次推送到 `main` 分支都会自动在 `windows-latest` 上编译 `GTA6-Hub.exe` 并执行 `--self-test` 验证；
- 推送形如 `v1.0.0` 的版本标签（`git tag v1.0.0 && git push origin v1.0.0`）时，会自动创建 GitHub Release 并附带编译好的 `GTA6-Hub.exe`。

---

## 开源与版权免责声明

- 本仓库**仅包含**独立编写的图形启动器源代码、构建脚本与文档，以 **MIT License** 开源。
- 本仓库**不包含、不分发、也不提供**任何受版权保护的游戏本体文件、Xbox 系统镜像、第三方转译器二进制（`victory.exe`）或 NVIDIA 专有运行库（如 Streamline / DLSS DLL）。
- 用户需自行拥有合法的文件与环境，所有性能指标及社区榜单数据均来自社区公开测试记录，仅供参考。
