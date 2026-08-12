using System.Collections.Generic;

namespace OpticalMeter.Contract
{
    /// <summary>
    /// 插件工厂 —— 主程序通过它发现和创建设备实例
    /// </summary>
    public interface IPowerMeterPlugin
    {
        /// <summary>插件唯一标识</summary>
        string PluginId { get; }

        /// <summary>支持的协议列表（如 ["SCPI", "VendorPrivate"]）</summary>
        IReadOnlyList<string> SupportedProtocols { get; }

        /// <summary>支持的设备型号</summary>
        IReadOnlyList<string> SupportedModels { get; }

        /// <summary>
        /// 创建设备实例
        /// </summary>
        /// <param name="transport">传输层（TCP/USB/串口...）</param>
        /// <param name="protocol">协议层（SCPI/私有/Modbus...）</param>
        /// <param name="config">设备配置参数</param>
        IPowerMeter Create(ITransport transport, IProtocol protocol, Dictionary<string, string> config);
    }
}