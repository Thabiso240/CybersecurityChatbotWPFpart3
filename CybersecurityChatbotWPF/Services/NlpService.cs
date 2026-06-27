namespace CybersecurityChatbotWPF.Services
{
    /// <summary>
    /// NLP Simulation Service — Task 3 of Part 3.
    ///
    /// Recognises user intent from natural-language input using keyword detection
    /// and simple string manipulation (string.Contains, Regex, normalisation).
    ///
    /// Recognised intents
    /// ──────────────────
    ///   AddTask        — user wants to add a cybersecurity task
    ///   SetReminder    — user wants to set a reminder on a task
    ///   ViewTasks      — user wants to see their task list
    ///   StartQuiz      — user wants to start the quiz mini-game
    ///   QuizAnswer     — user is answering a quiz question (A/B/C/D or True/False)
    ///   ShowLog        — user wants to see the activity log
    ///   DeleteTask     — user wants to delete a task
    ///   CompleteTask   — user wants to mark a task as done
    ///   ClearChat      — user wants to clear the chat
    ///   Unknown        — none of the above matched; fall through to ResponseEngine
    /// </summary>
    public class NlpService
    {
        // ── Intent enum ──────────────────────────────────────────────────────────

        public enum Intent
        {
            AddTask,
            SetReminder,
            ViewTasks,
            StartQuiz,
            QuizAnswer,
            ShowLog,
            DeleteTask,
            CompleteTask,
            ClearChat,
            Unknown
        }

        // ── Keyword maps ─────────────────────────────────────────────────────────
        // Each entry is an array of phrases; any match wins.

        private static readonly string[] AddTaskPhrases =
        {
            "add task", "create task", "new task", "add a task", "create a task",
            "add reminder", "set a task", "setup task", "i need to", "remind me to",
            "add to my tasks", "add to tasks", "note to self", "todo:"
        };

        private static readonly string[] SetReminderPhrases =
        {
            "remind me in", "set reminder", "set a reminder", "reminder for",
            "remind me", "alert me", "notify me"
        };

        private static readonly string[] ViewTasksPhrases =
        {
            "view tasks", "show tasks", "list tasks", "my tasks", "see my tasks",
            "what tasks", "display tasks", "show my tasks", "all tasks",
            "pending tasks", "what do i need to do"
        };

        private static readonly string[] StartQuizPhrases =
        {
            "start quiz", "begin quiz", "play quiz", "take quiz", "quiz me",
            "test me", "cybersecurity quiz", "start game", "start the quiz",
            "want to play", "trivia"
        };

        private static readonly string[] ShowLogPhrases =
        {
            "show activity log", "activity log", "show log", "view log",
            "what have you done", "what did you do", "history", "recent actions",
            "log", "show history", "bot actions", "your actions"
        };

        private static readonly string[] DeleteTaskPhrases =
        {
            "delete task", "remove task", "cancel task", "drop task",
            "get rid of task", "erase task"
        };

        private static readonly string[] CompleteTaskPhrases =
        {
            "complete task", "mark done", "mark complete", "finished task",
            "done with task", "task complete", "mark as done", "mark as complete",
            "tick off task", "completed task"
        };

        private static readonly string[] ClearChatPhrases =
        {
            "clear chat", "clear screen", "wipe chat", "reset chat",
            "start over", "new conversation"
        };

        // ── Single-letter / T-F answer detection patterns ────────────────────────
        private static readonly System.Text.RegularExpressions.Regex AnswerRegex =
            new(@"^\s*([a-dA-D]|\btrue\b|\bfalse\b)\s*[.!]?\s*$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Classifies the user's intent given normalised (lower-case, trimmed) input.
        /// </summary>
        public Intent Classify(string normalised)
        {
            if (MatchesAny(normalised, ClearChatPhrases))     return Intent.ClearChat;
            if (MatchesAny(normalised, ShowLogPhrases))        return Intent.ShowLog;
            if (MatchesAny(normalised, StartQuizPhrases))      return Intent.StartQuiz;
            if (MatchesAny(normalised, DeleteTaskPhrases))     return Intent.DeleteTask;
            if (MatchesAny(normalised, CompleteTaskPhrases))   return Intent.CompleteTask;
            if (MatchesAny(normalised, ViewTasksPhrases))      return Intent.ViewTasks;
            if (MatchesAny(normalised, SetReminderPhrases))    return Intent.SetReminder;
            if (MatchesAny(normalised, AddTaskPhrases))        return Intent.AddTask;
            if (AnswerRegex.IsMatch(normalised))               return Intent.QuizAnswer;

            return Intent.Unknown;
        }

        /// <summary>
        /// Extracts the task title from natural-language add-task phrases.
        /// E.g. "Add a task to enable two-factor authentication" → "enable two-factor authentication"
        /// Returns null if no title could be extracted.
        /// </summary>
        public string? ExtractTaskTitle(string input)
        {
            string lower = input.ToLower();

            // Patterns to strip from the beginning
            string[] prefixPatterns =
            {
                "add task to ", "add a task to ", "create task to ", "create a task to ",
                "new task: ", "new task to ", "note to self: ", "todo: ",
                "add task ", "create task ", "new task ", "set a task to ",
                "remind me to ", "i need to "
            };

            foreach (string prefix in prefixPatterns)
            {
                if (lower.Contains(prefix))
                {
                    int start = lower.IndexOf(prefix, StringComparison.Ordinal) + prefix.Length;
                    string extracted = input[start..].Trim().TrimEnd('.', '!', '?');
                    if (extracted.Length > 2)
                        return CapFirst(extracted);
                }
            }

            return null;
        }

        /// <summary>
        /// Extracts a reminder duration in days from phrases like "in 3 days" / "in a week".
        /// Returns null if nothing could be parsed.
        /// </summary>
        public int? ExtractReminderDays(string input)
        {
            string lower = input.ToLower();

            // Named durations
            if (lower.Contains("tomorrow"))   return 1;
            if (lower.Contains("in a week") ||
                lower.Contains("next week"))  return 7;
            if (lower.Contains("in a month") ||
                lower.Contains("next month")) return 30;

            // Numeric: "in 5 days" / "5 days" / "5-day"
            var match = System.Text.RegularExpressions.Regex.Match(lower, @"in\s+(\d+)\s+day");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int d) && d > 0)
                return d;

            // "remind me in X days" without "in" prefix captured
            match = System.Text.RegularExpressions.Regex.Match(lower, @"(\d+)\s+day");
            if (match.Success && int.TryParse(match.Groups[1].Value, out d) && d > 0)
                return d;

            return null;
        }

        /// <summary>
        /// Extracts a task ID number from input like "delete task 3" or "complete #2".
        /// Returns null if no number found.
        /// </summary>
        public int? ExtractTaskId(string input)
        {
            var match = System.Text.RegularExpressions.Regex.Match(input, @"#?(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int id))
                return id;
            return null;
        }

        /// <summary>
        /// Maps a quiz answer string (A/B/C/D or true/false) to a zero-based index.
        /// Returns -1 if the input cannot be parsed as a valid answer.
        /// </summary>
        public int ParseQuizAnswer(string input)
        {
            string s = input.Trim().ToLower();
            if (s.StartsWith("a")) return 0;
            if (s.StartsWith("b")) return 1;
            if (s.StartsWith("c")) return 2;
            if (s.StartsWith("d")) return 3;
            if (s == "true")       return 0;
            if (s == "false")      return 1;
            return -1;
        }

        // ── Private helpers ──────────────────────────────────────────────────────

        private static bool MatchesAny(string input, string[] phrases) =>
            phrases.Any(p => input.Contains(p, StringComparison.OrdinalIgnoreCase));

        private static string CapFirst(string s) =>
            string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];
    }
}
