using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Claude4Net.SDK.Actors;

namespace Claude4Net.Runtime.Actors
{
    /// <summary>
    /// 동시성 경합 없이 작업자들에게 불변 스냅샷(Immutable Snapshot)을 제공하는 읽기 전용 컨텍스트 뷰입니다.
    /// </summary>
    public class BlackboardSnapshot
    {
        public ReadOnlyDictionary<string, string> Directives { get; }
        public ReadOnlyDictionary<string, SubagentTaskResult> Milestones { get; }
        public ReadOnlyDictionary<string, string> Variables { get; }
        public DateTime Timestamp { get; } = DateTime.UtcNow;

        public BlackboardSnapshot(
            IDictionary<string, string> directives,
            IDictionary<string, SubagentTaskResult> milestones,
            IDictionary<string, string> variables)
        {
            Directives = new ReadOnlyDictionary<string, string>(directives);
            Milestones = new ReadOnlyDictionary<string, SubagentTaskResult>(milestones);
            Variables = new ReadOnlyDictionary<string, string>(variables);
        }

        public string BuildContextSummary()
        {
            var sb = new System.Text.StringBuilder();
            if (Directives.Count > 0)
            {
                sb.AppendLine("[Directives]");
                foreach (var kvp in Directives)
                {
                    sb.AppendLine($"- {kvp.Key}: {kvp.Value}");
                }
            }

            if (Milestones.Count > 0)
            {
                sb.AppendLine("\n[Completed Milestones]");
                foreach (var kvp in Milestones.Where(m => m.Value.IsSuccess))
                {
                    sb.AppendLine($"- Milestone [{kvp.Key}]: {kvp.Value.Output}");
                }
            }

            return sb.ToString().Trim();
        }
    }

    /// <summary>
    /// 분리된 WorkerAgentTask 간에 공유 컨텍스트를 스레드 안전하게 조율하는 공유 블랙보드 저장소입니다.
    /// 읽기는 불변 스냅샷을 통해 원자적으로 제공하며, 쓰기는 최종 마일스톤 결과 단위로 직렬화하여 커밋합니다.
    /// </summary>
    public class SharedContextBlackboard
    {
        private static readonly Lazy<SharedContextBlackboard> _instance = new(() => new SharedContextBlackboard());
        public static SharedContextBlackboard Instance => _instance.Value;

        private readonly ConcurrentDictionary<string, string> _directives = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, SubagentTaskResult> _milestones = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _variables = new(StringComparer.OrdinalIgnoreCase);

        public void SetDirective(string key, string directive)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            _directives[key] = directive ?? string.Empty;
        }

        public string? GetDirective(string key)
        {
            _directives.TryGetValue(key, out var val);
            return val;
        }

        public void SetVariable(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            _variables[key] = value ?? string.Empty;
        }

        public string? GetVariable(string key)
        {
            _variables.TryGetValue(key, out var val);
            return val;
        }

        public void CommitMilestone(string milestoneKey, SubagentTaskResult result)
        {
            if (string.IsNullOrWhiteSpace(milestoneKey) || result == null) return;
            _milestones[milestoneKey] = result;
        }

        public SubagentTaskResult? GetMilestone(string milestoneKey)
        {
            _milestones.TryGetValue(milestoneKey, out var result);
            return result;
        }

        public BlackboardSnapshot GetSnapshot()
        {
            return new BlackboardSnapshot(
                new Dictionary<string, string>(_directives),
                new Dictionary<string, SubagentTaskResult>(_milestones),
                new Dictionary<string, string>(_variables)
            );
        }

        public void Clear()
        {
            _directives.Clear();
            _milestones.Clear();
            _variables.Clear();
        }
    }
}
