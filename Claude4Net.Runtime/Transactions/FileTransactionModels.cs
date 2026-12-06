using System;
using System.Collections.Generic;

namespace Claude4Net.Runtime.Transactions
{
    public enum TransactionStatus
    {
        Active,
        Committed,
        RolledBack,
        Failed
    }

    public class FileSnapshotEntry
    {
        public string FilePath { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public string BackupRelativePath { get; set; } = string.Empty;
        public string PreEditSha256 { get; set; } = string.Empty;
        public bool FileExistedBefore { get; set; }
        public long FileSizeBytes { get; set; }
        public DateTime SnapshotTimestamp { get; set; } = DateTime.UtcNow;
    }

    public class FileTransactionRecord
    {
        public string Id { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string Description { get; set; } = string.Empty;
        public TransactionStatus Status { get; set; } = TransactionStatus.Active;
        public List<FileSnapshotEntry> Snapshots { get; set; } = new();
        public string? FailureReason { get; set; }
    }

    public class RollbackResult
    {
        public string TransactionId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public List<string> RestoredFiles { get; set; } = new();
        public List<string> DeletedCreatedFiles { get; set; } = new();
        public List<string> Errors { get; set; } = new();
        public string Message { get; set; } = string.Empty;
    }
}
