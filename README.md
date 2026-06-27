# Cybersecurity Awareness Chatbot — Part 3 / POE

**Student:** Thabiso Nkosi (ST10445462)  
**Module:** PROG6221  
**Assessment:** Part 3 / POE — Cybersecurity Awareness Chatbot (100 marks)

---

## Overview

Part 3 extends the existing WPF chatbot (Parts 1 & 2) with four new features:

| Task | Feature | How to use |
|------|---------|-----------|
| Task 1 | **Task Assistant** (SQLite DB) | Sidebar → Task Manager, or type `add task` in chat |
| Task 2 | **Cybersecurity Mini-Game** (Quiz) | Sidebar → Mini Quiz, or type `start quiz` in chat |
| Task 3 | **NLP Simulation** | Built into all chat interactions — keyword & intent detection |
| Task 4 | **Activity Log** | Sidebar → Activity Log, or type `show activity log` in chat |

All Part 1 and Part 2 features are retained:
- Keyword-based cybersecurity responses (9 topics)
- Sentiment detection and empathetic tone adjustment
- User memory (name, favourite topic, last topic)
- Delegate event (`OnResponseSelected`) for status bar updates
- Animated chat bubbles with typing effect
- WAV greeting audio on startup
- GitHub Actions CI pipeline

---

## Part 3 Features

### Task 1 — Task Assistant with Database Integration

- **Database:** SQLite via `Microsoft.Data.Sqlite` (no server installation required)
- **Schema:** `Tasks(Id, Title, Description, ReminderAt, IsCompleted, CreatedAt)`
- **GUI panel:** Add task form with title, description, optional `DatePicker` reminder
- **Chat commands:**
  - `add task [title]` — starts conversational add-task flow with reminder prompt
  - `view tasks` — displays all tasks with status
  - `complete task #N` — marks task N as done (updates DB)
  - `delete task #N` — removes task N from DB

### Task 2 — Cybersecurity Mini-Game (Quiz)

- **15 questions** — 10 multiple-choice + 5 true/false
- Topics: phishing, password safety, safe browsing, social engineering, malware,
  2FA, privacy, ransomware, scam awareness
- Questions are shuffled on each start
- Immediate feedback with explanation after each answer
- Score tracking with motivational final-score message
- GUI panel: answer buttons rendered for each question; auto-advances after 1.8 s
- Chat command: `start quiz`

### Task 3 — NLP Simulation

- **NlpService** class using `string.Contains()`, `Regex`, and keyword arrays
- Recognises varied phrasings:
  - "remind me to update my password" → AddTask intent
  - "what have you done for me?" → ShowLog intent
  - "quiz me on cybersecurity" → StartQuiz intent
  - "how do I stay safe online" → cybersecurity keyword fallback
- Handles mid-flow state (awaiting task description → awaiting reminder)
- Extracts task titles, reminder durations, task IDs from free text
- Maps A/B/C/D and True/False answers during quiz sessions

### Task 4 — Activity Log

- **ActivityLog** service stores up to 50 timestamped entries in memory
- Records: session start, topic discussions, task add/complete/delete, quiz start/answer/end, log view, chat clear
- GUI panel: shows newest-first, with `[HH:mm:ss]` timestamps
- Chat command: `show activity log` / `what have you done for me?`

---

## Project Structure

```
CybersecurityChatbotWPF/
├── App.xaml                          # Application styles and colour palette
├── App.xaml.cs
├── AudioService.cs                   # WAV greeting (Part 1)
├── ResponseEngine.cs                 # Core response engine + NLP routing (Parts 1-3)
├── CybersecurityChatbotWPF.csproj
│
├── Data/
│   └── TaskDatabase.cs              # SQLite data layer (Task 1)
│
├── Models/
│   ├── ChatMessage.cs
│   ├── CyberTask.cs                 # Task model (Task 1)
│   ├── QuizQuestion.cs              # Quiz model (Task 2)
│   └── UserMemory.cs                # User state (Part 1)
│
├── Services/
│   ├── ActivityLog.cs               # Activity log (Task 4)
│   ├── NlpService.cs                # NLP intent classifier (Task 3)
│   └── QuizService.cs               # Quiz engine (Task 2)
│
├── Views/
│   ├── MainWindow.xaml              # 4-panel GUI (Chat, Tasks, Quiz, Log)
│   └── MainWindow.xaml.cs
│
└── Resources/
    └── greeting.wav                 # Startup audio (Part 1)
```

---

## Running the Project

**Requirements:** .NET 8 SDK, Windows (WPF)

```bash
cd CybersecurityChatbotWPF
dotnet run
```

Or open `CybersecurityChatbotWPF.sln` in Visual Studio 2022 and press F5.

The SQLite database (`cybertasks.db`) is created automatically next to the executable on first run.

---

## Chat Commands Reference

| Command | Description |
|---------|-------------|
| `add task [title]` | Start task-add flow |
| `view tasks` | List all tasks |
| `complete task #N` | Mark task N done |
| `delete task #N` | Delete task N |
| `start quiz` | Start the 15-question quiz |
| `quit quiz` | Abort an active quiz |
| `show activity log` | Display recent log entries |
| `what have you done for me?` | Same as above |
| `help` | Show all capabilities |
| Topic keywords | passwords / phishing / privacy / malware / scams / browsing / ransomware / 2fa / social engineering |

---

## GitHub Release Tags

- `v1.0.0` — Part 1: console chatbot with WAV audio
- `v2.0.0` — Part 2: WPF GUI, sentiment detection, memory, delegate
- `v3.0.0` — Part 3: Task Manager, Quiz, NLP, Activity Log (this submission)
