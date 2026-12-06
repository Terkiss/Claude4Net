using System;
using System.Threading.Tasks;

namespace Claude4Net.Commands.Handlers
{
    public static class SpecVerifyCommands
    {
        public static Task<string> HandleSpec(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleSpec(a, sp);

        public static Task<string> HandleVerify(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleVerify(a, sp);

        public static Task<string> HandleSkills(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleSkills(a, sp);

        public static Task<string> HandleSkillProposals(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleSkillProposals(a, sp);

        public static Task<string> HandleSkillPropose(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleSkillPropose(a, sp);

        public static Task<string> HandleSkill(string a, IServiceProvider sp)
            => Claude4Net.Runtime.Handlers.SpecVerifyCommands.HandleSkill(a, sp);
    }
}
