using System;
using System.Threading.Tasks;

namespace Claude4Net.Commands.Handlers
{
    public static class AgentGoalCommands
    {
        public static Task<string> HandleGoal(string args, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleGoal(args, sp);

        public static Task<string> HandleCoordinate(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleCoordinate(a, sp);

        public static Task<string> HandleCheckpoint(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleCheckpoint(a, sp);

        public static Task<string> HandleHandoff(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleHandoff(a, sp);

        public static Task<string> HandleRoutine(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleRoutine(a, sp);

        public static Task<string> HandleSave(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.AgentGoalCommands.HandleSave(a, sp);
    }
}
