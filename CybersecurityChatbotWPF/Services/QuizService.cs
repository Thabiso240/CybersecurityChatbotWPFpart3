using CybersecurityChatbotWPF.Models;

namespace CybersecurityChatbotWPF.Services
{
    /// <summary>
    /// Manages the Cybersecurity Mini-Game (Quiz) — Task 2 of Part 3.
    ///
    /// Contains 15 questions (mix of multiple-choice and true/false) covering
    /// phishing, password safety, safe browsing, social engineering, malware,
    /// 2FA, privacy, ransomware, and scam awareness.
    ///
    /// The game presents one question at a time and returns immediate feedback
    /// after each answer. A final score and feedback message is produced at the
    /// end of the game.
    /// </summary>
    public class QuizService
    {
        // ── State ────────────────────────────────────────────────────────────────
        private List<QuizQuestion> _questions = new();
        private int  _currentIndex = 0;
        private int  _score        = 0;
        private bool _inProgress   = false;

        public bool InProgress  => _inProgress;
        public int  TotalCount  => _questions.Count;
        public int  CurrentNumber => _currentIndex + 1;

        // ── Question bank ────────────────────────────────────────────────────────

        private static readonly List<QuizQuestion> QuestionBank = new()
        {
            // ── Multiple-choice ──────────────────────────────────────────────────
            new QuizQuestion
            {
                QuestionText = "What should you do if you receive an email asking for your password?",
                Options      = new() { "A) Reply with your password", "B) Delete the email",
                                       "C) Report the email as phishing", "D) Ignore it" },
                CorrectIndex = 2,
                Explanation  = "Reporting phishing emails helps protect others. " +
                               "No legitimate organisation ever asks for your password via email.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "Which of the following makes the STRONGEST password?",
                Options      = new() { "A) password123", "B) YourBirthday2000",
                                       "C) Tr0ub4dor&3!", "D) admin" },
                CorrectIndex = 2,
                Explanation  = "A strong password mixes uppercase, lowercase, numbers, and symbols, " +
                               "and avoids dictionary words or personal information.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "What does HTTPS in a website URL indicate?",
                Options      = new() { "A) The site is government-owned",
                                       "B) The connection is encrypted",
                                       "C) The site is safe from all threats",
                                       "D) The site has been verified by Google" },
                CorrectIndex = 1,
                Explanation  = "HTTPS means the connection between your browser and the server is " +
                               "encrypted using TLS. It does NOT mean the site itself is trustworthy.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "Which 2FA method is MOST vulnerable to SIM-swap attacks?",
                Options      = new() { "A) Authenticator app (e.g. Google Authenticator)",
                                       "B) Hardware security key",
                                       "C) SMS one-time PIN",
                                       "D) Biometric fingerprint" },
                CorrectIndex = 2,
                Explanation  = "SMS-based 2FA can be intercepted if an attacker convinces your " +
                               "mobile carrier to transfer your number to their SIM. " +
                               "Authenticator apps are far more secure.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "You find a USB drive in the car park. What should you do?",
                Options      = new() { "A) Plug it into your PC to see what is on it",
                                       "B) Hand it to IT or dispose of it safely",
                                       "C) Keep it — it might have useful files",
                                       "D) Plug it into a colleague's PC instead" },
                CorrectIndex = 1,
                Explanation  = "Unknown USB drives are a classic attack vector called a " +
                               "'USB drop attack'. Plugging one in can silently install malware " +
                               "within seconds.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "A caller says they are from your bank and asks you to verify your card number. What do you do?",
                Options      = new() { "A) Provide the details — the bank needs to verify you",
                                       "B) Hang up and call the number on the back of your card",
                                       "C) Give only the last four digits",
                                       "D) Ask them to send an email instead" },
                CorrectIndex = 1,
                Explanation  = "Hang up and call the official number on your card or statement. " +
                               "Attackers can spoof caller IDs to appear as your bank.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "What is 'social engineering' in a cybersecurity context?",
                Options      = new() { "A) Building social media platforms",
                                       "B) Manipulating people into revealing confidential information",
                                       "C) Hacking using specialised software tools",
                                       "D) Engineering new social networks" },
                CorrectIndex = 1,
                Explanation  = "Social engineering exploits human psychology rather than " +
                               "technical vulnerabilities. Examples include phishing, pretexting, " +
                               "and baiting.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "What is ransomware?",
                Options      = new() { "A) Software that speeds up your computer",
                                       "B) Malware that encrypts your files and demands payment",
                                       "C) A type of antivirus software",
                                       "D) A government surveillance tool" },
                CorrectIndex = 1,
                Explanation  = "Ransomware encrypts your files and demands a ransom for the " +
                               "decryption key. Regular offline backups are the best defence.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "Which of these is the SAFEST way to store your passwords?",
                Options      = new() { "A) Write them in a notebook kept at your desk",
                                       "B) Save them in a text file on your desktop",
                                       "C) Use a reputable password manager",
                                       "D) Use the same password everywhere so it's easy to remember" },
                CorrectIndex = 2,
                Explanation  = "A password manager securely encrypts all your passwords behind " +
                               "one strong master password, and can generate unique passwords for " +
                               "each account.",
                IsTrueFalse  = false
            },
            new QuizQuestion
            {
                QuestionText = "How often should you review your social media privacy settings?",
                Options      = new() { "A) Never — set and forget",
                                       "B) Once every five years",
                                       "C) At least every six months",
                                       "D) Only when you change your password" },
                CorrectIndex = 2,
                Explanation  = "Platforms frequently change their privacy policies and default " +
                               "settings. Reviewing every six months ensures your personal " +
                               "information stays protected.",
                IsTrueFalse  = false
            },

            // ── True / False ─────────────────────────────────────────────────────
            new QuizQuestion
            {
                QuestionText = "TRUE or FALSE: It is safe to reuse the same password on multiple websites as long as it is strong.",
                Options      = new() { "A) True", "B) False" },
                CorrectIndex = 1,
                Explanation  = "FALSE. If one site is breached, attackers use the stolen credentials " +
                               "on other sites (credential stuffing). Always use unique passwords.",
                IsTrueFalse  = true
            },
            new QuizQuestion
            {
                QuestionText = "TRUE or FALSE: A padlock icon in the browser address bar means a website is completely safe to use.",
                Options      = new() { "A) True", "B) False" },
                CorrectIndex = 1,
                Explanation  = "FALSE. The padlock only means the connection is encrypted (HTTPS). " +
                               "Fraudulent websites can also use HTTPS. Always verify the domain name.",
                IsTrueFalse  = true
            },
            new QuizQuestion
            {
                QuestionText = "TRUE or FALSE: Paying a ransomware attacker guarantees you will get your files back.",
                Options      = new() { "A) True", "B) False" },
                CorrectIndex = 1,
                Explanation  = "FALSE. Many victims never receive a decryption key after paying. " +
                               "Paying also funds criminal activity and marks you as a willing victim.",
                IsTrueFalse  = true
            },
            new QuizQuestion
            {
                QuestionText = "TRUE or FALSE: Public Wi-Fi networks are safe for online banking as long as the website uses HTTPS.",
                Options      = new() { "A) True", "B) False" },
                CorrectIndex = 1,
                Explanation  = "FALSE. Public Wi-Fi can be monitored or spoofed. Use a VPN on " +
                               "public networks, or wait until you are on a trusted private connection.",
                IsTrueFalse  = true
            },
            new QuizQuestion
            {
                QuestionText = "TRUE or FALSE: An email appearing to come from your CEO's address is always genuinely from your CEO.",
                Options      = new() { "A) True", "B) False" },
                CorrectIndex = 1,
                Explanation  = "FALSE. Email 'From' headers can be spoofed. Business Email " +
                               "Compromise (BEC) attacks impersonate executives to trick employees " +
                               "into transferring money or sharing data. Always verify through a " +
                               "secondary channel.",
                IsTrueFalse  = true
            }
        };

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>Starts a new quiz session with all questions shuffled.</summary>
        public void StartQuiz()
        {
            _questions = QuestionBank.OrderBy(_ => Guid.NewGuid()).ToList();
            _currentIndex = 0;
            _score        = 0;
            _inProgress   = true;
        }

        /// <summary>Returns the current question, or null if the quiz is not in progress.</summary>
        public QuizQuestion? GetCurrentQuestion() =>
            _inProgress && _currentIndex < _questions.Count
                ? _questions[_currentIndex]
                : null;

        /// <summary>
        /// Submits an answer (zero-based index) for the current question.
        /// Returns a feedback string and advances to the next question.
        /// If the quiz ends, <see cref="InProgress"/> becomes false.
        /// </summary>
        public string SubmitAnswer(int selectedIndex)
        {
            if (!_inProgress || _currentIndex >= _questions.Count)
                return "No active quiz. Type 'start quiz' to begin!";

            QuizQuestion q       = _questions[_currentIndex];
            bool         correct = selectedIndex == q.CorrectIndex;
            if (correct) _score++;

            string feedback = correct
                ? $"✅ Correct! {q.Explanation}"
                : $"❌ Incorrect. The correct answer was: {q.Options[q.CorrectIndex]}\n{q.Explanation}";

            _currentIndex++;

            if (_currentIndex >= _questions.Count)
            {
                _inProgress = false;
                return feedback + "\n\n" + BuildFinalScore();
            }

            return feedback;
        }

        /// <summary>Returns the score summary with motivational feedback.</summary>
        public string BuildFinalScore()
        {
            int    total      = _questions.Count;
            double percentage = (double)_score / total * 100;

            string verdict = percentage switch
            {
                >= 90 => "🏆 Outstanding! You are a true cybersecurity pro!",
                >= 70 => "👍 Great job! You have a solid understanding of cybersecurity.",
                >= 50 => "📚 Not bad, but there is room to improve. Keep learning to stay safe!",
                _     => "🔒 Cybersecurity knowledge needs work. Review the topics and try again!"
            };

            return $"🎯 Quiz Complete!\n\n" +
                   $"Your Score: {_score} / {total} ({percentage:F0}%)\n\n" +
                   verdict;
        }

        /// <summary>Aborts an in-progress quiz and resets state.</summary>
        public void AbortQuiz()
        {
            _inProgress   = false;
            _currentIndex = 0;
            _score        = 0;
            _questions.Clear();
        }
    }
}
