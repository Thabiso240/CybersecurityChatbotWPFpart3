namespace CybersecurityChatbotWPF.Models
{
    /// <summary>
    /// Represents a single quiz question for the Cybersecurity Mini-Game (Task 2).
    /// Supports both multiple-choice and true/false formats.
    /// </summary>
    public class QuizQuestion
    {
        public string       QuestionText    { get; set; } = string.Empty;
        /// <summary>All answer options displayed to the user.</summary>
        public List<string> Options         { get; set; } = new();
        /// <summary>Zero-based index of the correct answer in Options.</summary>
        public int          CorrectIndex    { get; set; }
        /// <summary>Brief explanation shown after the user answers.</summary>
        public string       Explanation     { get; set; } = string.Empty;
        public bool         IsTrueFalse     { get; set; }
    }
}
