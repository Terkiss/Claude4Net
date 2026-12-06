using System;
using System.Threading;

namespace Claude4Net.SDK
{
    /// <summary>
    /// Execution-context-isolated reasoning effort scope (<c>low|medium|high|xhigh|max</c>).
    /// Allows concurrent HTTP API requests and subagent dispatches to override reasoning effort
    /// via <see cref="AsyncLocal{T}"/> without mutating process-wide <see cref="AppState.ActiveEffort"/>.
    /// </summary>
    public static class EffortScope
    {
        private static readonly AsyncLocal<string?> _current = new();

        /// <summary>
        /// Gets the ambient async-local effort override for the current execution flow, if any.
        /// </summary>
        public static string? Current => _current.Value;

        /// <summary>
        /// Validates and normalizes an effort string against the 5 canonical levels:
        /// <c>low</c>, <c>medium</c>, <c>high</c>, <c>xhigh</c>, <c>max</c>.
        /// </summary>
        public static bool IsValidEffort(string? effort, out string normalized)
        {
            if (string.IsNullOrWhiteSpace(effort))
            {
                normalized = string.Empty;
                return false;
            }

            string candidate = effort.Trim().ToLowerInvariant();
            if (candidate is "low" or "medium" or "high" or "xhigh" or "max")
            {
                normalized = candidate;
                return true;
            }

            normalized = string.Empty;
            return false;
        }

        /// <summary>
        /// Resolves an explicitly configured effort level (<see cref="Current"/> ?? <see cref="AppState.ActiveEffort"/>),
        /// normalized to lowercase if valid, or <c>null</c> when unset.
        /// </summary>
        public static string? ResolveExplicitEffort()
        {
            if (IsValidEffort(_current.Value, out string scoped))
            {
                return scoped;
            }

            if (IsValidEffort(AppState.ActiveEffort, out string global))
            {
                return global;
            }

            return null;
        }

        /// <summary>
        /// Resolves the effective effort level using priority:
        /// <see cref="Current"/> ?? <see cref="AppState.ActiveEffort"/> ?? model slug suffix ?? <paramref name="defaultEffort"/>.
        /// </summary>
        public static string ResolveEffectiveEffort(string? model, string defaultEffort = "high")
        {
            string? explicitEffort = ResolveExplicitEffort();
            if (explicitEffort != null)
            {
                return explicitEffort;
            }

            if (!string.IsNullOrWhiteSpace(model))
            {
                string trimmed = model.Trim();
                if (trimmed.EndsWith("-xhigh", StringComparison.OrdinalIgnoreCase)) return "xhigh";
                if (trimmed.EndsWith("-max", StringComparison.OrdinalIgnoreCase)) return "max";
                if (trimmed.EndsWith("-low", StringComparison.OrdinalIgnoreCase)) return "low";
                if (trimmed.EndsWith("-medium", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.EndsWith("-med", StringComparison.OrdinalIgnoreCase)) return "medium";
                if (trimmed.EndsWith("-high", StringComparison.OrdinalIgnoreCase)) return "high";
            }

            return IsValidEffort(defaultEffort, out string fallback) ? fallback : "high";
        }

        /// <summary>
        /// Pushes an async-local reasoning effort override for the duration of the returned disposable scope.
        /// </summary>
        public static IDisposable Begin(string? effort)
        {
            if (string.IsNullOrWhiteSpace(effort) || !IsValidEffort(effort, out string normalized))
            {
                return NoopDisposable.Instance;
            }

            string? prior = _current.Value;
            _current.Value = normalized;
            return new ScopeLease(prior);
        }

        private sealed class ScopeLease : IDisposable
        {
            private readonly string? _prior;
            private int _disposed;

            public ScopeLease(string? prior)
            {
                _prior = prior;
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                {
                    _current.Value = _prior;
                }
            }
        }

        private sealed class NoopDisposable : IDisposable
        {
            public static readonly NoopDisposable Instance = new();
            public void Dispose() { }
        }
    }
}
