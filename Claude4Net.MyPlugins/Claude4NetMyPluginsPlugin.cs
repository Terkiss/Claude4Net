using System;
using System.Collections.Generic;
using System.Linq;
using Claude4Net.SDK;
using Microsoft.Extensions.DependencyInjection;

namespace Claude4Net.MyPlugins;

/// <summary>
/// First-party Claude4Net tools exposed through the direct SDK plugin contract.
/// </summary>
public sealed class Claude4NetMyPluginsPlugin : IClaude4NetPlugin
{
    public string Id => "claude4net.myplugins";
    public string Name => "Claude4Net Tools";
    public string Version => "1.0.0";

    public IEnumerable<ITool> CreateTools(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        return typeof(Claude4NetMyPluginsPlugin).Assembly
            .GetTypes()
            .Where(type => typeof(ITool).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .Select(type => ActivatorUtilities.CreateInstance(serviceProvider, type))
            .OfType<ITool>();
    }
}
