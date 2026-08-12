using OpticalMeter.Contract;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Plugins.GenericScpiPowerMeter
{
    public class GenericScpiPowerMeterPlugin : IPowerMeterPlugin
    {
        public string PluginId => "generic-scpi-power-meter";

        public IReadOnlyList<string> SupportedProtocols => new[] { "SCPI", "Modbus", "VendorPrivate" };

        private readonly List<PowerMeterConfig> _configs = new();

        public IReadOnlyList<string> SupportedModels =>
            _configs.SelectMany(c => c.Models).ToList().AsReadOnly();

        public GenericScpiPowerMeterPlugin()
        {
            // 加载 configs/ 目录下所有 JSON
            var configDir = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Plugins", "GenericScpiPowerMeter", "configs");

            if (Directory.Exists(configDir))
            {
                foreach (var file in Directory.GetFiles(configDir, "*.json"))
                {
                    try
                    {
                        _configs.Add(PowerMeterConfig.LoadFromFile(file));
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"加载配置失败 {file}: {ex.Message}");
                    }
                }
            }
        }

        public IPowerMeter Create(
            ITransport transport,
            IProtocol protocol,
            Dictionary<string, string> config)
        {
            // 根据配置中的 model 匹配对应的 PowerMeterConfig
            var model = config.GetValueOrDefault("model", "");
            var matchedConfig = _configs.FirstOrDefault(c =>
                c.Models.Any(m => m.Equals(model, StringComparison.OrdinalIgnoreCase)))
                ?? _configs.FirstOrDefault();

            if (matchedConfig == null)
                throw new InvalidOperationException("未找到匹配的设备配置");

            var info = new DeviceInfo(
                vendor: matchedConfig.PluginId.Split('.').Last(),
                model: model,
                serialNumber: config.GetValueOrDefault("serial", ""),
                firmwareVersion: ""
            );

            var meter = new ConfigurablePowerMeter(transport, protocol, matchedConfig);
            meter.Info = info;
            return meter;
        }
    }
}