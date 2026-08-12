using OpticalMeter.Contract;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace OpticalMeter.Host
{
    public sealed class PluginManager
    {
        private readonly List<IPowerMeterPlugin> _plugins = new();

        public IReadOnlyList<IPowerMeterPlugin> Plugins => _plugins;

        public void LoadPlugins(string pluginsDir)
        {
            _plugins.Clear();

            var currentAssembly = Assembly.GetExecutingAssembly();
            foreach (var type in currentAssembly.GetTypes()
                         .Where(t => typeof(IPowerMeterPlugin).IsAssignableFrom(t)
                             && t.IsClass
                             && !t.IsAbstract))
            {
                try
                {
                    var plugin = (IPowerMeterPlugin)Activator.CreateInstance(type)!;
                    _plugins.Add(plugin);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"加载插件失败: {type.FullName} - {ex.Message}");
                }
            }

            if (_plugins.Count > 0)
                return;

            if (!Directory.Exists(pluginsDir))
                return;

            foreach (var dll in Directory.GetFiles(pluginsDir, "*.dll", SearchOption.AllDirectories))
            {
                try
                {
                    var assembly = Assembly.LoadFrom(dll);
                    foreach (var type in assembly.GetTypes()
                                 .Where(t => typeof(IPowerMeterPlugin).IsAssignableFrom(t)
                                     && t.IsClass
                                     && !t.IsAbstract))
                    {
                        var plugin = (IPowerMeterPlugin)Activator.CreateInstance(type)!;
                        _plugins.Add(plugin);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"加载插件库失败: {dll} - {ex.Message}");
                }
            }
        }

        public IPowerMeterPlugin? FindPlugin(string model)
        {
            if (string.IsNullOrWhiteSpace(model))
                return null;

            return _plugins.FirstOrDefault(p =>
                p.SupportedModels.Any(m => string.Equals(m, model, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
