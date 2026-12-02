using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MandyLauncherCN
{
    internal static class NativeMethods
    {
        [DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        internal struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        internal static void GetMemoryGB(out double totalGB, out double availGB)
        {
            totalGB = 0;
            availGB = 0;
            try
            {
                MEMORYSTATUSEX st = new MEMORYSTATUSEX();
                st.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref st))
                {
                    totalGB = st.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    availGB = st.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                }
            }
            catch { }
        }
    }

    internal sealed class GpuInfo
    {
        public string Name;
        public double VramGB;
        public bool IsNvidia;
        public bool IsAmd;
        public bool IsIntegrated;
    }

    internal sealed class LauncherConfig
    {
        public string GameDir = "";
        public string DataDir = "";
        public string Adapter = "";
        public string Profile = "seriesx";     // seriesx | seriess
        public string Resolution = "";         // "" | 2160 | 1440 | 1080 | 720 | 540 | 480
        public string Lowest = "";             // "" | 1440 | 1080 | 720 | 540 | 480
        public string DlssMode = "";           // "" | quality | balanced | performance | ultra | off
        public string FrameGen = "auto";       // auto | off | 2 | 3 | 4 | 5 | 6 | fsr
        public string RayTracing = "off";      // off | sw | hw
        public string Aspect = "";             // "" | 21:9 | 32:9 | auto
        public string PresentScale = "";       // "" | fit | stretch
        public bool Fullscreen = false;
        public bool Precompile = true;
        public bool PrecompileAll = false;
        public bool MotionBlur = false;
        public bool Quality = false;
        public bool SmoothMotion = false;
        public bool Capture = false;
        public bool Log = false;

        private static string ConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(Path.Combine(appData, "Leonida"), "mandy-cn-launcher.json");
        }

        private static string Escape(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static string Unescape(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    if (n == 'n') sb.Append('\n');
                    else if (n == 'r') sb.Append('\r');
                    else if (n == 't') sb.Append('\t');
                    else sb.Append(n);
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }

        public void Save()
        {
            try
            {
                string path = ConfigPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendFormat("  \"game_dir\": \"{0}\",\r\n", Escape(GameDir));
                sb.AppendFormat("  \"data_dir\": \"{0}\",\r\n", Escape(DataDir));
                sb.AppendFormat("  \"adapter\": \"{0}\",\r\n", Escape(Adapter));
                sb.AppendFormat("  \"profile\": \"{0}\",\r\n", Escape(Profile));
                sb.AppendFormat("  \"resolution\": \"{0}\",\r\n", Escape(Resolution));
                sb.AppendFormat("  \"lowest\": \"{0}\",\r\n", Escape(Lowest));
                sb.AppendFormat("  \"dlss_mode\": \"{0}\",\r\n", Escape(DlssMode));
                sb.AppendFormat("  \"frame_gen\": \"{0}\",\r\n", Escape(FrameGen));
                sb.AppendFormat("  \"ray_tracing\": \"{0}\",\r\n", Escape(RayTracing));
                sb.AppendFormat("  \"aspect\": \"{0}\",\r\n", Escape(Aspect));
                sb.AppendFormat("  \"present_scale\": \"{0}\",\r\n", Escape(PresentScale));
                sb.AppendFormat("  \"fullscreen\": {0},\r\n", Fullscreen ? "true" : "false");
                sb.AppendFormat("  \"precompile\": {0},\r\n", Precompile ? "true" : "false");
                sb.AppendFormat("  \"precompile_all\": {0},\r\n", PrecompileAll ? "true" : "false");
                sb.AppendFormat("  \"motion_blur\": {0},\r\n", MotionBlur ? "true" : "false");
                sb.AppendFormat("  \"quality\": {0},\r\n", Quality ? "true" : "false");
                sb.AppendFormat("  \"smooth_motion\": {0},\r\n", SmoothMotion ? "true" : "false");
                sb.AppendFormat("  \"capture\": {0},\r\n", Capture ? "true" : "false");
                sb.AppendFormat("  \"log\": {0}\r\n", Log ? "true" : "false");
                sb.AppendLine("}");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static LauncherConfig Load()
        {
            LauncherConfig cfg = new LauncherConfig();
            try
            {
                string path = ConfigPath();
                if (!File.Exists(path)) return cfg;
                string text = File.ReadAllText(path, Encoding.UTF8);
                cfg.GameDir = ReadString(text, "game_dir", cfg.GameDir);
                cfg.DataDir = ReadString(text, "data_dir", cfg.DataDir);
                cfg.Adapter = ReadString(text, "adapter", cfg.Adapter);
                cfg.Profile = ReadString(text, "profile", cfg.Profile);
                cfg.Resolution = ReadString(text, "resolution", cfg.Resolution);
                cfg.Lowest = ReadString(text, "lowest", cfg.Lowest);
                cfg.DlssMode = ReadString(text, "dlss_mode", cfg.DlssMode);
                cfg.FrameGen = ReadString(text, "frame_gen", cfg.FrameGen);
                cfg.RayTracing = ReadString(text, "ray_tracing", cfg.RayTracing);
                cfg.Aspect = ReadString(text, "aspect", cfg.Aspect);
                cfg.PresentScale = ReadString(text, "present_scale", cfg.PresentScale);
                cfg.Fullscreen = ReadBool(text, "fullscreen", cfg.Fullscreen);
                cfg.Precompile = ReadBool(text, "precompile", cfg.Precompile);
                cfg.PrecompileAll = ReadBool(text, "precompile_all", cfg.PrecompileAll);
                cfg.MotionBlur = ReadBool(text, "motion_blur", cfg.MotionBlur);
                cfg.Quality = ReadBool(text, "quality", cfg.Quality);
                cfg.SmoothMotion = ReadBool(text, "smooth_motion", cfg.SmoothMotion);
                cfg.Capture = ReadBool(text, "capture", cfg.Capture);
                cfg.Log = ReadBool(text, "log", cfg.Log);
            }
            catch { }
            return cfg;
        }

        private static string ReadString(string json, string key, string fallback)
        {
            Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
            return m.Success ? Unescape(m.Groups[1].Value) : fallback;
        }

        private static bool ReadBool(string json, string key, bool fallback)
        {
            Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(true|false)");
            if (!m.Success) return fallback;
            return string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
        }
    }

    internal sealed class ComboItem
    {
        public string Value;
        public string Label;
        public ComboItem(string value, string label)
        {
            Value = value;
            Label = label;
        }
        public override string ToString() { return Label; }
    }

    internal sealed class MainForm : Form
    {
        private readonly string _rootDir;
        private readonly LauncherConfig _cfg;
        private readonly List<GpuInfo> _gpus = new List<GpuInfo>();
        private Process _runningProc;
        private bool _updatingUi;

        // Status labels
        private Label _lblRuntimeStatus;
        private Label _lblSdkStatus;
        private Label _lblHwStatus;

        // Path controls
        private TextBox _txtGameDir;
        private Label _lblGameCheck;
        private TextBox _txtDataDir;
        private ComboBox _cboAdapter;

        // Graphics & options
        private ComboBox _cboProfile;
        private ComboBox _cboResolution;
        private ComboBox _cboLowest;
        private ComboBox _cboDlss;
        private ComboBox _cboFrameGen;
        private ComboBox _cboRayTracing;
        private ComboBox _cboAspect;
        private ComboBox _cboPresentScale;

        private CheckBox _chkFullscreen;
        private CheckBox _chkPrecompile;
        private CheckBox _chkPrecompileAll;
        private CheckBox _chkMotionBlur;
        private CheckBox _chkQuality;
        private CheckBox _chkSmoothMotion;
        private CheckBox _chkCapture;
        private CheckBox _chkLog;

        private Label _lblHint;
        private Button _btnPlay;
        private Button _btnRecommend;
        private Button _btnGetDlss;
        private Button _btnGetD3D12;
        private Button _btnRebuild;
        private Button _btnDryRun;
        private TextBox _txtLog;

        public MainForm()
        {
            _rootDir = FindRootDir();
            _cfg = LauncherConfig.Load();
            DetectGpus();
            BuildUi();
            ApplyConfigToUi();
            RefreshStatuses();
        }

        private static string FindRootDir()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            DirectoryInfo dir = new DirectoryInfo(exeDir);
            for (int i = 0; i < 4 && dir != null; i++)
            {
                if (File.Exists(Path.Combine(dir.FullName, Path.Combine("scripts", "play-d3d12.ps1"))))
                    return dir.FullName;
                dir = dir.Parent;
            }
            return exeDir;
        }

        private string DefaultDataDir()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(local, "Leonida"), "d3d12");
        }

        private string EffectiveDataDir()
        {
            string custom = (_txtDataDir != null ? _txtDataDir.Text.Trim() : _cfg.DataDir);
            return string.IsNullOrEmpty(custom) ? DefaultDataDir() : custom;
        }

        private void DetectGpus()
        {
            _gpus.Clear();
            // 1. Try nvidia-smi for exact NVIDIA GPU name and VRAM (>4GB safe)
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("nvidia-smi", "--query-gpu=name,memory.total --format=csv,noheader,nounits");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(3000);
                        if (p.ExitCode == 0 && !string.IsNullOrEmpty(output))
                        {
                            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                            foreach (string line in lines)
                            {
                                string[] parts = line.Split(',');
                                if (parts.Length >= 2)
                                {
                                    double mib = 0;
                                    double.TryParse(parts[1].Trim(), out mib);
                                    GpuInfo g = new GpuInfo();
                                    g.Name = parts[0].Trim();
                                    g.VramGB = Math.Round(mib / 1024.0, 1);
                                    g.IsNvidia = true;
                                    g.IsAmd = false;
                                    g.IsIntegrated = false;
                                    _gpus.Add(g);
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            // 2. Fallback / supplement via registry display adapters (works without WMI)
            try
            {
                Microsoft.Win32.RegistryKey baseKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
                if (baseKey != null)
                {
                    using (baseKey)
                    {
                        foreach (string sub in baseKey.GetSubKeyNames())
                        {
                            if (sub.Length != 4) continue;
                            using (Microsoft.Win32.RegistryKey k = baseKey.OpenSubKey(sub))
                            {
                                if (k == null) continue;
                                object descObj = k.GetValue("DriverDesc");
                                if (descObj == null) continue;
                                string name = descObj.ToString().Trim();
                                if (string.IsNullOrEmpty(name)) continue;
                                bool exists = false;
                                foreach (GpuInfo existing in _gpus)
                                {
                                    if (string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase))
                                    {
                                        exists = true;
                                        break;
                                    }
                                }
                                if (exists) continue;

                                double vram = 0;
                                object qwObj = k.GetValue("HardwareInformation.qwMemorySize");
                                if (qwObj is long) vram = ((long)qwObj) / (1024.0 * 1024.0 * 1024.0);
                                else if (qwObj is ulong) vram = ((ulong)qwObj) / (1024.0 * 1024.0 * 1024.0);
                                else if (qwObj is byte[])
                                {
                                    byte[] b = (byte[])qwObj;
                                    if (b.Length >= 8) vram = BitConverter.ToUInt64(b, 0) / (1024.0 * 1024.0 * 1024.0);
                                }

                                string lower = name.ToLowerInvariant();
                                if (lower.Contains("microsoft basic") || lower.Contains("virtual") || lower.Contains("parsec"))
                                    continue;

                                GpuInfo g = new GpuInfo();
                                g.Name = name;
                                g.VramGB = Math.Round(vram, 1);
                                g.IsNvidia = lower.Contains("nvidia") || lower.Contains("geforce") || lower.Contains("rtx") || lower.Contains("gtx");
                                g.IsAmd = lower.Contains("amd") || lower.Contains("radeon");
                                g.IsIntegrated = (g.IsAmd && (lower.Contains("radeon(tm) graphics") || lower.Contains("vega") || g.VramGB <= 2.5))
                                              || lower.Contains("intel") && (lower.Contains("uhd") || lower.Contains("iris") || lower.Contains("graphics"));
                                _gpus.Add(g);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void BuildUi()
        {
            this.Text = "Mandy (Leonida) 中文启动器";
            this.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular);
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.ForeColor = Color.FromArgb(24, 28, 36);
            this.MinimumSize = new Size(920, 740);
            this.Size = new Size(960, 790);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += OnFormClosing;

            // Header panel
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 76;
            header.BackColor = Color.FromArgb(22, 27, 38);
            header.Padding = new Padding(16, 10, 16, 10);

            Label lblTitle = new Label();
            lblTitle.Text = "Mandy (Leonida) 简体中文启动器";
            lblTitle.Font = new Font("Microsoft YaHei UI", 14.5F, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, 10);

            Label lblSub = new Label();
            lblSub.Text = "基于开源项目 ProjectLeonida/mandy (D3D12 运行时) · 不含任何游戏文件或闭源二进制 · 需自有合法副本";
            lblSub.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            lblSub.ForeColor = Color.FromArgb(182, 194, 212);
            lblSub.AutoSize = true;
            lblSub.Location = new Point(18, 44);

            _lblRuntimeStatus = new Label();
            _lblRuntimeStatus.AutoSize = true;
            _lblRuntimeStatus.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
            _lblRuntimeStatus.ForeColor = Color.FromArgb(120, 224, 156);
            _lblRuntimeStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblRuntimeStatus.Location = new Point(640, 14);

            _lblSdkStatus = new Label();
            _lblSdkStatus.AutoSize = true;
            _lblSdkStatus.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
            _lblSdkStatus.ForeColor = Color.FromArgb(255, 206, 115);
            _lblSdkStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblSdkStatus.Location = new Point(640, 38);

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            header.Controls.Add(_lblRuntimeStatus);
            header.Controls.Add(_lblSdkStatus);
            header.Resize += delegate
            {
                _lblRuntimeStatus.Left = header.ClientSize.Width - _lblRuntimeStatus.Width - 18;
                _lblSdkStatus.Left = header.ClientSize.Width - _lblSdkStatus.Width - 18;
            };

            // Main container
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(14, 10, 14, 10);
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // Paths
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // Graphics
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // Actions
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Log
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // Footer

            // 1. Paths group
            GroupBox grpPaths = new GroupBox();
            grpPaths.Text = "路径与显卡配置";
            grpPaths.Dock = DockStyle.Top;
            grpPaths.AutoSize = true;
            grpPaths.Padding = new Padding(10, 6, 10, 8);

            TableLayoutPanel pathGrid = new TableLayoutPanel();
            pathGrid.Dock = DockStyle.Fill;
            pathGrid.AutoSize = true;
            pathGrid.ColumnCount = 4;
            pathGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            pathGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pathGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            pathGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));

            _txtGameDir = new TextBox();
            _txtGameDir.Dock = DockStyle.Fill;
            _txtGameDir.TextChanged += delegate { UpdateGameCheck(); };

            Button btnBrowseGame = new Button();
            btnBrowseGame.Text = "浏览...";
            btnBrowseGame.Dock = DockStyle.Fill;
            btnBrowseGame.Click += delegate { BrowseFolder(_txtGameDir, "选择游戏目录（包含 game_scarlett_master.exe 的文件夹）"); };

            _lblGameCheck = new Label();
            _lblGameCheck.Dock = DockStyle.Fill;
            _lblGameCheck.TextAlign = ContentAlignment.MiddleLeft;
            _lblGameCheck.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);

            _txtDataDir = new TextBox();
            _txtDataDir.Dock = DockStyle.Fill;

            Button btnBrowseData = new Button();
            btnBrowseData.Text = "浏览...";
            btnBrowseData.Dock = DockStyle.Fill;
            btnBrowseData.Click += delegate { BrowseFolder(_txtDataDir, "选择缓存与存档目录（留空则使用默认路径）"); };

            Label lblDataHint = new Label();
            lblDataHint.Text = "留空使用默认缓存目录";
            lblDataHint.Dock = DockStyle.Fill;
            lblDataHint.TextAlign = ContentAlignment.MiddleLeft;
            lblDataHint.ForeColor = Color.FromArgb(100, 110, 125);
            lblDataHint.Font = new Font("Microsoft YaHei UI", 8.5F);

            _cboAdapter = new ComboBox();
            _cboAdapter.Dock = DockStyle.Fill;
            _cboAdapter.DropDownStyle = ComboBoxStyle.DropDown;
            _cboAdapter.Items.Add("");
            foreach (GpuInfo g in _gpus)
            {
                if (!g.IsIntegrated) _cboAdapter.Items.Add(ShortAdapterName(g.Name));
            }

            _lblHwStatus = new Label();
            _lblHwStatus.Dock = DockStyle.Fill;
            _lblHwStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblHwStatus.ForeColor = Color.FromArgb(55, 85, 130);
            _lblHwStatus.Font = new Font("Microsoft YaHei UI", 8.5F);

            AddPathRow(pathGrid, 0, "游戏副本目录：", _txtGameDir, btnBrowseGame, _lblGameCheck);
            AddPathRow(pathGrid, 1, "缓存/存档目录：", _txtDataDir, btnBrowseData, lblDataHint);
            AddPathRow(pathGrid, 2, "指定显卡(-Adapter)：", _cboAdapter, MakeButton("检测", delegate { DetectGpus(); RefreshStatuses(); }), _lblHwStatus);
            grpPaths.Controls.Add(pathGrid);

            // 2. Graphics & switches group
            GroupBox grpOpts = new GroupBox();
            grpOpts.Text = "画面、DLSS 与性能参数（对应 scripts\\play-d3d12.ps1）";
            grpOpts.Dock = DockStyle.Top;
            grpOpts.AutoSize = true;
            grpOpts.Padding = new Padding(10, 6, 10, 8);

            TableLayoutPanel optGrid = new TableLayoutPanel();
            optGrid.Dock = DockStyle.Fill;
            optGrid.AutoSize = true;
            optGrid.ColumnCount = 4;
            optGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            optGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            optGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            optGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _cboProfile = MakeCombo(new[] {
                new ComboItem("seriesx", "Xbox Series X（默认 1080–1440p）"),
                new ComboItem("seriess", "Xbox Series S（轻量 720p→1080p）")
            });
            _cboResolution = MakeCombo(new[] {
                new ComboItem("", "动态分辨率（默认推荐）"),
                new ComboItem("2160", "固定 2160p (4K)"),
                new ComboItem("1440", "固定 1440p (2K)"),
                new ComboItem("1080", "固定 1080p"),
                new ComboItem("720", "固定 720p"),
                new ComboItem("540", "固定 540p"),
                new ComboItem("480", "固定 480p")
            });
            _cboLowest = MakeCombo(new[] {
                new ComboItem("", "默认下限（Series X 为 1080p）"),
                new ComboItem("1440", "最低 1440p"),
                new ComboItem("1080", "最低 1080p"),
                new ComboItem("720", "最低 720p（更流畅）"),
                new ComboItem("540", "最低 540p"),
                new ComboItem("480", "最低 480p")
            });
            _cboDlss = MakeCombo(new[] {
                new ComboItem("", "默认（遵循主机配置）"),
                new ComboItem("quality", "DLSS 质量 (Quality)"),
                new ComboItem("balanced", "DLSS 平衡 (Balanced)"),
                new ComboItem("performance", "DLSS 性能 (Performance)"),
                new ComboItem("ultra", "DLSS 超高性能 (Ultra)"),
                new ComboItem("off", "关闭 DLSS (-NoDlss)")
            });
            _cboFrameGen = MakeCombo(new[] {
                new ComboItem("auto", "默认（RTX 40/50 自动 2x）"),
                new ComboItem("off", "关闭帧生成 (-NoFrameGen)"),
                new ComboItem("2", "DLSS 帧生成 2x"),
                new ComboItem("3", "DLSS 多帧生成 3x"),
                new ComboItem("4", "DLSS 多帧生成 4x"),
                new ComboItem("5", "DLSS 多帧生成 5x"),
                new ComboItem("6", "DLSS 多帧生成 6x"),
                new ComboItem("fsr", "AMD FSR 3 帧生成 2x (RTX 20/30)")
            });
            _cboRayTracing = MakeCombo(new[] {
                new ComboItem("off", "关闭光追（推荐，帧率最高）"),
                new ComboItem("sw", "开启软件光追 (-RayTracing，较慢)"),
                new ComboItem("hw", "硬件光追实验性 (-HardwareRT)")
            });
            _cboAspect = MakeCombo(new[] {
                new ComboItem("", "16:9（默认）"),
                new ComboItem("21:9", "21:9 超宽屏"),
                new ComboItem("32:9", "32:9 带鱼屏"),
                new ComboItem("auto", "自适应显示器比例 (auto)")
            });
            _cboPresentScale = MakeCombo(new[] {
                new ComboItem("", "默认"),
                new ComboItem("fit", "居中留黑边 (fit)"),
                new ComboItem("stretch", "拉伸填满 (stretch)")
            });

            _cboDlss.SelectedIndexChanged += OnOptionChanged;
            _cboResolution.SelectedIndexChanged += OnOptionChanged;
            _cboLowest.SelectedIndexChanged += OnOptionChanged;
            _cboRayTracing.SelectedIndexChanged += OnOptionChanged;
            _cboFrameGen.SelectedIndexChanged += OnOptionChanged;

            AddOptPair(optGrid, 0, "主机档位：", _cboProfile, "光线追踪：", _cboRayTracing);
            AddOptPair(optGrid, 1, "DLSS 超分：", _cboDlss, "帧生成：", _cboFrameGen);
            AddOptPair(optGrid, 2, "固定分辨率：", _cboResolution, "动态分辨率下限：", _cboLowest);
            AddOptPair(optGrid, 3, "窗口比例：", _cboAspect, "异形屏缩放：", _cboPresentScale);

            FlowLayoutPanel chkPanel = new FlowLayoutPanel();
            chkPanel.Dock = DockStyle.Fill;
            chkPanel.AutoSize = true;
            chkPanel.WrapContents = true;
            chkPanel.Margin = new Padding(0, 6, 0, 2);

            _chkFullscreen = MakeCheck("无边框全屏");
            _chkPrecompile = MakeCheck("启动前预编译着色器（推荐）");
            _chkPrecompileAll = MakeCheck("预编译全部管线（首次耗时久）");
            _chkMotionBlur = MakeCheck("开启运动模糊");
            _chkQuality = MakeCheck("高质量模式（略降帧）");
            _chkSmoothMotion = MakeCheck("Smooth Motion（实验性）");
            _chkCapture = MakeCheck("允许 F9 截帧");
            _chkLog = MakeCheck("保存运行日志到文件");

            _chkPrecompileAll.CheckedChanged += delegate
            {
                if (_chkPrecompileAll.Checked && !_chkPrecompile.Checked) _chkPrecompile.Checked = true;
            };
            _chkPrecompile.CheckedChanged += delegate
            {
                if (!_chkPrecompile.Checked && _chkPrecompileAll.Checked) _chkPrecompileAll.Checked = false;
            };

            chkPanel.Controls.AddRange(new Control[] {
                _chkFullscreen, _chkPrecompile, _chkPrecompileAll, _chkMotionBlur,
                _chkQuality, _chkSmoothMotion, _chkCapture, _chkLog
            });
            optGrid.Controls.Add(chkPanel, 0, 4);
            optGrid.SetColumnSpan(chkPanel, 4);

            _lblHint = new Label();
            _lblHint.Dock = DockStyle.Fill;
            _lblHint.AutoSize = true;
            _lblHint.ForeColor = Color.FromArgb(176, 92, 0);
            _lblHint.Font = new Font("Microsoft YaHei UI", 8.5F);
            _lblHint.Margin = new Padding(2, 4, 2, 0);
            _lblHint.Text = "提示：若本机同时有核显与独显，请务必在“指定显卡”填写独显型号（如 5080）；开启光追时将自动禁用帧生成。";
            optGrid.Controls.Add(_lblHint, 0, 5);
            optGrid.SetColumnSpan(_lblHint, 4);

            grpOpts.Controls.Add(optGrid);

            // 3. Action bar
            FlowLayoutPanel actBar = new FlowLayoutPanel();
            actBar.Dock = DockStyle.Top;
            actBar.AutoSize = true;
            actBar.WrapContents = true;
            actBar.Padding = new Padding(0, 6, 0, 4);

            _btnPlay = new Button();
            _btnPlay.Text = "▶ 开始游戏";
            _btnPlay.Width = 145;
            _btnPlay.Height = 38;
            _btnPlay.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
            _btnPlay.BackColor = Color.FromArgb(228, 72, 108);
            _btnPlay.ForeColor = Color.White;
            _btnPlay.FlatStyle = FlatStyle.Flat;
            _btnPlay.FlatAppearance.BorderSize = 0;
            _btnPlay.Click += OnPlayOrStopClick;

            _btnRecommend = MakeActionButton("✨ 硬件推荐设置", 128, OnRecommendClick);
            _btnGetDlss = MakeActionButton("⬇ 获取 DLSS 组件", 136, OnGetDlssClick);
            _btnGetD3D12 = MakeActionButton("⬇ Win10 D3D12", 118, OnGetD3D12Click);
            _btnRebuild = MakeActionButton("⚙ 重新编译运行时", 132, OnRebuildClick);
            _btnDryRun = MakeActionButton("🔍 预览参数", 98, OnDryRunClick);
            Button btnOpenData = MakeActionButton("📂 数据/存档", 104, delegate { OpenFolder(EffectiveDataDir()); });
            Button btnOpenLogs = MakeActionButton("📂 日志目录", 96, delegate
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                OpenFolder(Path.Combine(Path.Combine(local, "Leonida"), "logs"));
            });

            actBar.Controls.AddRange(new Control[] {
                _btnPlay, _btnRecommend, _btnGetDlss, _btnGetD3D12, _btnRebuild, _btnDryRun, btnOpenData, btnOpenLogs
            });

            // 4. Live output log
            GroupBox grpLog = new GroupBox();
            grpLog.Text = "运行日志与输出";
            grpLog.Dock = DockStyle.Fill;
            grpLog.Padding = new Padding(8, 4, 8, 8);

            _txtLog = new TextBox();
            _txtLog.Dock = DockStyle.Fill;
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Both;
            _txtLog.WordWrap = false;
            _txtLog.BackColor = Color.FromArgb(18, 20, 26);
            _txtLog.ForeColor = Color.FromArgb(220, 226, 236);
            _txtLog.Font = new Font("Consolas", 9.0F);
            grpLog.Controls.Add(_txtLog);

            // 5. Footer
            Label lblFooter = new Label();
            lblFooter.Dock = DockStyle.Bottom;
            lblFooter.AutoSize = true;
            lblFooter.Padding = new Padding(2, 4, 2, 0);
            lblFooter.ForeColor = Color.FromArgb(95, 104, 118);
            lblFooter.Font = new Font("Microsoft YaHei UI", 8.5F);
            lblFooter.Text = "游戏内快捷键：F1 图形设置菜单 · F3 帧率统计面板 · F4 修改器菜单 · F9 截帧 · Alt+Enter 切换全屏 · 仓库：github.com/Pasukalu/mandy-CN";

            root.Controls.Add(grpPaths, 0, 0);
            root.Controls.Add(grpOpts, 0, 1);
            root.Controls.Add(actBar, 0, 2);
            root.Controls.Add(grpLog, 0, 3);
            root.Controls.Add(lblFooter, 0, 4);

            this.Controls.Add(root);
            this.Controls.Add(header);
        }

        private static void AddPathRow(TableLayoutPanel grid, int row, string label, Control input, Control btn, Control status)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleRight;
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(input, 1, row);
            grid.Controls.Add(btn, 2, row);
            grid.Controls.Add(status, 3, row);
        }

        private static void AddOptPair(TableLayoutPanel grid, int row, string l1, Control c1, string l2, Control c2)
        {
            Label a = new Label();
            a.Text = l1;
            a.Dock = DockStyle.Fill;
            a.TextAlign = ContentAlignment.MiddleRight;
            Label b = new Label();
            b.Text = l2;
            b.Dock = DockStyle.Fill;
            b.TextAlign = ContentAlignment.MiddleRight;
            grid.Controls.Add(a, 0, row);
            grid.Controls.Add(c1, 1, row);
            grid.Controls.Add(b, 2, row);
            grid.Controls.Add(c2, 3, row);
        }

        private static ComboBox MakeCombo(ComboItem[] items)
        {
            ComboBox cb = new ComboBox();
            cb.Dock = DockStyle.Fill;
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.Items.AddRange(items);
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
            return cb;
        }

        private static CheckBox MakeCheck(string text)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.AutoSize = true;
            cb.Margin = new Padding(4, 3, 12, 3);
            return cb;
        }

        private static Button MakeButton(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Dock = DockStyle.Fill;
            b.Click += onClick;
            return b;
        }

        private static Button MakeActionButton(string text, int width, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Width = width;
            b.Height = 38;
            b.Margin = new Padding(6, 3, 0, 3);
            b.Click += onClick;
            return b;
        }

        private static string GetComboVal(ComboBox cb)
        {
            ComboItem item = cb.SelectedItem as ComboItem;
            return item != null ? item.Value : "";
        }

        private static void SetComboVal(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                ComboItem item = cb.Items[i] as ComboItem;
                if (item != null && string.Equals(item.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private static string ShortAdapterName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "";
            Match m = Regex.Match(fullName, @"(RTX\s*\d{4}(?:\s*(?:Ti|SUPER|Laptop))?|GTX\s*\d{4}(?:\s*Ti)?|RX\s*\d{4}(?:\s*(?:XTX|XT|GRE))?)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Trim();
            return fullName.Length > 32 ? fullName.Substring(0, 32).Trim() : fullName;
        }

        private void ApplyConfigToUi()
        {
            _updatingUi = true;
            try
            {
                _txtGameDir.Text = _cfg.GameDir;
                _txtDataDir.Text = _cfg.DataDir;
                _cboAdapter.Text = _cfg.Adapter;
                SetComboVal(_cboProfile, _cfg.Profile);
                SetComboVal(_cboResolution, _cfg.Resolution);
                SetComboVal(_cboLowest, _cfg.Lowest);
                SetComboVal(_cboDlss, _cfg.DlssMode);
                SetComboVal(_cboFrameGen, _cfg.FrameGen);
                SetComboVal(_cboRayTracing, _cfg.RayTracing);
                SetComboVal(_cboAspect, _cfg.Aspect);
                SetComboVal(_cboPresentScale, _cfg.PresentScale);
                _chkFullscreen.Checked = _cfg.Fullscreen;
                _chkPrecompile.Checked = _cfg.Precompile;
                _chkPrecompileAll.Checked = _cfg.PrecompileAll;
                _chkMotionBlur.Checked = _cfg.MotionBlur;
                _chkQuality.Checked = _cfg.Quality;
                _chkSmoothMotion.Checked = _cfg.SmoothMotion;
                _chkCapture.Checked = _cfg.Capture;
                _chkLog.Checked = _cfg.Log;
            }
            finally
            {
                _updatingUi = false;
            }
            UpdateGameCheck();
        }

        private void ReadUiToConfig()
        {
            _cfg.GameDir = _txtGameDir.Text.Trim();
            _cfg.DataDir = _txtDataDir.Text.Trim();
            _cfg.Adapter = _cboAdapter.Text.Trim();
            _cfg.Profile = GetComboVal(_cboProfile);
            _cfg.Resolution = GetComboVal(_cboResolution);
            _cfg.Lowest = GetComboVal(_cboLowest);
            _cfg.DlssMode = GetComboVal(_cboDlss);
            _cfg.FrameGen = GetComboVal(_cboFrameGen);
            _cfg.RayTracing = GetComboVal(_cboRayTracing);
            _cfg.Aspect = GetComboVal(_cboAspect);
            _cfg.PresentScale = GetComboVal(_cboPresentScale);
            _cfg.Fullscreen = _chkFullscreen.Checked;
            _cfg.Precompile = _chkPrecompile.Checked;
            _cfg.PrecompileAll = _chkPrecompileAll.Checked;
            _cfg.MotionBlur = _chkMotionBlur.Checked;
            _cfg.Quality = _chkQuality.Checked;
            _cfg.SmoothMotion = _chkSmoothMotion.Checked;
            _cfg.Capture = _chkCapture.Checked;
            _cfg.Log = _chkLog.Checked;
        }

        private void OnOptionChanged(object sender, EventArgs e)
        {
            if (_updatingUi) return;
            _updatingUi = true;
            try
            {
                string rt = GetComboVal(_cboRayTracing);
                string fg = GetComboVal(_cboFrameGen);
                string dlss = GetComboVal(_cboDlss);
                string res = GetComboVal(_cboResolution);
                string low = GetComboVal(_cboLowest);

                if (rt != "off" && fg != "off")
                {
                    SetComboVal(_cboFrameGen, "off");
                    _lblHint.Text = "提示：光追与帧生成同时开启会导致白屏，已自动关闭帧生成。";
                }
                else if (sender == _cboDlss && dlss != "" && dlss != "off" && (res != "" || low != ""))
                {
                    SetComboVal(_cboResolution, "");
                    SetComboVal(_cboLowest, "");
                    _lblHint.Text = "提示：选择具体 DLSS 档位时渲染分辨率由 DLSS 控制，已自动清空固定/动态分辨率选项。";
                }
                else if (sender == _cboResolution && res != "")
                {
                    if (low != "") SetComboVal(_cboLowest, "");
                    if (dlss != "" && dlss != "off") SetComboVal(_cboDlss, "");
                    _lblHint.Text = "提示：固定分辨率与动态分辨率下限/DLSS 档位互斥，已自动调整冲突项。";
                }
                else if (sender == _cboLowest && low != "")
                {
                    if (res != "") SetComboVal(_cboResolution, "");
                    if (dlss != "" && dlss != "off") SetComboVal(_cboDlss, "");
                    _lblHint.Text = "提示：动态分辨率下限已生效（Series X 默认在 1080–1440p 间动态调节）。";
                }
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private void UpdateGameCheck()
        {
            string dir = _txtGameDir.Text.Trim();
            if (string.IsNullOrEmpty(dir))
            {
                _lblGameCheck.Text = "未选择目录";
                _lblGameCheck.ForeColor = Color.FromArgb(140, 145, 155);
            }
            else if (File.Exists(Path.Combine(dir, "game_scarlett_master.exe")))
            {
                _lblGameCheck.Text = "✓ 已识别游戏目录";
                _lblGameCheck.ForeColor = Color.FromArgb(24, 138, 66);
            }
            else
            {
                _lblGameCheck.Text = "✗ 缺少 game_scarlett_master.exe";
                _lblGameCheck.ForeColor = Color.FromArgb(196, 48, 48);
            }
        }

        private void RefreshStatuses()
        {
            string leonidaExe = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("target", Path.Combine("diag", "leonida.exe"))));
            string builtWith = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("target", Path.Combine("diag", "built-with.txt"))));
            if (File.Exists(leonidaExe))
            {
                bool hasDlss = false;
                try { hasDlss = File.Exists(builtWith) && File.ReadAllText(builtWith).IndexOf("dlss", StringComparison.OrdinalIgnoreCase) >= 0; } catch { }
                _lblRuntimeStatus.Text = hasDlss ? "● 运行时已就绪（含 DLSS）" : "● 运行时已就绪（基础版）";
                _lblRuntimeStatus.ForeColor = Color.FromArgb(120, 224, 156);
            }
            else
            {
                _lblRuntimeStatus.Text = "○ 运行时未编译（首次启动将自动编译）";
                _lblRuntimeStatus.ForeColor = Color.FromArgb(255, 206, 115);
            }

            string dlssDll = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("nvidia-sdk", Path.Combine("DLSS", Path.Combine("lib", Path.Combine("Windows_x86_64", Path.Combine("rel", "nvngx_dlss.dll")))))));
            string slDll = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("nvidia-sdk", Path.Combine("Streamline", Path.Combine("bin", Path.Combine("x64", "sl.interposer.dll"))))));
            if (File.Exists(dlssDll) && File.Exists(slDll))
            {
                _lblSdkStatus.Text = "● NVIDIA DLSS + 帧生成组件已就绪";
                _lblSdkStatus.ForeColor = Color.FromArgb(120, 224, 156);
            }
            else if (File.Exists(dlssDll))
            {
                _lblSdkStatus.Text = "● NVIDIA DLSS 已就绪（缺少帧生成组件）";
                _lblSdkStatus.ForeColor = Color.FromArgb(255, 206, 115);
            }
            else
            {
                _lblSdkStatus.Text = "○ 未检测到 NVIDIA DLSS 组件（可点击下方获取）";
                _lblSdkStatus.ForeColor = Color.FromArgb(255, 196, 110);
            }

            double totalRam, availRam;
            NativeMethods.GetMemoryGB(out totalRam, out availRam);
            GpuInfo primary = PickPrimaryGpu();
            if (primary != null)
            {
                _lblHwStatus.Text = string.Format("{0} ({1:0.#}G)", ShortAdapterName(primary.Name), primary.VramGB);
            }
            else
            {
                _lblHwStatus.Text = string.Format("内存 {0:0}G", totalRam);
            }
        }

        private GpuInfo PickPrimaryGpu()
        {
            GpuInfo best = null;
            foreach (GpuInfo g in _gpus)
            {
                if (!g.IsIntegrated && (best == null || g.VramGB > best.VramGB))
                    best = g;
            }
            if (best == null && _gpus.Count > 0) best = _gpus[0];
            return best;
        }

        private bool HasIntegratedGpu()
        {
            foreach (GpuInfo g in _gpus)
                if (g.IsIntegrated) return true;
            return false;
        }

        private void OnRecommendClick(object sender, EventArgs e)
        {
            DetectGpus();
            double totalRam, availRam;
            NativeMethods.GetMemoryGB(out totalRam, out availRam);
            GpuInfo gpu = PickPrimaryGpu();

            _updatingUi = true;
            StringBuilder msg = new StringBuilder();
            msg.AppendLine("已根据本机硬件检测结果应用推荐配置：\r\n");
            try
            {
                SetComboVal(_cboRayTracing, "off");
                _chkPrecompile.Checked = true;
                _chkPrecompileAll.Checked = false;
                _chkMotionBlur.Checked = false;
                _chkSmoothMotion.Checked = false;
                _chkQuality.Checked = false;

                if (gpu != null)
                {
                    msg.AppendFormat("• 显卡：{0}（约 {1:0.#} GB 显存）\r\n", gpu.Name, gpu.VramGB);
                    if (HasIntegratedGpu() && !gpu.IsIntegrated)
                    {
                        string shortName = ShortAdapterName(gpu.Name);
                        _cboAdapter.Text = shortName;
                        msg.AppendFormat("• 检测到核显并存：已自动锁定 -Adapter \"{0}\"，防止默认选错核显。\r\n", shortName);
                    }

                    if (gpu.IsNvidia)
                    {
                        bool is40or50 = Regex.IsMatch(gpu.Name, @"RTX\s*(40|50)\d\d", RegexOptions.IgnoreCase);
                        if (gpu.VramGB >= 11.5)
                        {
                            SetComboVal(_cboProfile, "seriesx");
                            SetComboVal(_cboResolution, "");
                            SetComboVal(_cboLowest, "");
                            SetComboVal(_cboDlss, "");
                            SetComboVal(_cboFrameGen, is40or50 ? "auto" : "off");
                            msg.AppendLine("• 主机档位：Xbox Series X（默认 1080–1440p 动态分辨率）");
                            msg.AppendLine("• 光线追踪：关闭（推荐，显存占用低且帧率最佳）");
                            msg.AppendLine(is40or50
                                ? "• 帧生成：RTX 40/50 显卡默认开启 2x DLSS 帧生成（需先点击「获取 DLSS 组件」并重新编译运行时）"
                                : "• 帧生成：关闭（RTX 20/30 可选 AMD FSR 3 帧生成）");
                        }
                        else
                        {
                            SetComboVal(_cboProfile, "seriess");
                            SetComboVal(_cboResolution, "");
                            SetComboVal(_cboLowest, "");
                            SetComboVal(_cboDlss, "balanced");
                            SetComboVal(_cboFrameGen, is40or50 ? "2" : "off");
                            msg.AppendLine("• 显存低于 12 GB：已推荐 Xbox Series S 轻量档位 + DLSS 平衡。");
                        }
                    }
                    else
                    {
                        SetComboVal(_cboProfile, gpu.VramGB >= 11.5 ? "seriesx" : "seriess");
                        SetComboVal(_cboDlss, "off");
                        SetComboVal(_cboFrameGen, "off");
                        SetComboVal(_cboResolution, "");
                        SetComboVal(_cboLowest, gpu.VramGB >= 11.5 ? "1080" : "720");
                        msg.AppendLine("• 非 NVIDIA 显卡：已关闭 DLSS，启用游戏原生动态分辨率与超分。");
                    }
                }
                else
                {
                    SetComboVal(_cboProfile, "seriesx");
                    msg.AppendLine("• 未能识别独显型号，已恢复为 Series X 通用推荐设置。");
                }

                msg.AppendFormat("\r\n• 系统内存：共 {0:0.#} GB（当前空闲 {1:0.#} GB）", totalRam, availRam);
                if (availRam > 0 && availRam < 18.0)
                {
                    msg.AppendLine("\r\n⚠ 提醒：Mandy 运行约需 23 GB 内存，建议启动前关闭占用内存较大的浏览器或后台程序！");
                }
            }
            finally
            {
                _updatingUi = false;
            }
            ReadUiToConfig();
            _cfg.Save();
            RefreshStatuses();
            MessageBox.Show(this, msg.ToString(), "硬件推荐设置", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private string BuildPlayArgs(bool dryRun)
        {
            ReadUiToConfig();
            _cfg.Save();

            string script = Path.Combine(_rootDir, Path.Combine("scripts", "play-d3d12.ps1"));
            List<string> args = new List<string>();
            args.Add("-NoProfile");
            args.Add("-ExecutionPolicy");
            args.Add("Bypass");
            args.Add("-File");
            args.Add(Quote(script));
            args.Add("-Game");
            args.Add(Quote(_cfg.GameDir));
            if (!string.IsNullOrEmpty(_cfg.DataDir))
            {
                args.Add("-Data");
                args.Add(Quote(_cfg.DataDir));
            }
            if (_cfg.Profile == "seriess") args.Add("-SeriesS");
            if (!string.IsNullOrEmpty(_cfg.Adapter)) { args.Add("-Adapter"); args.Add(Quote(_cfg.Adapter)); }

            if (_cfg.DlssMode == "off")
            {
                args.Add("-NoDlss");
            }
            else if (!string.IsNullOrEmpty(_cfg.DlssMode))
            {
                args.Add("-Dlss");
                args.Add(_cfg.DlssMode);
            }

            if (string.IsNullOrEmpty(_cfg.DlssMode) || _cfg.DlssMode == "off")
            {
                if (!string.IsNullOrEmpty(_cfg.Resolution)) { args.Add("-Resolution"); args.Add(_cfg.Resolution); }
                else if (!string.IsNullOrEmpty(_cfg.Lowest)) { args.Add("-Lowest"); args.Add(_cfg.Lowest); }
            }

            if (_cfg.RayTracing == "sw")
            {
                args.Add("-RayTracing");
                args.Add("-NoFrameGen");
            }
            else if (_cfg.RayTracing == "hw")
            {
                args.Add("-HardwareRT");
                args.Add("-NoFrameGen");
            }
            else
            {
                if (_cfg.FrameGen == "off") args.Add("-NoFrameGen");
                else if (_cfg.FrameGen == "fsr") args.Add("-FsrFrameGen");
                else if (_cfg.FrameGen == "2" || _cfg.FrameGen == "3" || _cfg.FrameGen == "4" || _cfg.FrameGen == "5" || _cfg.FrameGen == "6")
                {
                    args.Add("-FrameGen");
                    args.Add(_cfg.FrameGen);
                }
            }

            if (!string.IsNullOrEmpty(_cfg.Aspect)) { args.Add("-Aspect"); args.Add(Quote(_cfg.Aspect)); }
            if (!string.IsNullOrEmpty(_cfg.PresentScale)) { args.Add("-PresentScale"); args.Add(_cfg.PresentScale); }
            if (_cfg.Fullscreen) args.Add("-Fullscreen");
            if (!_cfg.Precompile) args.Add("-NoPrecompile");
            if (_cfg.PrecompileAll) args.Add("-PrecompileAll");
            if (_cfg.MotionBlur) args.Add("-MotionBlur");
            if (_cfg.Quality) args.Add("-Quality");
            if (_cfg.SmoothMotion) args.Add("-SmoothMotion");
            if (_cfg.Capture) args.Add("-Capture");
            if (_cfg.Log) args.Add("-Log");
            if (dryRun) args.Add("-DryRun");

            return string.Join(" ", args.ToArray());
        }

        private static string Quote(string s)
        {
            if (string.IsNullOrEmpty(s)) return "\"\"";
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }

        private bool ValidateGameDir()
        {
            string dir = _txtGameDir.Text.Trim();
            if (string.IsNullOrEmpty(dir) || !File.Exists(Path.Combine(dir, "game_scarlett_master.exe")))
            {
                MessageBox.Show(this,
                    "请先选择包含 game_scarlett_master.exe 的游戏副本目录。\r\n\r\n本启动器不包含任何游戏文件，运行需要你自有合法获取的 Xbox Series 游戏副本。",
                    "未找到游戏目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void OnPlayOrStopClick(object sender, EventArgs e)
        {
            if (_runningProc != null && !_runningProc.HasExited)
            {
                if (MessageBox.Show(this, "确定要强行结束当前运行中的进程吗？", "停止运行", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    KillRunningTree();
                }
                return;
            }

            if (!ValidateGameDir()) return;

            double totalRam, availRam;
            NativeMethods.GetMemoryGB(out totalRam, out availRam);
            if (availRam > 0 && availRam < 14.0)
            {
                DialogResult r = MessageBox.Show(this,
                    string.Format("检测到本机当前可用物理内存仅剩 {0:0.#} GB（总内存 {1:0.#} GB）。\r\nMandy 运行通常需要 20–25 GB 内存，内存不足可能导致加载中断或闪退。\r\n\r\n建议先关闭浏览器等占内存程序，是否仍要立即启动？", availRam, totalRam),
                    "可用内存偏低提醒", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            StartPowerShell(BuildPlayArgs(false), "启动 Mandy 运行时");
        }

        private void OnDryRunClick(object sender, EventArgs e)
        {
            if (!ValidateGameDir()) return;
            StartPowerShell(BuildPlayArgs(true), "预览启动参数 (-DryRun)");
        }

        private void OnGetDlssClick(object sender, EventArgs e)
        {
            string script = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("scripts", "get-nvidia-sdks.ps1")));
            if (!File.Exists(script))
            {
                MessageBox.Show(this, "找不到脚本：" + script, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            DialogResult r = MessageBox.Show(this,
                "即将从 NVIDIA 官方 GitHub 下载 DLSS 与 Streamline 帧生成组件（约 70 MB）到 d3d12\\nvidia-sdk\\ 目录。\r\n这些文件受 NVIDIA 许可协议约束，不包含在本开源仓库中。\r\n\r\n是否开始下载？",
                "获取 NVIDIA DLSS 组件", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (r != DialogResult.Yes) return;
            StartPowerShell("-NoProfile -ExecutionPolicy Bypass -File " + Quote(script), "下载 NVIDIA DLSS / Streamline 组件");
        }

        private void OnGetD3D12Click(object sender, EventArgs e)
        {
            string script = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("scripts", "get-d3d12.ps1")));
            if (!File.Exists(script))
            {
                MessageBox.Show(this, "找不到脚本：" + script, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            StartPowerShell("-NoProfile -ExecutionPolicy Bypass -File " + Quote(script), "下载 Windows 10 D3D12 Agility SDK");
        }

        private void OnRebuildClick(object sender, EventArgs e)
        {
            string script = Path.Combine(_rootDir, Path.Combine("d3d12", Path.Combine("scripts", "build-nvidia.ps1")));
            if (!File.Exists(script))
            {
                MessageBox.Show(this, "找不到编译脚本：" + script + "\r\n（独立便携发行包需在源码仓库中重新编译）", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            StartPowerShell("-NoProfile -ExecutionPolicy Bypass -File " + Quote(script), "编译 Mandy D3D12 运行时");
        }

        private void StartPowerShell(string arguments, string title)
        {
            if (_runningProc != null && !_runningProc.HasExited)
            {
                MessageBox.Show(this, "已有任务正在运行，请先等待完成或点击停止。", "任务运行中", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AppendLog("============================================================");
            AppendLog(string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, title));
            AppendLog("powershell.exe " + arguments);
            AppendLog("============================================================");

            SetBusyState(true);

            Thread worker = new Thread((ThreadStart)delegate
            {
                int exitCode = -1;
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", arguments);
                    psi.WorkingDirectory = _rootDir;
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;

                    Process p = new Process();
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs ev)
                    {
                        if (ev.Data != null) AppendLog(ev.Data);
                    };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev)
                    {
                        if (ev.Data != null) AppendLog("[STDERR] " + ev.Data);
                    };

                    _runningProc = p;
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                }
                catch (Exception ex)
                {
                    AppendLog("[异常] " + ex.Message);
                }
                finally
                {
                    _runningProc = null;
                    AppendLog(string.Format("[{0:HH:mm:ss}] 任务结束，退出码：{1}", DateTime.Now, exitCode));
                    BeginInvoke((MethodInvoker)delegate
                    {
                        SetBusyState(false);
                        RefreshStatuses();
                    });
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void KillRunningTree()
        {
            Process p = _runningProc;
            if (p == null) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("taskkill.exe", "/T /F /PID " + p.Id);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch { }
        }

        private void SetBusyState(bool busy)
        {
            _btnPlay.Text = busy ? "■ 停止运行" : "▶ 开始游戏";
            _btnPlay.BackColor = busy ? Color.FromArgb(186, 46, 46) : Color.FromArgb(228, 72, 108);
            _btnRecommend.Enabled = !busy;
            _btnGetDlss.Enabled = !busy;
            _btnGetD3D12.Enabled = !busy;
            _btnRebuild.Enabled = !busy;
            _btnDryRun.Enabled = !busy;
        }

        private void AppendLog(string line)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke((MethodInvoker)delegate { AppendLog(line); }); } catch { }
                return;
            }
            _txtLog.AppendText(line + "\r\n");
        }

        private void BrowseFolder(TextBox target, string description)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = description;
                if (!string.IsNullOrEmpty(target.Text) && Directory.Exists(target.Text))
                    dlg.SelectedPath = target.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    target.Text = dlg.SelectedPath;
                    ReadUiToConfig();
                    _cfg.Save();
                }
            }
        }

        private void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start("explorer.exe", Quote(path));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开目录：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            ReadUiToConfig();
            _cfg.Save();
            if (_runningProc != null && !_runningProc.HasExited)
            {
                if (MessageBox.Show(this, "当前仍有进程在运行，关闭启动器将一并结束它，是否继续？", "确认退出", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                KillRunningTree();
            }
        }

        [STAThread]
        internal static void Main()
        {
            try { NativeMethods.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
