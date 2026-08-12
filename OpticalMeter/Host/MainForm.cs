using OpticalMeter.Contract;
using OpticalMeter.OpticalMeter.Protocol;
using OpticalMeter.Protocol;
using OpticalMeter.Transport;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OpticalMeter.Host
{
    public partial class MainForm : Form
    {
        private readonly PluginManager _pluginManager = new();
        private IPowerMeter _currentMeter;

        // === UI 控件 ===
        private ComboBox cmbDeviceModel;
        private ComboBox cmbTransport;
        private ComboBox cmbProtocol;
        private TextBox txtConnectionString;
        private Button btnConnect;
        private Button btnDisconnect;
        private Button btnReadPower;
        private Button btnSetWavelength;
        private Button btnGetWavelength;
        private Button btnZero;
        private TextBox txtWavelength;
        private Label lblPower;
        private Label lblWavelength;
        private Label lblStatus;
        private RichTextBox rtbLog;

        public MainForm()
        {
            InitUI();
            LoadPlugins();
        }

        // =============================================
        //  UI 初始化
        // =============================================

        private void InitUI()
        {
            this.Text = "光功率计控制平台";
            this.Size = new System.Drawing.Size(700, 550);
            this.StartPosition = FormStartPosition.CenterScreen;

            int y = 15;
            int labelX = 15;
            int controlX = 120;
            int rowHeight = 32;

            // 设备型号
            var lblModel = new Label { Text = "设备型号:", Location = new System.Drawing.Point(labelX, y + 3) };
            cmbDeviceModel = new ComboBox { Location = new System.Drawing.Point(controlX, y), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDeviceModel.SelectedIndexChanged += CmbDeviceModel_SelectedIndexChanged;
            this.Controls.AddRange(new Control[] { lblModel, cmbDeviceModel });
            y += rowHeight;

            // 传输层
            var lblTransport = new Label { Text = "传输层:", Location = new System.Drawing.Point(labelX, y + 3) };
            cmbTransport = new ComboBox { Location = new System.Drawing.Point(controlX, y), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbTransport.Items.AddRange(new object[] { "TCP", "Serial", "USB HID" });
            cmbTransport.SelectedIndex = 0;
            this.Controls.AddRange(new Control[] { lblTransport, cmbTransport });
            y += rowHeight;

            // 协议层
            var lblProtocol = new Label { Text = "协议层:", Location = new System.Drawing.Point(labelX, y + 3) };
            cmbProtocol = new ComboBox { Location = new System.Drawing.Point(controlX, y), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            this.Controls.AddRange(new Control[] { lblProtocol, cmbProtocol });
            y += rowHeight;

            // 连接字符串
            var lblConn = new Label { Text = "连接地址:", Location = new System.Drawing.Point(labelX, y + 3) };
            txtConnectionString = new TextBox { Location = new System.Drawing.Point(controlX, y), Width = 300 };
            txtConnectionString.Text = "192.168.1.100:5025";
            this.Controls.AddRange(new Control[] { lblConn, txtConnectionString });
            y += rowHeight;

            // 连接/断开按钮
            btnConnect = new Button { Text = "连接", Location = new System.Drawing.Point(controlX, y), Width = 80 };
            btnConnect.Click += BtnConnect_Click;
            btnDisconnect = new Button { Text = "断开", Location = new System.Drawing.Point(controlX + 90, y), Width = 80, Enabled = false };
            btnDisconnect.Click += BtnDisconnect_Click;
            this.Controls.AddRange(new Control[] { btnConnect, btnDisconnect });
            y += rowHeight + 10;

            // 分隔线
            var separator = new Label { Text = "────────────────────────────────────────", Location = new System.Drawing.Point(labelX, y), AutoSize = true };
            this.Controls.Add(separator);
            y += 20;

            // 读功率
            btnReadPower = new Button { Text = "读取功率", Location = new System.Drawing.Point(labelX, y), Width = 100, Enabled = false };
            btnReadPower.Click += BtnReadPower_Click;
            lblPower = new Label { Text = "-- dBm", Location = new System.Drawing.Point(controlX + 20, y + 3), Font = new System.Drawing.Font("Consolas", 14, System.Drawing.FontStyle.Bold) };
            this.Controls.AddRange(new Control[] { btnReadPower, lblPower });
            y += rowHeight;

            // 波长设置
            btnSetWavelength = new Button { Text = "设置波长", Location = new System.Drawing.Point(labelX, y), Width = 100, Enabled = false };
            btnSetWavelength.Click += BtnSetWavelength_Click;
            txtWavelength = new TextBox { Location = new System.Drawing.Point(controlX, y), Width = 100, Text = "1310" };
            var lblNm = new Label { Text = "nm", Location = new System.Drawing.Point(controlX + 105, y + 3) };
            btnGetWavelength = new Button { Text = "读取波长", Location = new System.Drawing.Point(controlX + 140, y), Width = 100, Enabled = false };
            btnGetWavelength.Click += BtnGetWavelength_Click;
            lblWavelength = new Label { Text = "-- nm", Location = new System.Drawing.Point(controlX + 250, y + 3) };
            this.Controls.AddRange(new Control[] { btnSetWavelength, txtWavelength, lblNm, btnGetWavelength, lblWavelength });
            y += rowHeight;

            // 归零
            btnZero = new Button { Text = "归零校准", Location = new System.Drawing.Point(labelX, y), Width = 100, Enabled = false };
            btnZero.Click += BtnZero_Click;
            this.Controls.Add(btnZero);
            y += rowHeight + 10;

            // 状态栏
            lblStatus = new Label
            {
                Text = "就绪",
                Location = new System.Drawing.Point(labelX, y),
                AutoSize = true,
                ForeColor = System.Drawing.Color.Gray
            };
            this.Controls.Add(lblStatus);
            y += 20;

            // 日志窗口
            rtbLog = new RichTextBox
            {
                Location = new System.Drawing.Point(labelX, y),
                Size = new System.Drawing.Size(650, 120),
                ReadOnly = true,
                BackColor = System.Drawing.Color.FromArgb(30, 30, 30),
                ForeColor = System.Drawing.Color.LightGreen,
                Font = new System.Drawing.Font("Consolas", 9)
            };
            this.Controls.Add(rtbLog);
        }

        // =============================================
        //  插件加载
        // =============================================

        private void LoadPlugins()
        {
            var pluginsDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Plugins");
            _pluginManager.LoadPlugins(pluginsDir);

            // 填充设备型号下拉框
            cmbDeviceModel.Items.Clear();
            foreach (var plugin in _pluginManager.Plugins)
            {
                foreach (var model in plugin.SupportedModels)
                {
                    cmbDeviceModel.Items.Add(model);
                }
            }

            if (cmbDeviceModel.Items.Count > 0)
                cmbDeviceModel.SelectedIndex = 0;

            Log($"已加载 {_pluginManager.Plugins.Count} 个插件");
        }

        // =============================================
        //  事件处理
        // =============================================

        /// <summary>切换设备型号时，更新协议下拉框</summary>
        private void CmbDeviceModel_SelectedIndexChanged(object sender, EventArgs e)
        {
            var model = cmbDeviceModel.SelectedItem?.ToString();
            if (model == null) return;

            var plugin = _pluginManager.FindPlugin(model);
            if (plugin == null) return;

            cmbProtocol.Items.Clear();
            foreach (var proto in plugin.SupportedProtocols)
            {
                cmbProtocol.Items.Add(proto);
            }
            if (cmbProtocol.Items.Count > 0)
                cmbProtocol.SelectedIndex = 0;

            Log($"选择设备: {model}，可用协议: {string.Join(", ", plugin.SupportedProtocols)}");
        }

        /// <summary>连接按钮</summary>
        private async void BtnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                var model = cmbDeviceModel.SelectedItem?.ToString();
                var transportName = cmbTransport.SelectedItem?.ToString();
                var protocolName = cmbProtocol.SelectedItem?.ToString();
                var connStr = txtConnectionString.Text.Trim();

                if (string.IsNullOrEmpty(model) || string.IsNullOrEmpty(connStr))
                {
                    MessageBox.Show("请选择设备型号并填写连接地址");
                    return;
                }

                // 1. 查找插件
                var plugin = _pluginManager.FindPlugin(model);
                if (plugin == null)
                {
                    MessageBox.Show($"未找到支持 {model} 的插件");
                    return;
                }

                // 2. 创建传输层
                var transport = CreateTransport(transportName);

                // 3. 创建协议层
                var protocol = CreateProtocol(protocolName);

                // 4. 通过插件创建设备实例
                var config = new Dictionary<string, string>
                {
                    { "model", model },
                    { "transport", transportName },
                    { "protocol", protocolName }
                };
                _currentMeter = plugin.Create(transport, protocol, config);

                // 5. 连接
                SetStatus("正在连接...");
                await _currentMeter.ConnectAsync(connStr);

                SetConnectedState(true);
                Log($"已连接: {_currentMeter.Info}");
                SetStatus($"已连接 - {_currentMeter.Info}");
            }
            catch (Exception ex)
            {
                Log($"连接失败: {ex.Message}");
                SetStatus("连接失败");
                MessageBox.Show($"连接失败:\n{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>断开按钮</summary>
        private async void BtnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (_currentMeter != null)
                {
                    await _currentMeter.DisconnectAsync();
                    _currentMeter.Dispose();
                    _currentMeter = null;
                }
                SetConnectedState(false);
                Log("已断开连接");
                SetStatus("已断开");
            }
            catch (Exception ex)
            {
                Log($"断开失败: {ex.Message}");
            }
        }

        /// <summary>读取功率</summary>
        private async void BtnReadPower_Click(object sender, EventArgs e)
        {
            try
            {
                SetStatus("正在读取功率...");
                var power = await _currentMeter.ReadPowerAsync();
                lblPower.Text = $"{power:F4} dBm";
                Log($"功率: {power:F4} dBm");
                SetStatus("就绪");
            }
            catch (Exception ex)
            {
                Log($"读取功率失败: {ex.Message}");
                SetStatus("读取失败");
            }
        }

        /// <summary>设置波长</summary>
        private async void BtnSetWavelength_Click(object sender, EventArgs e)
        {
            try
            {
                if (!double.TryParse(txtWavelength.Text.Trim(), out var wavelength))
                {
                    MessageBox.Show("请输入有效的波长数值");
                    return;
                }

                SetStatus("正在设置波长...");
                await _currentMeter.SetWavelengthAsync(wavelength);
                lblWavelength.Text = $"{wavelength} nm";
                Log($"波长已设置: {wavelength} nm");
                SetStatus("就绪");
            }
            catch (Exception ex)
            {
                Log($"设置波长失败: {ex.Message}");
                SetStatus("设置失败");
            }
        }

        /// <summary>读取波长</summary>
        private async void BtnGetWavelength_Click(object sender, EventArgs e)
        {
            try
            {
                SetStatus("正在读取波长...");
                var wavelength = await _currentMeter.GetWavelengthAsync();
                lblWavelength.Text = $"{wavelength} nm";
                txtWavelength.Text = wavelength.ToString();
                Log($"当前波长: {wavelength} nm");
                SetStatus("就绪");
            }
            catch (Exception ex)
            {
                Log($"读取波长失败: {ex.Message}");
                SetStatus("读取失败");
            }
        }

        /// <summary>归零校准</summary>
        private async void BtnZero_Click(object sender, EventArgs e)
        {
            try
            {
                var result = MessageBox.Show("确定要执行归零校准吗？\n请确保传感器已遮光。", "归零确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result != DialogResult.Yes) return;

                SetStatus("正在归零...");
                await _currentMeter.ZeroAsync();
                Log("归零校准完成");
                SetStatus("就绪");
            }
            catch (Exception ex)
            {
                Log($"归零失败: {ex.Message}");
                SetStatus("归零失败");
            }
        }

        // =============================================
        //  辅助方法
        // =============================================

        private ITransport CreateTransport(string name)
        {
            return name switch
            {
                "TCP" => new TcpTransport(),
                "Serial" => new SerialTransport(),
                "USB HID" => new UsbHidTransport(),
                _ => throw new NotSupportedException($"不支持的传输层: {name}")
            };
        }

        private IProtocol CreateProtocol(string name)
        {
            return name switch
            {
                "SCPI" => new ScpiProtocol(),
                "VendorPrivate" => new VendorPrivateProtocol(),
                "Modbus" => new ModbusProtocol(),
                _ => throw new NotSupportedException($"不支持的协议: {name}")
            };
        }

        private void SetConnectedState(bool connected)
        {
            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            btnReadPower.Enabled = connected;
            btnSetWavelength.Enabled = connected;
            btnGetWavelength.Enabled = connected;
            btnZero.Enabled = connected;

            cmbDeviceModel.Enabled = !connected;
            cmbTransport.Enabled = !connected;
            cmbProtocol.Enabled = !connected;
            txtConnectionString.Enabled = !connected;
        }

        private void SetStatus(string text)
        {
            if (InvokeRequired)
                Invoke(new Action(() => lblStatus.Text = text));
            else
                lblStatus.Text = text;
        }

        private void Log(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => Log(message)));
                return;
            }

            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            rtbLog.AppendText($"[{timestamp}] {message}\n");
            rtbLog.ScrollToCaret();
        }

        // =============================================
        //  窗体关闭
        // =============================================

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _currentMeter?.Dispose();
            base.OnFormClosing(e);
        }
    }
}