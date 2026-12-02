# Mandy (Leonida Continued) 中文版

本项目是开源项目 [ProjectLeonida/mandy](https://github.com/ProjectLeonida/mandy)（基于上游提交 `a917c54`）的**简体中文启动器与汉化部署版**，遵循原项目 **GPL-3.0-or-later** 开源协议。

> [!IMPORTANT]
> **合规声明**：本仓库及公开发行版**不包含任何游戏本体文件、代码、密钥或资源，也不包含或链接 NVIDIA 闭源 DLSS / Streamline 二进制文件**。运行需要你自有合法获取的 Xbox Series（1.0.2.1）游戏副本；NVIDIA 用户可通过内置脚本直接从 NVIDIA 官方 GitHub 下载所需组件并在本地自行编译启用 DLSS 与帧生成。

- 英文原版说明文档：[README.md](README.md)
- 预编译成品下载：[Releases](https://github.com/Pasukalu/mandy-CN/releases/latest)

---

## 中文版主要新增与改进

1. **全新零依赖 Windows 简体中文桌面启动器（[launcher/MandyLauncher.cs](launcher/MandyLauncher.cs) → `Mandy.exe`）**
   - 直接使用 Windows 10/11 系统自带的 `.NET Framework 4` 编译器编译，**无需安装 Python**（上游 `Launcher.bat` 需额外安装 Python 3.12+）。
   - 采用 `Microsoft YaHei UI` 高 DPI 清晰排版，完整覆盖 `scripts\play-d3d12.ps1` 的全部启动选项：主机档位（Series X / Series S）、动态/固定分辨率、DLSS 档位、DLSS 多帧生成（2x–6x）/ AMD FSR 3 帧生成、软件/硬件光线追踪、无边框全屏、21:9 / 32:9 宽屏适配、预编译着色器与管线、日志与截帧。
   - 内置 **「✨ 硬件推荐设置」**：自动识别本机独显型号、显存与内存，针对核显 + 独显并存的平台自动填充 `-Adapter` 防止选错核显，并针对高显存/低显存显卡给出最优预设。
   - 内置 **互斥参数防呆**（如开启光追时自动关闭帧生成避免白屏；指定 DLSS 模式时自动清理冲突的分辨率开关）与 **启动前低可用内存提醒**。
   - 内置一站式工具栏与实时 UTF-8 日志控制台：支持一键调用官方脚本下载 NVIDIA DLSS / Streamline 组件、下载 Win10 D3D12 Agility SDK、重新编译运行时、`-DryRun` 参数预览以及快捷打开存档/日志目录。
2. **UTF-8 中文构建与合规打包脚本（[scripts/build-launcher.ps1](scripts/build-launcher.ps1)）**
   - 编译 `Mandy.exe` 时强制 `-utf8output -codepage:65001`，避免简体中文系统下界面乱码。
   - 支持 `-LocalDlss`（本机一键编译含 NVIDIA DLSS 支持的个人运行版）与 `-Package`（隔离目录构建不含闭源库且剥离本机路径的干净 GPL-3.0 发行包）。
3. **完善中文文档（[README_CN.md](README_CN.md)、[launcher/README_CN.txt](launcher/README_CN.txt)）**
   - 补充最新 D3D12 可玩运行时说明、游戏内快捷键速查与源码编译步骤。

---

## 快速开始

### 方式一：下载预编译基础版（开箱即用，无需 Python / Rust）

1. 前往 [Releases](https://github.com/Pasukalu/mandy-CN/releases/latest) 下载 `mandy-windows-x64.zip` 并解压到任意纯英文路径。
2. 双击运行 **`Mandy.exe`**（若 Windows SmartScreen 提示未知发布者，点击「更多信息」→「仍要运行」）。
3. 在 **“游戏副本目录”** 中选择包含 `game_scarlett_master.exe` 的文件夹。
4. 点击 **“✨ 硬件推荐设置”** 自动匹配当前硬件参数；Windows 10 用户请先点击 **“⬇ Win10 D3D12”** 下载微软 Agility SDK。
5. 点击 **“▶ 开始游戏”**（首次运行会自动转译着色器，约需 2–5 分钟，后续启动仅需数秒）。

### 方式二：本机源码编译（推荐 NVIDIA RTX 显卡用户，可启用 DLSS 与 2x–6x 帧生成）

> 受 NVIDIA 许可协议与 GPLv3 约束，公开发行包不能分发链接了 `nvsdk_ngx_d.lib` 的二进制文件；NVIDIA RTX 用户可在本机按以下步骤一键编出完整 DLSS + 帧生成版本（约 2–4 分钟）：

需预先安装 [Git](https://git-scm.com/)、[Rust](https://rustup.rs/)（rustup 会自动按 `d3d12/rust-toolchain.toml` 拉取 1.98.1 工具链）及 [Visual Studio Build Tools](https://visualstudio.microsoft.com/visual-cpp-build-tools/)（勾选「使用 C++ 的桌面开发」）：

```powershell
git clone https://github.com/Pasukalu/mandy-CN.git
cd mandy-CN

# 1.（NVIDIA RTX 显卡）从 NVIDIA 官方 GitHub 获取 DLSS + Streamline 文件（约 70 MB，不入库）
.\d3d12\scripts\get-nvidia-sdks.ps1

# 2. 编译中文启动器 Mandy.exe 以及本机专用含 DLSS 支持的 leonida.exe
.\scripts\build-launcher.ps1 -LocalDlss
```

完成后直接双击根目录的 **`Mandy.exe`** 即可启动！

> 如需自行打包不含闭源依赖的公开发行 ZIP：
> ```powershell
> .\scripts\build-launcher.ps1 -Package
> ```
> 产物位于 `target\mandy-windows-x64\` 与 `target\mandy-windows-x64.zip`。

---

## 硬件建议与游戏内快捷键

- **推荐配置**：Windows 10/11 x64（CPU 支持 AVX2）、支持 Shader Model 6.6 与 Mesh Shaders 的 DX12 显卡（推荐 12 GB+ 显存）、**32 GB 系统内存**（运行时约占 23 GB，启动前建议关闭占内存的浏览器标签页）。
- **RTX 5080 / 4080 / 4090 等 16 GB+ N 卡建议**：优先使用 **Xbox Series X 档位 + 关闭光追**（兼顾画质与帧率），配合本地编译的 DLSS 与 2x 帧生成可获得更流畅体验。

| 快捷键 | 功能 |
| :--- | :--- |
| **F1** | 游戏内图形与性能设置菜单（方向键选择，回车保存；带 `LIVE` 标记的项即时生效） |
| **F3** | 实时帧率与性能统计面板 |
| **F4** | 内置修改器菜单（角色、载具、武器、时间、天气、传送等） |
| **F9** | 保存当前帧截图（需在启动器勾选「允许 F9 截帧」） |
| **Alt + Enter** | 切换无边框全屏 / 窗口模式 |
| **Esc** | 暂停游戏并释放鼠标光标 |

---

## 开源许可与致谢

- 上游项目：[ProjectLeonida/mandy](https://github.com/ProjectLeonida/mandy)（Leonida Continued）及其致谢列表中的所有社区贡献者（详见 [README.md](README.md#credits) 与 [d3d12/README.md](d3d12/README.md)）。
- 开源协议：[GPL-3.0-or-later](LICENSE)。第三方组件保留其原有许可。
- 本仓库及发行版**不包含任何受版权保护的游戏文件、密钥或 NVIDIA 闭源二进制文件**。
