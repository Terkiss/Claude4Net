using System;
using System.Collections.Concurrent;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.MyPlugins.ComputerUse.Terkirdo;

namespace Claude4Net.MyPlugins.ComputerUse.ActionHandlers;

[SupportedOSPlatform("windows6.1")]
internal static class StaDispatcher
{
    private static readonly BlockingCollection<Action> _queue = new BlockingCollection<Action>();
    private static readonly Thread _thread;
    private static readonly Lazy<AutomationService> _automationService;

    static StaDispatcher()
    {
        _thread = new Thread(RunLoop)
        {
            IsBackground = true,
            Name = "ComputerUse-STA-Dispatcher"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();

        _automationService = new Lazy<AutomationService>(() => new AutomationService(), isThreadSafe: false);
    }

    private static void RunLoop()
    {
        // AutomationService is created on this STA thread upon first access.
        foreach (var action in _queue.GetConsumingEnumerable())
        {
            try
            {
                action();
            }
            catch
            {
                // Unhandled exceptions inside actions are caught by the TaskCompletionSource
            }
        }
    }

    internal static AutomationService Automation => _automationService.Value;

    internal static T Invoke<T>(Func<T> func)
    {
        if (Thread.CurrentThread == _thread)
        {
            return func();
        }

        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _queue.Add(() =>
        {
            try
            {
                tcs.SetResult(func());
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        return tcs.Task.GetAwaiter().GetResult();
    }
}
