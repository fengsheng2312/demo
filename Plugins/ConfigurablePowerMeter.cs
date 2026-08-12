using OpticalMeter.Contract;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace Plugins.GenericScpiPowerMeter
{
    /// <summary>
    /// 通用可配置功率计 —— 组合 ITransport + IProtocol + PowerMeterConfig
    /// 这是三层架构的核心：传输层、协议层、配置三者自由组合
    /// </summary>
    public class ConfigurablePowerMeter : IPowerMeter
    {
        private readonly ITransport _transport;
        private readonly IProtocol _protocol;
        private readonly PowerMeterConfig _config;
        private bool _isConnected;

        public ConfigurablePowerMeter(
            ITransport transport,
            IProtocol protocol,
            PowerMeterConfig config)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _protocol = protocol ?? throw new ArgumentNullException(nameof(protocol));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        // === 接口属性 ===

        public DeviceInfo Info { get; set; }

        public bool IsConnected => _isConnected;

        // === 接口方法 ===

        public async Task ConnectAsync(string connectionString)
        {
            await _transport.OpenAsync(connectionString);
            _isConnected = true;
        }

        public async Task DisconnectAsync()
        {
            await _transport.CloseAsync();
            _isConnected = false;
        }

        public async Task<double> ReadPowerAsync()
        {
            // 1. 从配置取语义命令
            var command = _config.Commands["readPower"];
            var parameters = new Dictionary<string, string> { { "channel", "" } };

            // 2. 协议层编码：语义命令 → 协议字节
            var requestBytes = _protocol.Encode(command, parameters);

            // 3. 传输层发送并接收
            var responseBytes = await _transport.SendReceiveAsync(requestBytes);

            // 4. 协议层解码：协议字节 → 语义字符串
            var result = _protocol.Decode(responseBytes);

            // 5. 根据配置解析数值
            var culture = _config.Response.NumberFormat == "Invariant"
                ? CultureInfo.InvariantCulture
                : CultureInfo.CurrentCulture;

            var value = double.Parse(result, culture);

            // 6. 单位转换
            return _config.Response.PowerUnit.Equals("Watt", StringComparison.OrdinalIgnoreCase)
                ? WattsToDbm(value)
                : value;
        }

        public async Task SetWavelengthAsync(double wavelengthNm)
        {
            if (!_config.Capabilities.SupportsWavelength)
                throw new NotSupportedException("该设备不支持波长设置");

            var command = _config.Commands["setWavelength"];
            var parameters = new Dictionary<string, string>
            {
                { "value", wavelengthNm.ToString(CultureInfo.InvariantCulture) }
            };

            var requestBytes = _protocol.Encode(command, parameters);
            await _transport.SendAsync(requestBytes);
        }

        public async Task<double> GetWavelengthAsync()
        {
            if (!_config.Capabilities.SupportsWavelength)
                throw new NotSupportedException("该设备不支持波长读取");

            // 优先用配置中的 getWavelength 命令
            string command;
            if (_config.Commands.TryGetValue("getWavelength", out var getCmd))
            {
                command = getCmd;
            }
            else if (_config.Commands.TryGetValue("setWavelength", out var setCmd))
            {
                // 自动推导：把设置命令变成查询命令
                command = setCmd.Split(' ')[0] + "?";
            }
            else
            {
                throw new NotSupportedException("该设备不支持读取波长");
            }

            var requestBytes = _protocol.Encode(command, new Dictionary<string, string>());
            var responseBytes = await _transport.SendReceiveAsync(requestBytes);
            var result = _protocol.Decode(responseBytes);

            return double.Parse(result, CultureInfo.InvariantCulture);
        }

        public async Task ZeroAsync()
        {
            if (!_config.Capabilities.SupportsZero)
                throw new NotSupportedException("该设备不支持归零");

            var command = _config.Commands["zero"];
            var requestBytes = _protocol.Encode(command, new Dictionary<string, string>());
            await _transport.SendAsync(requestBytes);
        }

        // === 辅助方法 ===

        private double WattsToDbm(double watts)
        {
            return 10 * Math.Log10(watts * 1000);
        }

        // === IDisposable ===

        public void Dispose()
        {
            _transport?.Dispose();
        }
    }
}