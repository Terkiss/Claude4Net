using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Claude4Net.SDK;

namespace Claude4Net.Runtime.Transactions
{
    /// <summary>
    /// AI 수정 작업 전/후의 파일 스냅샷을 원자적으로 기록하고, 단일 !undo 명령어로 100% 무손실 롤백을 수행하는 트랜잭션 관리자입니다.
    /// </summary>
    public class FileTransactionManager
    {
        private static readonly Lazy<FileTransactionManager> _instance = new(() => new FileTransactionManager());
        public static FileTransactionManager Instance => _instance.Value;

        private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
        private readonly SemaphoreSlim _lock = new(1, 1);
        private FileTransactionRecord? _activeTransaction;

        public FileTransactionRecord? ActiveTransaction => _activeTransaction;

        private string GetTransactionsBaseDir(string? workspaceRoot = null)
        {
            string ws = workspaceRoot ?? AppState.CurrentCwd ?? Environment.CurrentDirectory;
            return Path.Combine(ws, ".claude4net", "transactions");
        }

        private static string ComputeSha256(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;
            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha256.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        public async Task<FileTransactionRecord> BeginTransactionAsync(string description, string? workspaceRoot = null)
        {
            await _lock.WaitAsync();
            try
            {
                string txId = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_") + Guid.NewGuid().ToString("N")[..6];
                string baseDir = GetTransactionsBaseDir(workspaceRoot);
                string txDir = Path.Combine(baseDir, txId);
                string snapshotsDir = Path.Combine(txDir, "snapshots");

                Directory.CreateDirectory(snapshotsDir);

                var record = new FileTransactionRecord
                {
                    Id = txId,
                    Timestamp = DateTime.UtcNow,
                    Description = description,
                    Status = TransactionStatus.Active
                };

                _activeTransaction = record;
                await SaveRecordAsync(record, workspaceRoot);
                return record;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<FileSnapshotEntry> RecordPreEditAsync(string filePath, string? workspaceRoot = null)
        {
            await _lock.WaitAsync();
            try
            {
                if (_activeTransaction == null || _activeTransaction.Status != TransactionStatus.Active)
                {
                    // Auto-start transaction if none active
                    string txId = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_") + Guid.NewGuid().ToString("N")[..6];
                    string baseDir = GetTransactionsBaseDir(workspaceRoot);
                    string txDir = Path.Combine(baseDir, txId);
                    Directory.CreateDirectory(Path.Combine(txDir, "snapshots"));

                    _activeTransaction = new FileTransactionRecord
                    {
                        Id = txId,
                        Timestamp = DateTime.UtcNow,
                        Description = $"Auto-transaction for {Path.GetFileName(filePath)}",
                        Status = TransactionStatus.Active
                    };
                }

                string ws = workspaceRoot ?? AppState.CurrentCwd ?? Environment.CurrentDirectory;
                string fullPath = Path.GetFullPath(filePath);

                // Already snapshotted in this transaction?
                var existing = _activeTransaction.Snapshots.FirstOrDefault(s => s.FilePath.Equals(fullPath, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    return existing;
                }

                string relPath = Path.GetRelativePath(ws, fullPath);
                string txDirActive = Path.Combine(GetTransactionsBaseDir(workspaceRoot), _activeTransaction.Id);
                string snapshotsDirActive = Path.Combine(txDirActive, "snapshots");

                string backupFileName = Guid.NewGuid().ToString("N") + "_" + Path.GetFileName(fullPath);
                string backupPath = Path.Combine(snapshotsDirActive, backupFileName);

                bool exists = File.Exists(fullPath);
                string sha = string.Empty;
                long size = 0;

                if (exists)
                {
                    File.Copy(fullPath, backupPath, true);
                    sha = ComputeSha256(fullPath);
                    size = new FileInfo(fullPath).Length;
                }

                var entry = new FileSnapshotEntry
                {
                    FilePath = fullPath,
                    RelativePath = relPath,
                    BackupRelativePath = Path.Combine("snapshots", backupFileName),
                    PreEditSha256 = sha,
                    FileExistedBefore = exists,
                    FileSizeBytes = size,
                    SnapshotTimestamp = DateTime.UtcNow
                };

                _activeTransaction.Snapshots.Add(entry);
                await SaveRecordAsync(_activeTransaction, workspaceRoot);
                return entry;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<FileTransactionRecord> CommitAsync(string? workspaceRoot = null)
        {
            await _lock.WaitAsync();
            try
            {
                if (_activeTransaction == null)
                {
                    throw new InvalidOperationException("No active transaction to commit.");
                }

                _activeTransaction.Status = TransactionStatus.Committed;
                await SaveRecordAsync(_activeTransaction, workspaceRoot);
                var committed = _activeTransaction;
                _activeTransaction = null;
                return committed;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<RollbackResult> RollbackAsync(string? txId = null, string? workspaceRoot = null)
        {
            await _lock.WaitAsync();
            try
            {
                string baseDir = GetTransactionsBaseDir(workspaceRoot);
                FileTransactionRecord? recordToRollback = null;

                if (!string.IsNullOrWhiteSpace(txId))
                {
                    recordToRollback = await LoadRecordAsync(txId, workspaceRoot);
                }
                else if (_activeTransaction != null)
                {
                    recordToRollback = _activeTransaction;
                }
                else
                {
                    // Find most recent committed or active transaction
                    var history = await ListTransactionsInternalAsync(workspaceRoot);
                    recordToRollback = history.FirstOrDefault(h => h.Status == TransactionStatus.Active || h.Status == TransactionStatus.Committed);
                }

                if (recordToRollback == null)
                {
                    return new RollbackResult
                    {
                        Success = false,
                        Message = "No transaction available to rollback."
                    };
                }

                var result = new RollbackResult
                {
                    TransactionId = recordToRollback.Id
                };

                string txDir = Path.Combine(baseDir, recordToRollback.Id);

                // Restore files in reverse order
                foreach (var snapshot in recordToRollback.Snapshots.AsEnumerable().Reverse())
                {
                    try
                    {
                        if (snapshot.FileExistedBefore)
                        {
                            string backupFullPath = Path.Combine(txDir, snapshot.BackupRelativePath);
                            if (File.Exists(backupFullPath))
                            {
                                string? parent = Path.GetDirectoryName(snapshot.FilePath);
                                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);

                                File.Copy(backupFullPath, snapshot.FilePath, true);
                                result.RestoredFiles.Add(snapshot.RelativePath);
                            }
                            else
                            {
                                result.Errors.Add($"Backup file missing: {snapshot.BackupRelativePath}");
                            }
                        }
                        else
                        {
                            // File was created during transaction, delete it
                            if (File.Exists(snapshot.FilePath))
                            {
                                File.Delete(snapshot.FilePath);
                                result.DeletedCreatedFiles.Add(snapshot.RelativePath);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"Failed to restore {snapshot.RelativePath}: {ex.Message}");
                    }
                }

                recordToRollback.Status = TransactionStatus.RolledBack;
                await SaveRecordAsync(recordToRollback, workspaceRoot);

                if (_activeTransaction?.Id == recordToRollback.Id)
                {
                    _activeTransaction = null;
                }

                result.Success = result.Errors.Count == 0;
                result.Message = result.Success
                    ? $"Transaction {recordToRollback.Id} successfully rolled back ({result.RestoredFiles.Count} restored, {result.DeletedCreatedFiles.Count} deleted)."
                    : $"Transaction {recordToRollback.Id} rollback completed with {result.Errors.Count} error(s).";

                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<List<FileTransactionRecord>> ListTransactionsAsync(string? workspaceRoot = null)
        {
            await _lock.WaitAsync();
            try
            {
                return await ListTransactionsInternalAsync(workspaceRoot);
            }
            finally
            {
                _lock.Release();
            }
        }

        private async Task<List<FileTransactionRecord>> ListTransactionsInternalAsync(string? workspaceRoot = null)
        {
            string baseDir = GetTransactionsBaseDir(workspaceRoot);
            if (!Directory.Exists(baseDir)) return new List<FileTransactionRecord>();

            var list = new List<FileTransactionRecord>();
            var dirs = Directory.GetDirectories(baseDir);

            foreach (var d in dirs)
            {
                string id = Path.GetFileName(d);
                var rec = await LoadRecordAsync(id, workspaceRoot);
                if (rec != null) list.Add(rec);
            }

            return list.OrderByDescending(x => x.Timestamp).ToList();
        }

        private async Task SaveRecordAsync(FileTransactionRecord record, string? workspaceRoot = null)
        {
            string txDir = Path.Combine(GetTransactionsBaseDir(workspaceRoot), record.Id);
            Directory.CreateDirectory(txDir);
            string metaPath = Path.Combine(txDir, "meta.json");
            string json = JsonSerializer.Serialize(record, _jsonOptions);
            await File.WriteAllTextAsync(metaPath, json);
        }

        private async Task<FileTransactionRecord?> LoadRecordAsync(string txId, string? workspaceRoot = null)
        {
            string metaPath = Path.Combine(GetTransactionsBaseDir(workspaceRoot), txId, "meta.json");
            if (!File.Exists(metaPath)) return null;

            string json = await File.ReadAllTextAsync(metaPath);
            return JsonSerializer.Deserialize<FileTransactionRecord>(json, _jsonOptions);
        }
    }
}
