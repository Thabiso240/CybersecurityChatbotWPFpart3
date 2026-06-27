namespace CybersecurityChatbotWPF.Models
{
    /// <summary>
    /// Represents a cybersecurity task managed by the Task Assistant (Task 1).
    /// Stored in and retrieved from the SQLite database.
    /// </summary>
    public class CyberTask
    {
        public int      Id          { get; set; }
        public string   Title       { get; set; } = string.Empty;
        public string   Description { get; set; } = string.Empty;
        /// <summary>Optional reminder date/time. Null means no reminder set.</summary>
        public DateTime? ReminderAt  { get; set; }
        public bool     IsCompleted { get; set; }
        public DateTime CreatedAt   { get; set; } = DateTime.Now;

        /// <summary>Formatted reminder string for display; "No reminder" if none set.</summary>
        public string ReminderDisplay =>
            ReminderAt.HasValue
                ? $"Reminder: {ReminderAt.Value:dd MMM yyyy}"
                : "No reminder";

        /// <summary>Status badge shown in the task list.</summary>
        public string StatusDisplay => IsCompleted ? "✅ Done" : "⏳ Pending";
    }
}
