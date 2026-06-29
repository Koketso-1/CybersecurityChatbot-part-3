using System;
using System.Collections.Generic;
using System.Linq;

namespace CybersecurityChatbot
{
    // ── Activity log entry ──────────────────────────────────────────────────
    public class ActivityEntry
    {
        public DateTime Timestamp { get; set; }
        public string Description { get; set; }

        public ActivityEntry(string description)
        {
            Timestamp = DateTime.Now;
            Description = description;
        }

        public override string ToString()
            => $"[{Timestamp:HH:mm}] {Description}";
    }

    // ── Task model ──────────────────────────────────────────────────────────
    public class CyberTask
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? ReminderDate { get; set; }

        public string ReminderLabel
            => ReminderDate.HasValue
               ? $"Reminder: {ReminderDate.Value:dd MMM yyyy HH:mm}"
               : "No reminder";

        public string StatusLabel => IsCompleted ? "Completed" : "Pending";
    }

    // ── Quiz question model ─────────────────────────────────────────────────
    public class QuizQuestion
    {
        public string Question { get; set; }
        public string[] Options { get; set; }   // null for true/false
        public int CorrectIndex { get; set; }
        public string Explanation { get; set; }
        public bool IsTrueFalse { get; set; }
    }

    // ── Main chatbot engine ─────────────────────────────────────────────────
    public class ChatbotEngine
    {
        // ── State ────────────────────────────────────────────────────────────
        public List<CyberTask> Tasks { get; } = new List<CyberTask>();
        public List<ActivityEntry> ActivityLog { get; } = new List<ActivityEntry>();

        // Quiz state
        public bool QuizActive { get; private set; }
        public int QuizIndex { get; private set; }
        public int QuizScore { get; private set; }
        public QuizQuestion CurrentQuestion => QuizActive ? _questions[QuizIndex] : null;

        // Task-reminder conversation state
        private bool _awaitingReminderForTask;
        private CyberTask _pendingReminderTask;

        private int _taskIdCounter = 1;

        // ── Knowledge base ───────────────────────────────────────────────────
        private readonly Dictionary<string[], string> _responses =
            new Dictionary<string[], string>(new KeywordComparer())
        {
            { new[]{"phishing","phish"}, "Phishing is a cyberattack where criminals disguise emails or websites as legitimate ones to steal credentials. Never click suspicious links — verify the sender's address and look for HTTPS." },
            { new[]{"password","passwords"}, "Strong passwords are at least 12 characters and mix letters, numbers, and symbols. Use a password manager and never reuse passwords across sites." },
            { new[]{"2fa","two-factor","two factor","mfa","multi-factor"}, "Two-factor authentication (2FA) adds a second verification step beyond your password, such as a code sent to your phone. Enable it on every account that supports it." },
            { new[]{"malware","virus","ransomware","spyware"}, "Malware is malicious software designed to damage or gain unauthorised access to systems. Keep your OS and antivirus updated, and avoid downloading files from untrusted sources." },
            { new[]{"vpn","virtual private"}, "A VPN (Virtual Private Network) encrypts your internet traffic and masks your IP address, protecting you on public Wi-Fi and preserving privacy." },
            { new[]{"firewall"}, "A firewall monitors and filters network traffic based on security rules. It acts as a barrier between your trusted network and untrusted external networks." },
            { new[]{"social engineering","manipulate","manipulation"}, "Social engineering exploits human psychology rather than technical vulnerabilities. Attackers may impersonate IT staff, create urgency, or offer rewards. Always verify identity before sharing information." },
            { new[]{"encryption","encrypt"}, "Encryption converts data into an unreadable format unless you have the correct key. Use encrypted messaging apps and ensure websites use HTTPS." },
            { new[]{"privacy","personal data","data protection"}, "Protect your privacy by reviewing app permissions, using private browsing, enabling device encryption, and limiting what personal data you share online." },
            { new[]{"safe browsing","browser","https"}, "Safe browsing means only visiting HTTPS sites, using an ad-blocker, keeping your browser updated, and avoiding clicking on pop-up ads." },
            { new[]{"backup","backups"}, "Follow the 3-2-1 rule: keep 3 copies of your data, on 2 different media types, with 1 stored offsite or in the cloud." },
            { new[]{"update","patch","patches"}, "Software updates patch known security vulnerabilities. Enable automatic updates for your OS, browsers, and applications." },
            { new[]{"hello","hi","hey","greetings"}, "Hello! I'm your Cybersecurity Awareness Assistant. Ask me about phishing, passwords, 2FA, malware, VPNs, and more — or try 'start quiz', 'add task', or 'show tasks'." },
            { new[]{"help","commands","what can you do"}, "I can help with:\n• Cybersecurity topics (type any topic)\n• Tasks: 'add task', 'show tasks', 'complete task [id]', 'delete task [id]'\n• Quiz: 'start quiz'\n• Activity log: 'show log' or 'what have you done for me?'" },
        };

        // ── Quiz questions ────────────────────────────────────────────────────
        private readonly List<QuizQuestion> _questions = new List<QuizQuestion>
        {
            new QuizQuestion
            {
                Question = "What should you do if you receive an email asking for your password?",
                Options = new[]{"Reply with your password","Delete the email","Report the email as phishing","Ignore it"},
                CorrectIndex = 2,
                Explanation = "Reporting phishing emails helps prevent scams. Legitimate organisations never ask for passwords via email."
            },
            new QuizQuestion
            {
                Question = "True or False: Using the same password for multiple accounts is safe if it is complex.",
                IsTrueFalse = true,
                Options = new[]{"True","False"},
                CorrectIndex = 1,
                Explanation = "False. If one site is breached, attackers use credential stuffing to access all your other accounts. Use unique passwords everywhere."
            },
            new QuizQuestion
            {
                Question = "Which of the following is the strongest password?",
                Options = new[]{"password123","P@ssw0rd","Xk#9mL!q2Zp$","MyDogSpot2024"},
                CorrectIndex = 2,
                Explanation = "Xk#9mL!q2Zp$ uses random characters, symbols, and mixed case — far harder to crack than dictionary-based passwords."
            },
            new QuizQuestion
            {
                Question = "True or False: A VPN makes you completely anonymous online.",
                IsTrueFalse = true,
                Options = new[]{"True","False"},
                CorrectIndex = 1,
                Explanation = "False. VPNs mask your IP and encrypt traffic but do not make you fully anonymous — websites can still track you via cookies and browser fingerprinting."
            },
            new QuizQuestion
            {
                Question = "What does 'HTTPS' indicate about a website?",
                Options = new[]{"It is fast","The connection is encrypted","It is government-approved","It has no ads"},
                CorrectIndex = 1,
                Explanation = "HTTPS means the connection between your browser and the site is encrypted using TLS, protecting data in transit."
            },
            new QuizQuestion
            {
                Question = "Which is NOT a sign of a phishing email?",
                Options = new[]{"Urgent language demanding immediate action","A misspelled sender domain","Your name used correctly in the greeting","Requests for personal information"},
                CorrectIndex = 2,
                Explanation = "Phishing emails often use your name (obtained from data breaches). The other options are classic red flags."
            },
            new QuizQuestion
            {
                Question = "True or False: Public Wi-Fi hotspots are always safe to use for online banking.",
                IsTrueFalse = true,
                Options = new[]{"True","False"},
                CorrectIndex = 1,
                Explanation = "False. Public Wi-Fi can be monitored by attackers. Use a VPN or mobile data for sensitive transactions."
            },
            new QuizQuestion
            {
                Question = "What is the best way to store multiple complex passwords?",
                Options = new[]{"Write them in a notebook","Use the same password everywhere","Use a reputable password manager","Save them in a browser note"},
                CorrectIndex = 2,
                Explanation = "A password manager encrypts and stores your passwords securely, and can generate strong unique passwords automatically."
            },
            new QuizQuestion
            {
                Question = "What is two-factor authentication (2FA)?",
                Options = new[]{"Using two different passwords","A second verification step beyond your password","Logging in from two devices","Having two email accounts"},
                CorrectIndex = 1,
                Explanation = "2FA requires something you know (password) plus something you have (phone code) or something you are (fingerprint)."
            },
            new QuizQuestion
            {
                Question = "True or False: Software updates should be delayed as long as possible to avoid bugs.",
                IsTrueFalse = true,
                Options = new[]{"True","False"},
                CorrectIndex = 1,
                Explanation = "False. Updates patch known security vulnerabilities. Delaying them leaves your system exposed to exploits."
            },
            new QuizQuestion
            {
                Question = "Which of the following describes ransomware?",
                Options = new[]{"Software that speeds up your PC","Malware that encrypts your files and demands payment","A type of firewall","An antivirus program"},
                CorrectIndex = 1,
                Explanation = "Ransomware encrypts victim files and demands a ransom for the decryption key. Regular offline backups are your best defence."
            },
        };

        // ── Public API ────────────────────────────────────────────────────────
        public string ProcessInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            string lower = input.Trim().ToLower();

            // Reminder response during task-creation flow
            if (_awaitingReminderForTask)
                return HandleReminderResponse(input.Trim(), lower);

            // Quiz answer
            if (QuizActive)
                return HandleQuizAnswer(lower);

            // Activity log
            if (lower.Contains("show log") || lower.Contains("activity log")
                || lower.Contains("what have you done") || lower.Contains("recent actions"))
                return ShowActivityLog();

            // Quiz start
            if (lower.Contains("start quiz") || lower.Contains("begin quiz") || lower.Contains("quiz"))
                return StartQuiz();

            // Task commands
            if (lower.Contains("add task") || lower.Contains("create task") || lower.Contains("new task"))
                return AddTask(input);

            if (lower.Contains("show task") || lower.Contains("list task") || lower.Contains("my tasks") || lower.Contains("view task"))
                return ListTasks();

            if (lower.Contains("complete task") || lower.Contains("mark task") || lower.Contains("done task"))
                return CompleteTask(lower);

            if (lower.Contains("delete task") || lower.Contains("remove task"))
                return DeleteTask(lower);

            // Reminder shortcut
            if (lower.Contains("remind me") || lower.Contains("set reminder") || lower.Contains("set a reminder"))
                return HandleReminderShortcut(input);

            // General knowledge
            foreach (var kv in _responses)
            {
                if (kv.Key.Any(k => lower.Contains(k)))
                    return kv.Value;
            }

            return "I didn't quite understand that. Could you rephrase? Try asking about phishing, passwords, 2FA, or type 'help' for a list of commands.";
        }

        // ── Task management ───────────────────────────────────────────────────
        private string AddTask(string input)
        {
            // Strip command keywords to get the task title
            string title = input
                .Replace("add task", "", StringComparison.OrdinalIgnoreCase)
                .Replace("create task", "", StringComparison.OrdinalIgnoreCase)
                .Replace("new task", "", StringComparison.OrdinalIgnoreCase)
                .Trim(' ', '-', ':');

            if (string.IsNullOrWhiteSpace(title))
                title = "Cybersecurity task";

            var task = new CyberTask
            {
                Id = _taskIdCounter++,
                Title = title,
                Description = $"Added on {DateTime.Now:dd MMM yyyy}",
                IsCompleted = false
            };

            Tasks.Add(task);
            LogActivity($"Task added: '{task.Title}'");

            _awaitingReminderForTask = true;
            _pendingReminderTask = task;

            return $"Task added: '{task.Title}'. Would you like to set a reminder for this task? (Reply 'yes' with a timeframe like 'yes, remind me in 3 days' or 'no')";
        }

        private string HandleReminderResponse(string input, string lower)
        {
            _awaitingReminderForTask = false;

            if (lower.StartsWith("no") || lower == "n")
            {
                LogActivity($"No reminder set for task: '{_pendingReminderTask.Title}'");
                _pendingReminderTask = null;
                return "Understood. Your task has been saved without a reminder.";
            }

            // Parse timeframe
            DateTime? reminder = ParseReminderTime(lower);
            if (reminder.HasValue)
            {
                _pendingReminderTask.ReminderDate = reminder;
                LogActivity($"Reminder set for task '{_pendingReminderTask.Title}' on {reminder.Value:dd MMM yyyy HH:mm}");
                string label = _pendingReminderTask.Title;
                _pendingReminderTask = null;
                return $"Got it! Reminder set for '{label}' on {reminder.Value:dd MMM yyyy HH:mm}.";
            }

            _pendingReminderTask = null;
            return "I couldn't parse that timeframe, but the task was saved without a reminder. You can always update it later.";
        }

        private DateTime? ParseReminderTime(string lower)
        {
            // Patterns: "in X days/hours/weeks", "tomorrow", specific date mention
            var now = DateTime.Now;

            if (lower.Contains("tomorrow"))
                return now.AddDays(1).Date.AddHours(9);

            var parts = lower.Split(' ');
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (int.TryParse(parts[i], out int num))
                {
                    string next = parts[i + 1].TrimEnd('s', ',', '.');
                    if (next == "day") return now.AddDays(num);
                    if (next == "hour") return now.AddHours(num);
                    if (next == "week") return now.AddDays(num * 7);
                    if (next == "month") return now.AddMonths(num);
                }
            }

            return null;
        }

        private string ListTasks()
        {
            if (!Tasks.Any())
                return "You have no tasks yet. Type 'add task [description]' to create one.";

            var lines = new List<string> { "Your tasks:" };
            foreach (var t in Tasks)
            {
                string status = t.IsCompleted ? "[Done]" : "[Pending]";
                string reminder = t.ReminderDate.HasValue
                    ? $" | Reminder: {t.ReminderDate.Value:dd MMM HH:mm}"
                    : "";
                lines.Add($"  #{t.Id} {status} {t.Title}{reminder}");
            }
            return string.Join("\n", lines);
        }

        private string CompleteTask(string lower)
        {
            int id = ExtractId(lower);
            var task = Tasks.FirstOrDefault(t => t.Id == id);
            if (task == null) return $"No task found with ID #{id}. Type 'show tasks' to see your list.";
            task.IsCompleted = true;
            LogActivity($"Task completed: '{task.Title}'");
            return $"Task #{id} '{task.Title}' marked as completed.";
        }

        private string DeleteTask(string lower)
        {
            int id = ExtractId(lower);
            var task = Tasks.FirstOrDefault(t => t.Id == id);
            if (task == null) return $"No task found with ID #{id}. Type 'show tasks' to see your list.";
            Tasks.Remove(task);
            LogActivity($"Task deleted: '{task.Title}'");
            return $"Task #{id} '{task.Title}' has been deleted.";
        }

        private string HandleReminderShortcut(string input)
        {
            string title = input
                .Replace("remind me to", "", StringComparison.OrdinalIgnoreCase)
                .Replace("remind me", "", StringComparison.OrdinalIgnoreCase)
                .Replace("set a reminder for", "", StringComparison.OrdinalIgnoreCase)
                .Replace("set reminder for", "", StringComparison.OrdinalIgnoreCase)
                .Trim();

            DateTime? time = ParseReminderTime(input.ToLower());
            string timeLabel = time.HasValue ? $" on {time.Value:dd MMM yyyy HH:mm}" : "";

            var task = new CyberTask
            {
                Id = _taskIdCounter++,
                Title = string.IsNullOrWhiteSpace(title) ? "Reminder" : title,
                Description = $"Added on {DateTime.Now:dd MMM yyyy}",
                IsCompleted = false,
                ReminderDate = time
            };

            Tasks.Add(task);
            LogActivity($"Reminder set for '{task.Title}'{timeLabel}");

            return $"Reminder set for '{task.Title}'{timeLabel}.";
        }

        private int ExtractId(string lower)
        {
            var tokens = lower.Split(' ', '#');
            foreach (var t in tokens)
                if (int.TryParse(t, out int id)) return id;
            return -1;
        }

        // ── Quiz ──────────────────────────────────────────────────────────────
        private string StartQuiz()
        {
            QuizActive = true;
            QuizIndex = 0;
            QuizScore = 0;
            LogActivity("Cybersecurity quiz started");
            return "Quiz started! Answer each question — type A, B, C, D or True/False.\n\n" + FormatQuestion();
        }

        private string HandleQuizAnswer(string lower)
        {
            var q = _questions[QuizIndex];
            int answerIndex = ParseAnswer(lower, q);

            if (answerIndex < 0)
                return "Please answer with A, B, C, D (or True/False for true/false questions).";

            bool correct = answerIndex == q.CorrectIndex;
            if (correct) QuizScore++;

            string feedback = correct
                ? $"Correct! {q.Explanation}"
                : $"Incorrect. The right answer was '{(q.IsTrueFalse ? (q.CorrectIndex == 0 ? "True" : "False") : new[]{"A","B","C","D"}[q.CorrectIndex])}'. {q.Explanation}";

            QuizIndex++;
            LogActivity($"Quiz question {QuizIndex} answered — {(correct ? "correct" : "incorrect")}");

            if (QuizIndex >= _questions.Count)
            {
                QuizActive = false;
                int total = _questions.Count;
                string grade = QuizScore >= (int)(total * 0.8) ? "Cybersecurity Pro! Outstanding work!"
                             : QuizScore >= (int)(total * 0.5) ? "Good effort! Keep learning to stay safe online."
                             : "Keep practising — cybersecurity knowledge keeps you protected!";
                LogActivity($"Quiz completed — score {QuizScore}/{total}");
                return $"{feedback}\n\nQuiz complete! Your score: {QuizScore}/{total}\n{grade}";
            }

            return $"{feedback}\n\nNext question:\n{FormatQuestion()}";
        }

        private string FormatQuestion()
        {
            var q = _questions[QuizIndex];
            string header = $"Q{QuizIndex + 1} of {_questions.Count}: {q.Question}\n";
            if (q.IsTrueFalse)
                return header + "A) True\nB) False";
            string[] letters = { "A", "B", "C", "D" };
            return header + string.Join("\n", q.Options.Select((o, i) => $"{letters[i]}) {o}"));
        }

        private int ParseAnswer(string lower, QuizQuestion q)
        {
            lower = lower.Trim();
            if (lower == "a" || lower.StartsWith("a)")) return 0;
            if (lower == "b" || lower.StartsWith("b)")) return 1;
            if (lower == "c" || lower.StartsWith("c)")) return 2;
            if (lower == "d" || lower.StartsWith("d)")) return 3;
            if (q.IsTrueFalse)
            {
                if (lower.Contains("true")) return 0;
                if (lower.Contains("false")) return 1;
            }
            return -1;
        }

        // ── Activity log ──────────────────────────────────────────────────────
        private void LogActivity(string description)
            => ActivityLog.Insert(0, new ActivityEntry(description));

        private string ShowActivityLog()
        {
            if (!ActivityLog.Any())
                return "No activity recorded yet.";

            var recent = ActivityLog.Take(10).ToList();
            var lines = new List<string> { "Recent activity (last 10 actions):" };
            for (int i = 0; i < recent.Count; i++)
                lines.Add($"  {i + 1}. {recent[i]}");
            return string.Join("\n", lines);
        }
    }

    // ── Helper: keyword dictionary comparer ───────────────────────────────────
    public class KeywordComparer : IEqualityComparer<string[]>
    {
        public bool Equals(string[]? x, string[]? y) => ReferenceEquals(x, y);
        public int GetHashCode(string[] obj) => obj.GetHashCode();
    }
}
