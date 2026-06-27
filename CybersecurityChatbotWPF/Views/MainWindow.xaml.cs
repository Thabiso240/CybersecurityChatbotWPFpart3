using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using CybersecurityChatbotWPF;
using CybersecurityChatbotWPF.Data;
using CybersecurityChatbotWPF.Models;
using CybersecurityChatbotWPF.Services;

namespace CybersecurityChatbotWPF.Views
{
    /// <summary>
    /// Code-behind for the main application window — Part 3.
    ///
    /// Part 3 additions over Part 2:
    ///   • Sidebar navigation between Chat / Task Manager / Quiz / Activity Log panels
    ///   • Task Manager panel: GUI form to add, view, complete, and delete tasks
    ///   • Quiz panel:         question display, A–D buttons, score tracking
    ///   • Activity Log panel: scrollable timestamped action history
    ///   • All new actions are routed through the ResponseEngine and NlpService,
    ///     and every significant action is recorded to the ActivityLog.
    ///
    /// Part 1 + 2 features retained in full.
    /// </summary>
    public partial class MainWindow : Window
    {
        // ── Core services ──────────────────────────────────────────────────────
        private readonly UserMemory     _memory;
        private readonly TaskDatabase   _db;
        private readonly ActivityLog    _activityLog;
        private readonly ResponseEngine _engine;

        // ── Chat animation queue ───────────────────────────────────────────────
        private readonly Queue<string> _botQueue   = new();
        private bool                   _isAnimating = false;

        // ── Startup state ──────────────────────────────────────────────────────
        private bool _awaitingName = true;

        // ── Quiz state (mirrors QuizService) ──────────────────────────────────
        private int  _quizScore        = 0;
        private int  _quizAnswered     = 0;
        private int  _quizTotal        = 0;
        private bool _quizActive       = false;
        // Track current question index for the GUI buttons
        private CybersecurityChatbotWPF.Models.QuizQuestion? _currentGuiQuestion;

        // ── Task reminder date selected in DatePicker ─────────────────────────
        private DateTime? _selectedReminderDate = null;

        // ─────────────────────────────────────────────────────────────────────
        // CONSTRUCTOR
        // ─────────────────────────────────────────────────────────────────────

        public MainWindow()
        {
            InitializeComponent();

            _memory      = new UserMemory();
            _db          = new TaskDatabase();
            _activityLog = new ActivityLog();
            _engine      = new ResponseEngine(_memory, _db, _activityLog);

            // Subscribe to the delegate event (Part 2 requirement — retained)
            _engine.OnResponseSelected += HandleResponseSelected;

            // Play WAV greeting (Part 1 requirement — retained)
            AudioService.PlayGreeting();

            Loaded += OnWindowLoaded;
        }

        // ─────────────────────────────────────────────────────────────────────
        // STARTUP
        // ─────────────────────────────────────────────────────────────────────

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            BuildTopicButtons();
            ShowWelcomeMessages();
            SetNavHighlight(NavChat);
        }

        private void ShowWelcomeMessages()
        {
            QueueBotMessage(
                "╔══════════════════════════════════════════════════╗\n" +
                "║   Welcome to the Cybersecurity Awareness Bot!   ║\n" +
                "║   Your trusted guide to staying safe online.    ║\n" +
                "╚══════════════════════════════════════════════════╝");

            QueueBotMessage(
                "I am here to educate you about cybersecurity topics relevant to South Africa — " +
                "including passwords, phishing, privacy, malware, scams, safe browsing, " +
                "ransomware, two-factor authentication, and social engineering. 🛡️\n\n" +
                "NEW in Part 3:\n" +
                "  • 📋 Task Manager  — add & track cybersecurity tasks (sidebar or 'add task')\n" +
                "  • 🎮 Mini Quiz     — test your knowledge ('start quiz')\n" +
                "  • 📜 Activity Log  — see what I've done ('show activity log')");

            QueueBotMessage("Before we begin, could you please tell me your name?");
            FlushQueue();
        }

        // ─────────────────────────────────────────────────────────────────────
        // NAVIGATION
        // ─────────────────────────────────────────────────────────────────────

        private void NavChat_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(ChatPanel_Page);
            PageTitle.Text    = "💬  Chat";
            PageSubtitle.Text = "Ask about cybersecurity topics, tasks, quiz, and more";
            SetNavHighlight(NavChat);
        }

        private void NavTasks_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(TaskPanel_Page);
            PageTitle.Text    = "📋  Task Manager";
            PageSubtitle.Text = "Add, view, complete, and delete your cybersecurity tasks";
            SetNavHighlight(NavTasks);
            RefreshTaskListPanel();
        }

        private void NavQuiz_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(QuizPanel_Page);
            PageTitle.Text    = "🎮  Cybersecurity Mini-Game";
            PageSubtitle.Text = "Test your knowledge — 15 questions, one at a time";
            SetNavHighlight(NavQuiz);
        }

        private void NavLog_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(LogPanel_Page);
            PageTitle.Text    = "📜  Activity Log";
            PageSubtitle.Text = "Recent actions taken by the chatbot";
            SetNavHighlight(NavLog);
            RebuildLogPanel();
        }

        private void ShowPanel(Grid panel)
        {
            ChatPanel_Page.Visibility  = Visibility.Collapsed;
            TaskPanel_Page.Visibility  = Visibility.Collapsed;
            QuizPanel_Page.Visibility  = Visibility.Collapsed;
            LogPanel_Page.Visibility   = Visibility.Collapsed;
            panel.Visibility           = Visibility.Visible;
        }

        private void SetNavHighlight(Button active)
        {
            foreach (Button b in new[] { NavChat, NavTasks, NavQuiz, NavLog })
            {
                b.Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E));
                b.Background = Brushes.Transparent;
            }
            active.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xD4, 0xFF));
            active.Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28));
        }

        // ─────────────────────────────────────────────────────────────────────
        // CHAT — message queue and animation  (unchanged from Part 2)
        // ─────────────────────────────────────────────────────────────────────

        private void QueueBotMessage(string text) => _botQueue.Enqueue(text);

        private void FlushQueue()
        {
            if (_isAnimating || _botQueue.Count == 0) return;
            _isAnimating = true;
            AnimateBotMessage(_botQueue.Dequeue());
        }

        private void AnimateBotMessage(string fullText)
        {
            Border bubble = BuildBotBubble(out TextBlock contentBlock);
            ChatPanel.Children.Add(bubble);
            ScrollToBottom();

            int index = 0;
            DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(10) };

            timer.Tick += (_, _) =>
            {
                if (index < fullText.Length)
                {
                    contentBlock.Text += fullText[index++];
                    if (index % 12 == 0) ScrollToBottom();
                }
                else
                {
                    timer.Stop();
                    _isAnimating = false;
                    ScrollToBottom();
                    FlushQueue();
                }
            };
            timer.Start();
        }

        // ─────────────────────────────────────────────────────────────────────
        // CHAT — send / input handling
        // ─────────────────────────────────────────────────────────────────────

        private void SendMessage()
        {
            string text = InputBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(text)) return;

            InputBox.Clear();
            PlaceholderText.Visibility = Visibility.Visible;
            AppendUserBubble(text);

            // ── Name collection flow ──────────────────────────────────────────
            if (_awaitingName)
            {
                string name = ExtractFirstWord(text);
                _memory.UserName        = name;
                _awaitingName           = false;
                UserNameSidebar.Text    = name;

                _activityLog.Record($"Session started. User identified as '{name}'.");

                QueueBotMessage(
                    $"Great to meet you, {name}! 👋 I am your Cybersecurity Awareness Assistant.\n\n" +
                    "You can chat here, or use the sidebar to manage tasks, take the quiz, " +
                    "or review the activity log.\n\n" +
                    "Type 'help' to see everything I can do!");

                FlushQueue();
                return;
            }

            // ── Route to engine ───────────────────────────────────────────────
            string response = _engine.GetResponse(text);

            // Special sentinel: engine signals a clear-chat request
            if (response == "__CLEAR_CHAT__")
            {
                ClearChat();
                return;
            }

            RefreshStatusBar();
            QueueBotMessage(response);
            FlushQueue();

            // If the engine just started a quiz, switch to quiz panel
            if (response.Contains("Quiz started!") || response.Contains("Quiz started."))
            {
                NavQuiz_Click(this, new RoutedEventArgs());
                RebuildQuizPanel();
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e) => SendMessage();

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                e.Handled = true;
                SendMessage();
            }
        }

        private void InputBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            PlaceholderText.Visibility = string.IsNullOrEmpty(InputBox.Text)
                ? Visibility.Visible : Visibility.Hidden;
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e) => ClearChat();

        private void ClearChat()
        {
            ChatPanel.Children.Clear();
            _memory.ClearSessionTopics();
            TopicLabel.Text = "None yet";
            MoodLabel.Text  = "😐 Neutral";
            _activityLog.Record("Chat cleared by user.");

            QueueBotMessage(
                $"Chat cleared! I still remember who you are, {_memory.UserName}. 😊 " +
                "What topic would you like to cover next?");
            FlushQueue();
        }

        // ─────────────────────────────────────────────────────────────────────
        // QUICK TOPIC BUTTONS
        // ─────────────────────────────────────────────────────────────────────

        private void BuildTopicButtons()
        {
            var topics = new List<(string Label, string Query)>
            {
                ("🔑 Passwords",          "Tell me about password safety"),
                ("🎣 Phishing",           "Tell me about phishing"),
                ("🔒 Privacy",            "Tell me about privacy"),
                ("🦠 Malware",            "Tell me about malware"),
                ("⚠️ Scams",              "Tell me about scams"),
                ("🌐 Safe Browsing",      "Tell me about safe browsing"),
                ("💾 Ransomware",         "Tell me about ransomware"),
                ("📱 2FA",                "Tell me about 2FA"),
                ("🎭 Social Engineering", "Tell me about social engineering"),
                ("🎮 Start Quiz",         "start quiz"),
                ("📋 My Tasks",           "view tasks"),
                ("📜 Activity Log",       "show activity log"),
            };

            foreach ((string label, string query) in topics)
            {
                Button btn = new()
                {
                    Content = label,
                    Style   = (Style)FindResource("TopicButton"),
                    Tag     = query
                };
                btn.Click += TopicButton_Click;
                TopicButtonsPanel.Children.Add(btn);
            }
        }

        private void TopicButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: string query })
            {
                InputBox.Text = query;
                SendMessage();
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // DELEGATE CALLBACK  (Part 2 requirement — retained)
        // ─────────────────────────────────────────────────────────────────────

        private void HandleResponseSelected(string topic, string response)
        {
            Dispatcher.InvokeAsync(() => TopicLabel.Text = CapFirst(topic));
        }

        // ─────────────────────────────────────────────────────────────────────
        // STATUS BAR UPDATE
        // ─────────────────────────────────────────────────────────────────────

        private void RefreshStatusBar()
        {
            UserNameSidebar.Text = _memory.UserName;

            (string moodText, Color moodColour) = _memory.DetectedSentiment switch
            {
                "worried"    => ("😟 Worried",    Color.FromRgb(0xFF, 0x44, 0x44)),
                "frustrated" => ("😤 Frustrated", Color.FromRgb(0xFF, 0xA5, 0x00)),
                "curious"    => ("🤔 Curious",    Color.FromRgb(0x00, 0xD4, 0xFF)),
                "positive"   => ("😊 Positive",   Color.FromRgb(0x00, 0xFF, 0x88)),
                _            => ("😐 Neutral",    Color.FromRgb(0x8B, 0x94, 0x9E))
            };

            MoodLabel.Text       = moodText;
            MoodLabel.Foreground = new SolidColorBrush(moodColour);

            if (!string.IsNullOrWhiteSpace(_memory.LastTopic))
                TopicLabel.Text = CapFirst(_memory.LastTopic);

            _engine.ResetSentiment();
        }

        // ─────────────────────────────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════════
        // TASK MANAGER PANEL
        // ══════════════════════════════════════════════════════════════════════
        // ─────────────────────────────────────────────────────────────────────

        private void ReminderDatePicker_Changed(object? sender, SelectionChangedEventArgs e)
        {
            _selectedReminderDate = ReminderDatePicker.SelectedDate;
        }

        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            string title = TaskTitleBox.Text.Trim();
            string desc  = TaskDescBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                TaskStatusLabel.Text = "⚠️ Please enter a task title.";
                return;
            }
            if (string.IsNullOrWhiteSpace(desc))
                desc = title;

            CyberTask task = new()
            {
                Title       = title,
                Description = desc,
                ReminderAt  = _selectedReminderDate,
                IsCompleted = false,
                CreatedAt   = DateTime.Now
            };

            int id = _db.AddTask(task);
            string logMsg = $"Task added via Task Manager: '{title}' (ID:{id}). " +
                            (_selectedReminderDate.HasValue
                                ? $"Reminder: {_selectedReminderDate.Value:dd MMM yyyy}"
                                : "No reminder.");
            _activityLog.Record(logMsg);

            // Reset form
            TaskTitleBox.Clear();
            TaskDescBox.Clear();
            TitlePlaceholder.Visibility = Visibility.Visible;
            DescPlaceholder.Visibility  = Visibility.Visible;
            ReminderDatePicker.SelectedDate = null;
            _selectedReminderDate           = null;

            TaskStatusLabel.Text = $"✅ Task '{title}' added!";
            RefreshTaskListPanel();
        }

        private void RefreshTasks_Click(object sender, RoutedEventArgs e)
        {
            RefreshTaskListPanel();
            TaskStatusLabel.Text = "🔄 Refreshed.";
        }

        private void RefreshTaskListPanel()
        {
            TaskListPanel.Children.Clear();
            List<CyberTask> tasks = _db.GetAllTasks();

            if (tasks.Count == 0)
            {
                TaskListPanel.Children.Add(new TextBlock
                {
                    Text         = "No tasks yet. Add one above!",
                    Foreground   = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                    FontFamily   = new FontFamily("Consolas"),
                    FontSize     = 13,
                    Margin       = new Thickness(0, 20, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                return;
            }

            foreach (CyberTask task in tasks)
            {
                Border card = BuildTaskCard(task);
                TaskListPanel.Children.Add(card);
            }
        }

        private Border BuildTaskCard(CyberTask task)
        {
            // Status accent colour
            Color accent = task.IsCompleted
                ? Color.FromRgb(0x00, 0xFF, 0x88)
                : Color.FromRgb(0x00, 0xD4, 0xFF);

            // Title row
            TextBlock titleBlock = new()
            {
                Text       = task.Title,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                FontFamily = new FontFamily("Consolas"),
                FontSize   = 13,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            };

            TextBlock statusBadge = new()
            {
                Text       = task.StatusDisplay,
                Foreground = new SolidColorBrush(accent),
                FontFamily = new FontFamily("Consolas"),
                FontSize   = 11,
                FontWeight = FontWeights.Bold,
                Margin     = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel titleRow = new() { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(titleBlock);
            titleRow.Children.Add(statusBadge);

            // Meta info
            TextBlock metaBlock = new()
            {
                Text       = $"📝 {task.Description}\n⏰ {task.ReminderDisplay}  |  🕐 Added {task.CreatedAt:dd MMM yyyy}",
                Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                FontFamily = new FontFamily("Consolas"),
                FontSize   = 11,
                Margin     = new Thickness(0, 6, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };

            // Action buttons
            Button completeBtn = new()
            {
                Content  = "✅ Done",
                Style    = (Style)FindResource("GreenButton"),
                Tag      = task.Id,
                IsEnabled = !task.IsCompleted,
                Margin   = new Thickness(0, 0, 8, 0)
            };
            completeBtn.Click += TaskComplete_Click;

            Button deleteBtn = new()
            {
                Content = "🗑 Delete",
                Style   = (Style)FindResource("RedButton"),
                Tag     = task.Id
            };
            deleteBtn.Click += TaskDelete_Click;

            StackPanel btnRow = new()
            {
                Orientation = Orientation.Horizontal,
                Margin      = new Thickness(0, 10, 0, 0)
            };
            btnRow.Children.Add(completeBtn);
            btnRow.Children.Add(deleteBtn);

            // Card container
            StackPanel inner = new();
            inner.Children.Add(titleRow);
            inner.Children.Add(metaBlock);
            inner.Children.Add(btnRow);

            Border card = new()
            {
                Background      = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                BorderBrush     = new SolidColorBrush(accent),
                BorderThickness = new Thickness(2, 0, 0, 0),
                CornerRadius    = new CornerRadius(0, 6, 6, 6),
                Padding         = new Thickness(14, 12, 14, 12),
                Margin          = new Thickness(0, 0, 0, 10),
                Child           = inner
            };

            return card;
        }

        private void TaskComplete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: int id })
            {
                _db.MarkCompleted(id);
                _activityLog.Record($"Task ID:{id} marked as completed.");
                TaskStatusLabel.Text = "✅ Task marked as completed.";
                RefreshTaskListPanel();
            }
        }

        private void TaskDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: int id })
            {
                _db.DeleteTask(id);
                _activityLog.Record($"Task ID:{id} deleted.");
                TaskStatusLabel.Text = "🗑️ Task deleted.";
                RefreshTaskListPanel();
            }
        }

        // Placeholder visibility for task form inputs
        private void TaskTitleBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TitlePlaceholder != null)
                TitlePlaceholder.Visibility = string.IsNullOrEmpty(TaskTitleBox.Text)
                    ? Visibility.Visible : Visibility.Hidden;
        }

        private void TaskDescBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (DescPlaceholder != null)
                DescPlaceholder.Visibility = string.IsNullOrEmpty(TaskDescBox.Text)
                    ? Visibility.Visible : Visibility.Hidden;
        }

        // ─────────────────────────────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════════
        // QUIZ PANEL
        // ══════════════════════════════════════════════════════════════════════
        // ─────────────────────────────────────────────────────────────────────

        // We drive the quiz through a local QuizService instance in the panel
        // (separate from the one inside ResponseEngine so the GUI panel is
        //  self-contained, while chat-based quizzing goes through the engine).
        private readonly QuizService _guiQuiz = new();

        private void StartQuiz_Click(object sender, RoutedEventArgs e)
        {
            _guiQuiz.StartQuiz();
            _quizScore    = 0;
            _quizAnswered = 0;
            _quizTotal    = _guiQuiz.TotalCount;
            _quizActive   = true;

            StartQuizButton.IsEnabled = false;
            QuitQuizButton.IsEnabled  = true;

            _activityLog.Record($"Quiz started via Quiz panel ({_quizTotal} questions).");
            RebuildQuizPanel();
        }

        private void QuitQuiz_Click(object sender, RoutedEventArgs e)
        {
            _guiQuiz.AbortQuiz();
            _quizActive = false;
            StartQuizButton.IsEnabled = true;
            QuitQuizButton.IsEnabled  = false;
            _activityLog.Record("Quiz aborted by user.");

            QuizContentPanel.Children.Clear();
            QuizProgressLabel.Text = "Quiz ended early. Press 'Start Quiz' to try again!";
            QuizScoreLabel.Text    = "—";
        }

        private void RebuildQuizPanel()
        {
            QuizContentPanel.Children.Clear();
            QuizScoreLabel.Text = _quizActive
                ? $"{_quizScore} / {_quizAnswered}"
                : "—";

            if (!_quizActive)
            {
                QuizProgressLabel.Text = "Press 'Start Quiz' to begin!";
                return;
            }

            QuizQuestion? q = _guiQuiz.GetCurrentQuestion();
            if (q == null) return;

            _currentGuiQuestion = q;
            QuizProgressLabel.Text = $"Question {_guiQuiz.CurrentNumber} of {_quizTotal}";

            // Question card
            Border qCard = new()
            {
                Background      = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                BorderBrush     = new SolidColorBrush(Color.FromRgb(0x00, 0xD4, 0xFF)),
                BorderThickness = new Thickness(2, 0, 0, 0),
                CornerRadius    = new CornerRadius(0, 8, 8, 8),
                Padding         = new Thickness(20, 16, 20, 16),
                Margin          = new Thickness(0, 0, 0, 16)
            };

            StackPanel qInner = new();
            qInner.Children.Add(new TextBlock
            {
                Text         = $"❓  {q.QuestionText}",
                Foreground   = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                FontFamily   = new FontFamily("Consolas"),
                FontSize     = 14,
                TextWrapping = TextWrapping.Wrap,
                LineHeight   = 22
            });

            qCard.Child = qInner;
            QuizContentPanel.Children.Add(qCard);

            // Answer buttons
            for (int i = 0; i < q.Options.Count; i++)
            {
                int capturedIndex = i;
                Button btn = new()
                {
                    Content             = q.Options[i],
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Style               = (Style)FindResource("NavButton"),
                    Background          = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                    Foreground          = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                    Margin              = new Thickness(0, 0, 0, 8),
                    Padding             = new Thickness(16, 12, 16, 12),
                    FontFamily          = new FontFamily("Consolas"),
                    FontSize            = 13,
                    Cursor              = Cursors.Hand
                };

                Border btnBorder = new()
                {
                    Background      = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                    BorderBrush     = new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D)),
                    BorderThickness = new Thickness(1),
                    CornerRadius    = new CornerRadius(6),
                    Margin          = new Thickness(0, 0, 0, 8),
                    Child           = btn,
                    Cursor          = Cursors.Hand
                };

                btn.Click += (_, _) => SubmitQuizAnswer(capturedIndex);
                QuizContentPanel.Children.Add(btnBorder);
            }
        }

        private void SubmitQuizAnswer(int selectedIndex)
        {
            if (!_quizActive || _currentGuiQuestion == null) return;

            string feedback = _guiQuiz.SubmitAnswer(selectedIndex);
            _quizAnswered++;

            bool correct = selectedIndex == _currentGuiQuestion.CorrectIndex;
            if (correct) _quizScore++;

            _activityLog.Record(
                $"Quiz Q{_quizAnswered}: answered '{_currentGuiQuestion.Options[selectedIndex]}' " +
                $"— {(correct ? "Correct" : "Incorrect")}.");

            // Show feedback card
            QuizContentPanel.Children.Clear();

            Color feedbackColour = correct
                ? Color.FromRgb(0x00, 0xFF, 0x88)
                : Color.FromRgb(0xFF, 0x44, 0x44);

            Border feedbackCard = new()
            {
                Background      = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                BorderBrush     = new SolidColorBrush(feedbackColour),
                BorderThickness = new Thickness(2, 0, 0, 0),
                CornerRadius    = new CornerRadius(0, 8, 8, 8),
                Padding         = new Thickness(20, 16, 20, 16),
                Margin          = new Thickness(0, 0, 0, 16)
            };

            feedbackCard.Child = new TextBlock
            {
                Text         = feedback,
                Foreground   = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                FontFamily   = new FontFamily("Consolas"),
                FontSize     = 13,
                TextWrapping = TextWrapping.Wrap,
                LineHeight   = 21
            };

            QuizContentPanel.Children.Add(feedbackCard);
            QuizScoreLabel.Text = $"{_quizScore} / {_quizAnswered}";

            if (!_guiQuiz.InProgress)
            {
                // Quiz ended
                _quizActive               = false;
                StartQuizButton.IsEnabled = true;
                QuitQuizButton.IsEnabled  = false;
                QuizProgressLabel.Text    = "Quiz complete!";
                _activityLog.Record($"Quiz completed. Final score: {_quizScore}/{_quizTotal}.");
            }
            else
            {
                // Auto-advance after a short delay
                DispatcherTimer delay = new() { Interval = TimeSpan.FromMilliseconds(1800) };
                delay.Tick += (_, _) =>
                {
                    delay.Stop();
                    RebuildQuizPanel();
                };
                delay.Start();
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════════
        // ACTIVITY LOG PANEL
        // ══════════════════════════════════════════════════════════════════════
        // ─────────────────────────────────────────────────────────────────────

        private void RefreshLog_Click(object sender, RoutedEventArgs e) => RebuildLogPanel();

        private void RebuildLogPanel()
        {
            LogContentPanel.Children.Clear();

            var entries = _activityLog.AllEntries;

            if (entries.Count == 0)
            {
                LogContentPanel.Children.Add(new TextBlock
                {
                    Text         = "📋 No activity recorded yet.\n\nStart a quiz, add a task, or explore a topic!",
                    Foreground   = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                    FontFamily   = new FontFamily("Consolas"),
                    FontSize     = 13,
                    TextWrapping = TextWrapping.Wrap,
                    Margin       = new Thickness(0, 20, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                return;
            }

            // Display newest-first, up to 10
            var recent = entries.TakeLast(10).Reverse().ToList();

            for (int i = 0; i < recent.Count; i++)
            {
                var (at, entry) = recent[i];

                Border card = new()
                {
                    Background      = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                    BorderBrush     = new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D)),
                    BorderThickness = new Thickness(1),
                    CornerRadius    = new CornerRadius(6),
                    Padding         = new Thickness(14, 10, 14, 10),
                    Margin          = new Thickness(0, 0, 0, 8)
                };

                StackPanel inner = new() { Orientation = Orientation.Horizontal };

                inner.Children.Add(new TextBlock
                {
                    Text       = $"[{at:HH:mm:ss}]",
                    Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xD4, 0xFF)),
                    FontFamily = new FontFamily("Consolas"),
                    FontSize   = 11,
                    Margin     = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Top
                });

                inner.Children.Add(new TextBlock
                {
                    Text         = entry,
                    Foreground   = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                    FontFamily   = new FontFamily("Consolas"),
                    FontSize     = 12,
                    TextWrapping = TextWrapping.Wrap
                });

                card.Child = inner;
                LogContentPanel.Children.Add(card);
            }

            if (entries.Count > 10)
            {
                LogContentPanel.Children.Add(new TextBlock
                {
                    Text       = $"  … and {entries.Count - 10} earlier entries.",
                    Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                    FontFamily = new FontFamily("Consolas"),
                    FontSize   = 11,
                    Margin     = new Thickness(0, 4, 0, 0)
                });
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // BUBBLE BUILDERS  (unchanged from Part 2)
        // ─────────────────────────────────────────────────────────────────────

        private Border BuildBotBubble(out TextBlock contentBlock)
        {
            contentBlock = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Foreground   = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                FontFamily   = new FontFamily("Consolas"),
                FontSize     = 13,
                LineHeight   = 21
            };

            TextBlock label = new()
            {
                Text       = "🤖 CyberBot",
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0xD4, 0xFF)),
                FontSize   = 10,
                FontWeight = FontWeights.Bold,
                Margin     = new Thickness(0, 0, 0, 5)
            };

            TextBlock timestamp = new()
            {
                Text       = DateTime.Now.ToString("HH:mm"),
                Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                FontSize   = 10,
                Margin     = new Thickness(0, 5, 0, 0)
            };

            StackPanel inner = new();
            inner.Children.Add(label);
            inner.Children.Add(contentBlock);
            inner.Children.Add(timestamp);

            Border bubble = new()
            {
                Background      = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
                BorderBrush     = new SolidColorBrush(Color.FromRgb(0x00, 0xD4, 0xFF)),
                BorderThickness = new Thickness(2, 0, 0, 0),
                CornerRadius    = new CornerRadius(0, 8, 8, 8),
                Padding         = new Thickness(14, 10, 14, 10),
                Margin          = new Thickness(0, 6, 90, 6),
                MaxWidth        = 680,
                Child           = inner,
                Opacity         = 0
            };

            DoubleAnimation fadeIn = new(0, 1, TimeSpan.FromMilliseconds(220));
            bubble.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            return bubble;
        }

        private void AppendUserBubble(string text)
        {
            TextBlock contentBlock = new()
            {
                Text         = text,
                TextWrapping = TextWrapping.Wrap,
                Foreground   = new SolidColorBrush(Colors.White),
                FontFamily   = new FontFamily("Consolas"),
                FontSize     = 13,
                LineHeight   = 21
            };

            TextBlock label = new()
            {
                Text                = $"👤 {_memory.UserName}",
                Foreground          = new SolidColorBrush(Color.FromRgb(0xB0, 0xC8, 0xFF)),
                FontSize            = 10,
                FontWeight          = FontWeights.Bold,
                Margin              = new Thickness(0, 0, 0, 5),
                HorizontalAlignment = HorizontalAlignment.Right
            };

            TextBlock timestamp = new()
            {
                Text                = DateTime.Now.ToString("HH:mm"),
                Foreground          = new SolidColorBrush(Color.FromRgb(0xB0, 0xC8, 0xFF)),
                FontSize            = 10,
                Margin              = new Thickness(0, 5, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right
            };

            StackPanel inner = new();
            inner.Children.Add(label);
            inner.Children.Add(contentBlock);
            inner.Children.Add(timestamp);

            Border bubble = new()
            {
                Background          = new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xEB)),
                CornerRadius        = new CornerRadius(8, 8, 0, 8),
                Padding             = new Thickness(14, 10, 14, 10),
                Margin              = new Thickness(90, 6, 0, 6),
                HorizontalAlignment = HorizontalAlignment.Right,
                MaxWidth            = 680,
                Child               = inner,
                Opacity             = 0
            };

            DoubleAnimation fadeIn = new(0, 1, TimeSpan.FromMilliseconds(150));
            bubble.BeginAnimation(UIElement.OpacityProperty, fadeIn);

            ChatPanel.Children.Add(bubble);
            ScrollToBottom();
        }

        // ─────────────────────────────────────────────────────────────────────
        // HELPERS
        // ─────────────────────────────────────────────────────────────────────

        private void ScrollToBottom()
        {
            Dispatcher.InvokeAsync(
                () => ChatScrollViewer.ScrollToEnd(),
                DispatcherPriority.Background);
        }

        private static string ExtractFirstWord(string input)
        {
            string[] words = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return "User";
            string name = CapFirst(words[0]);
            return new string(name.Where(char.IsLetter).ToArray()) is { Length: > 0 } clean
                ? clean : "User";
        }

        private static string CapFirst(string s) =>
            string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..].ToLower();
    }
}
