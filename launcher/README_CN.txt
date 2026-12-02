Mandy (Leonida) 简体中文版 使用说明
====================================

基于上游开源项目 ProjectLeonida/mandy（提交 8091063）制作，遵循 GPL-3.0-or-later 开源协议。
项目仓库：https://github.com/Pasukalu/mandy-CN

【合规声明】
本压缩包不包含任何受版权保护的游戏本体文件、密钥或资源，也不包含 NVIDIA 闭源 DLSS / Streamline 二进制文件。
运行需要你自有合法获取的 Xbox Series (1.0.2.1) 游戏副本。

【快速开始（无需安装 Python）】
1. 解压压缩包到任意纯英文路径（请保持目录结构完整，不要单独移动 Mandy.exe）。
2. 双击运行 Mandy.exe（若 Windows SmartScreen 提示未知发布者，点击「更多信息」→「仍要运行」）。
3. 在「游戏副本目录」点击浏览，选择包含 game_scarlett_master.exe 的文件夹。
4. 点击「✨ 硬件推荐设置」，程序会自动检测你的显卡、显存与内存并填入最优参数：
   - 若电脑同时有核显与独显（如 Ryzen 处理器配 RTX 显卡），会自动锁定独显适配器防止选错卡。
   - 推荐默认关闭光线追踪，以获得最高帧率与更低显存占用。
5. （可选，Windows 10 用户必做）点击「⬇ Win10 D3D12」下载微软 D3D12 Agility SDK。
6. （可选，NVIDIA RTX 显卡开启 DLSS / 帧生成）：
   - 受 NVIDIA 协议限制，预编译便携版不包含闭源 DLSS 库链接。
   - 如需启用 DLSS 与 RTX 40/50 帧生成，请克隆源码仓库（https://github.com/Pasukalu/mandy-CN），
     安装 Rust 与 Visual Studio Build Tools（C++ 桌面开发）后：
     在 Mandy.exe 中先点击「⬇ 获取 DLSS 组件」，再点击「⚙ 重新编译运行时」即可在本地编译出含 DLSS 支持的版本。
7. 点击「▶ 开始游戏」：首次启动会自动转译着色器（约 2–5 分钟，仅首次耗时较长）。
   建议启动前关闭占内存的浏览器/后台软件，确保可用物理内存充足（推荐 24 GB 以上可用）。

【游戏内常用快捷键】
- F1        打开 / 关闭图形与性能设置菜单（方向键选择，回车保存）
- F3        显示 / 隐藏实时帧率与性能统计面板
- F4        打开 / 关闭内置修改器菜单（无敌、天气、时间、刷车、传送等）
- F9        保存当前帧截图（需在启动器勾选「允许 F9 截帧」）
- Alt+Enter 切换无边框全屏 / 窗口模式
- Esc       暂停游戏并释放鼠标指针

【重要目录速查】
- 启动器配置：%APPDATA%\Leonida\mandy-cn-launcher.json
- 缓存与存档：%LOCALAPPDATA%\Leonida\d3d12\
- 运行日志：  %LOCALAPPDATA%\Leonida\logs\
- 帧截图：    %LOCALAPPDATA%\Leonida\captures\
