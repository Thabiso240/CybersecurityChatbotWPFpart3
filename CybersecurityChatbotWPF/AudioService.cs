using System.IO;
using System.Media;

namespace CybersecurityChatbotWPF
{
    /// <summary>
    /// Plays the WAV greeting audio on startup (Part 1 requirement).
    /// Silently swallows exceptions so audio failure never crashes the app.
    /// </summary>
    public static class AudioService
    {
        public static void PlayGreeting()
        {
            try
            {
                string wavPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Resources", "greeting.wav");

                if (File.Exists(wavPath))
                {
                    SoundPlayer player = new(wavPath);
                    player.Play();
                }
            }
            catch
            {
                // Audio is optional — never crash the app over it
            }
        }
    }
}
