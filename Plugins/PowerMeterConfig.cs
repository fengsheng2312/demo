using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Plugins.GenericScpiPowerMeter
{
    public class PowerMeterConfig
    {
        [JsonPropertyName("pluginId")]
        public string PluginId { get; set; } = "";

        [JsonPropertyName("models")]
        public List<string> Models { get; set; } = new();

        [JsonPropertyName("transport")]
        public string Transport { get; set; } = "";

        [JsonPropertyName("capabilities")]
        public CapabilitiesConfig Capabilities { get; set; } = new();

        [JsonPropertyName("commands")]
        public Dictionary<string, string> Commands { get; set; } = new();

        [JsonPropertyName("response")]
        public ResponseConfig Response { get; set; } = new();

        public static PowerMeterConfig LoadFromFile(string jsonPath)
        {
            var json = File.ReadAllText(jsonPath);
            // 去掉 JSON 中的 // 注释
            json = System.Text.RegularExpressions.Regex.Replace(json, @"//.*$", "",
                System.Text.RegularExpressions.RegexOptions.Multiline);
            return JsonSerializer.Deserialize<PowerMeterConfig>(json)
                ?? throw new InvalidOperationException($"无法解析配置文件: {jsonPath}");
        }
    }

    public class CapabilitiesConfig
    {
        [JsonPropertyName("supportsZero")]
        public bool SupportsZero { get; set; }

        [JsonPropertyName("supportsWavelength")]
        public bool SupportsWavelength { get; set; }

        [JsonPropertyName("supportsAveraging")]
        public bool SupportsAveraging { get; set; }

        [JsonPropertyName("channelCount")]
        public int ChannelCount { get; set; } = 1;
    }

    public class ResponseConfig
    {
        [JsonPropertyName("powerUnit")]
        public string PowerUnit { get; set; } = "dBm";

        [JsonPropertyName("numberFormat")]
        public string NumberFormat { get; set; } = "Invariant";
    }
}