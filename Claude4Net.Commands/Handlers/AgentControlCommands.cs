using System;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Commands.Handlers
{
    public static class AgentControlCommands
    {
        public static Task<string> HandleResume(string args, IServiceProvider sp, Action<long>? setVersion = null, Action<ILLMProvider>? setProviderHistory = null)
            => Claude4Net.Runtime.Handlers.AgentControlCommands.HandleResume(args, sp, setVersion, setProviderHistory);

        public static Task<string> HandleReplay(string args, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentControlCommands.HandleReplay(args, sp);
    }
}
