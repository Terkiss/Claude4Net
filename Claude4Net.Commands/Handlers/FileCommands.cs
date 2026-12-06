using System;
using System.Threading.Tasks;

namespace Claude4Net.Commands.Handlers
{
    public static class FileCommands
    {
        public static Task<string> HandleLs(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.FileCommands.HandleLs(a, sp);

        public static Task<string> HandlePwd(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.FileCommands.HandlePwd(a, sp);

        public static Task<string> HandleSetWorkspace(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.FileCommands.HandleSetWorkspace(a, sp);

        public static Task<string> HandleCd(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.FileCommands.HandleCd(a, sp);
    }
}
