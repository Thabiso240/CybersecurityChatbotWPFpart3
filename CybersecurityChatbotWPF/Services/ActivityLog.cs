namespace CybersecurityChatbotWPF.Services
{
    /// <summary>
    /// Records chatbot actions for the Activity Log feature (Task 4 — Part 3).
    ///
    /// Stores up to 50 entries in memory; the "show log" command displays the
    /// most recent 10. Each entry is timestamped automatically on insertion.
    /// </summary>
    public class ActivityLog
    {
        private readonly List<(DateTime At, string Entry)> _entries = new();
        private const int MaxDisplayCount = 10;
        private const int MaxStoredCount  = 50;

        // ── Writing ──────────────────────────────────────────────────────────────

        /// <summary>Appends a new log entry with the current timestamp.</summary>
        public void Record(string description)
        {
            _entries.Add((DateTime.Now, description));
            // Keep memory bounded
            if (_entries.Count > MaxStoredCount)
                _entries.RemoveAt(0);
        }

        // ── Reading ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns a formatted string of the most recent entries for display in chat.
        /// Shows up to <see cref="MaxDisplayCount"/> entries newest-first.
        /// </summary>
        public string GetFormattedLog()
        {
            if (_entries.Count == 0)
                return "📋 No activity recorded yet. Start a quiz, add a task, or explore a topic!";

            var recent = _entries
                .TakeLast(MaxDisplayCount)
                .Reverse()
                .ToList();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("📋 Recent Activity Log:");
            sb.AppendLine(new string('─', 42));

            for (int i = 0; i < recent.Count; i++)
            {
                var (at, entry) = recent[i];
                sb.AppendLine($"  {i + 1}. [{at:HH:mm:ss}] {entry}");
            }

            if (_entries.Count > MaxDisplayCount)
                sb.AppendLine($"\n  (Showing {MaxDisplayCount} of {_entries.Count} total entries)");

            return sb.ToString().TrimEnd();
        }

        /// <summary>Returns the raw entry list for external use (e.g., the log window).</summary>
        public IReadOnlyList<(DateTime At, string Entry)> AllEntries =>
            _entries.AsReadOnly();

        /// <summary>Total number of logged entries.</summary>
        public int Count => _entries.Count;
    }
}
