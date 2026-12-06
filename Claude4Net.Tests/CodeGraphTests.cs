using System;
using System.IO;
using System.Threading.Tasks;
using Claude4Net.Runtime.CodeGraph;
using Xunit;

namespace Claude4Net.Tests
{
    public class CodeGraphTests : IDisposable
    {
        private readonly string _testWorkspace;

        public CodeGraphTests()
        {
            _testWorkspace = Path.Combine(Path.GetTempPath(), "c4n_graph_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testWorkspace);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_testWorkspace))
                {
                    Directory.Delete(_testWorkspace, true);
                }
            }
            catch { }
        }

        [Fact]
        public async Task IndexWorkspace_Extracts_Classes_Methods_And_PageRank()
        {
            // Arrange: create mock C# files
            string serviceFile = Path.Combine(_testWorkspace, "OrderService.cs");
            string ifaceFile = Path.Combine(_testWorkspace, "IOrderService.cs");

            await File.WriteAllTextAsync(ifaceFile, @"
namespace SampleApp
{
    public interface IOrderService
    {
        void ProcessOrder(int orderId);
    }
}");

            await File.WriteAllTextAsync(serviceFile, @"
namespace SampleApp
{
    public class OrderService : IOrderService
    {
        public void ProcessOrder(int orderId)
        {
            ValidateOrder(orderId);
        }

        private void ValidateOrder(int id)
        {
        }
    }
}");

            // Act
            var engine = new RoslynCodeGraphEngine();
            int count = await engine.IndexWorkspaceAsync(_testWorkspace);

            // Assert
            Assert.True(count >= 3);
            Assert.Equal(2, engine.TotalIndexedFiles);

            // Search
            var search = engine.SearchSymbols("IOrderService");
            Assert.NotEmpty(search.Matches);
            Assert.Equal(CodeSymbolType.Interface, search.Matches[0].SymbolType);

            var methodSearch = engine.SearchSymbols("ProcessOrder");
            Assert.NotEmpty(methodSearch.Matches);

            // References
            var refs = engine.FindReferences("ValidateOrder");
            Assert.NotEmpty(refs);

            // Repo Map
            string repoMap = engine.GenerateRepoMap();
            Assert.Contains("OrderService", repoMap);
        }
    }
}
