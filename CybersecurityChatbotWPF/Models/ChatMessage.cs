namespace CybersecurityChatbotWPF.Models
{
    /// <summary>
    /// Represents a single message in the chat session.
    /// Used to distinguish bot messages from user messages for rendering.
    /// </summary>
    public class ChatMessage
    {
        public string  Text      { get; set; } = string.Empty;
        public bool    IsBot     { get; set; }
        public DateTime SentAt  { get; set; } = DateTime.Now;
    }
}
