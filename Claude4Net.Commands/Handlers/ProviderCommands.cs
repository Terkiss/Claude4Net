using System;
using System.Threading.Tasks;

namespace Claude4Net.Commands.Handlers
{
    public static class ProviderCommands
    {
        public static Task<string> HandleLogin(string args, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.ProviderCommands.HandleLogin(args, sp);

        public static Task<string> HandleModel(string args, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.ProviderCommands.HandleModel(args, sp);

        public static Task<string> HandleEffort(string args, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.ProviderCommands.HandleEffort(args, sp);

        public static Task<string> HandleReset(string args, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.ProviderCommands.HandleReset(args, sp);
    }
}
