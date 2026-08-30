using System;
using System.Linq;
using System.Threading.Tasks;
using Claude4Net.Commands;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Claude4Net.Tests
{
    public class CommandRegistryTests
    {
        [Fact]
        public void AllRegisteredCommands_HaveNonNullHandlersAndDescriptions()
        {
            var commands = CommandRegistry.GetCommands();
            Assert.NotEmpty(commands);

            foreach (var cmd in commands)
            {
                Assert.False(string.IsNullOrWhiteSpace(cmd.Name), "Command name cannot be empty.");
                Assert.False(string.IsNullOrWhiteSpace(cmd.Description), $"Command '{cmd.Name}' must have a description.");
                Assert.NotNull(cmd.Handler);
            }
        }

        [Theory]
        [InlineData("help")]
        [InlineData("exit")]
        [InlineData("clear")]
        [InlineData("undo")]
        [InlineData("rollback")]
        [InlineData("terukirdo")]
        public void CommonCommands_ExistInRegistry(string commandName)
        {
            var cmd = CommandRegistry.FindCommand(commandName);
            Assert.NotNull(cmd);
            Assert.Equal(commandName, cmd.Name, ignoreCase: true);
        }

        [Fact]
        public async Task ExecutingHelpCommand_ReturnsAvailableCommandsList()
        {
            var services = new ServiceCollection().BuildServiceProvider();
            var result = await CommandRegistry.ExecuteCommandAsync("help", "", services);

            Assert.NotNull(result);
            Assert.Contains("help", result, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task ExecutingUnknownCommand_ReturnsAppropriateMessage()
        {
            var services = new ServiceCollection().BuildServiceProvider();
            var result = await CommandRegistry.ExecuteCommandAsync("nonexistent_command_xyz", "", services);

            Assert.NotNull(result);
            Assert.Contains("Unknown command", result, StringComparison.OrdinalIgnoreCase);
        }
    }
}
