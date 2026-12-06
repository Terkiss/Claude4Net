using System;
using System.IO;
using System.Threading.Tasks;
using Claude4Net.Runtime.Transactions;
using Xunit;

namespace Claude4Net.Tests
{
    public class FileTransactionTests : IDisposable
    {
        private readonly string _testWorkspace;

        public FileTransactionTests()
        {
            _testWorkspace = Path.Combine(Path.GetTempPath(), "c4n_tx_test_" + Guid.NewGuid().ToString("N"));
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
        public async Task Transaction_RecordPreEdit_And_Rollback_RestoresOriginalContent()
        {
            // Arrange
            var manager = new FileTransactionManager();
            string file1 = Path.Combine(_testWorkspace, "file1.txt");
            string file2 = Path.Combine(_testWorkspace, "file2.txt");

            await File.WriteAllTextAsync(file1, "Original Content 1");
            await File.WriteAllTextAsync(file2, "Original Content 2");

            // Act: Begin Transaction
            var tx = await manager.BeginTransactionAsync("Test TX 1", _testWorkspace);
            Assert.NotNull(tx);
            Assert.Equal(TransactionStatus.Active, tx.Status);

            // Record pre-edit snapshots
            await manager.RecordPreEditAsync(file1, _testWorkspace);
            await manager.RecordPreEditAsync(file2, _testWorkspace);

            // Modify files and create a new one
            await File.WriteAllTextAsync(file1, "Modified Content 1");
            await File.WriteAllTextAsync(file2, "Modified Content 2");

            string newFile = Path.Combine(_testWorkspace, "newFile.txt");
            await manager.RecordPreEditAsync(newFile, _testWorkspace);
            await File.WriteAllTextAsync(newFile, "Brand New File Content");

            // Assert modified state
            Assert.Equal("Modified Content 1", await File.ReadAllTextAsync(file1));
            Assert.Equal("Modified Content 2", await File.ReadAllTextAsync(file2));
            Assert.True(File.Exists(newFile));

            // Act: Rollback
            var result = await manager.RollbackAsync(tx.Id, _testWorkspace);

            // Assert Rollback
            Assert.True(result.Success);
            Assert.Equal(2, result.RestoredFiles.Count);
            Assert.Single(result.DeletedCreatedFiles);
            Assert.Empty(result.Errors);

            // Verify disk restored
            Assert.Equal("Original Content 1", await File.ReadAllTextAsync(file1));
            Assert.Equal("Original Content 2", await File.ReadAllTextAsync(file2));
            Assert.False(File.Exists(newFile));
        }

        [Fact]
        public async Task Transaction_Commit_MarksTransactionCommitted()
        {
            // Arrange
            var manager = new FileTransactionManager();
            string file1 = Path.Combine(_testWorkspace, "committed.txt");
            await File.WriteAllTextAsync(file1, "Initial");

            // Act
            var tx = await manager.BeginTransactionAsync("Commit Test", _testWorkspace);
            await manager.RecordPreEditAsync(file1, _testWorkspace);
            await File.WriteAllTextAsync(file1, "Modified After PreEdit");

            var committed = await manager.CommitAsync(_testWorkspace);

            // Assert
            Assert.Equal(TransactionStatus.Committed, committed.Status);

            var history = await manager.ListTransactionsAsync(_testWorkspace);
            Assert.Contains(history, h => h.Id == tx.Id && h.Status == TransactionStatus.Committed);
        }
    }
}
