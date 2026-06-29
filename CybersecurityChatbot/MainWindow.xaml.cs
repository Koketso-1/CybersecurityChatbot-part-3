using System;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CybersecurityChatbot
{
    public partial class MainWindow : Window
    {
        private readonly ChatbotEngine _chatbot = new ChatbotEngine();
        private SoundPlayer _greetingPlayer;

        // ── Colour references — synced to XAML palette ────────────────────────
        private readonly SolidColorBrush _accent   = new SolidColorBrush(Color.FromRgb(79, 142, 247));
        private readonly SolidColorBrush _success  = new SolidColorBrush(Color.FromRgb(52, 211, 153));
        private readonly SolidColorBrush _warning  = new SolidColorBrush(Color.FromRgb(251, 191, 36));
        private readonly SolidColorBrush _danger   = new SolidColorBrush(Color.FromRgb(248, 113, 113));
        private readonly SolidColorBrush _textPri  = new SolidColorBrush(Color.FromRgb(240, 244, 255));
        private readonly SolidColorBrush _textSec  = new SolidColorBrush(Color.FromRgb(107, 122, 153));
        private readonly FontFamily      _uiFont   = new FontFamily("Segoe UI, Arial");

        // ── Startup ───────────────────────────────────────────────────────────
        public MainWindow()
        {
            InitializeComponent();
            TryLoadGreeting();
            ShowWelcome();
            PlayGreeting();
        }

        private void TryLoadGreeting()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "greeting.wav");
                if (File.Exists(path))
                    _greetingPlayer = new SoundPlayer(path);
                else
                    AppendBotMessage("Tip: Add 'greeting.wav' to the app folder for a custom voice greeting.");
            }
            catch { /* silently ignore */ }
        }

        private void PlayGreeting()
        {
            try { _greetingPlayer?.Play(); }
            catch { SystemSounds.Beep.Play(); }
        }

        private void ShowWelcome()
        {
            AppendBotMessage("Hello! I'm CyberGuard — your personal cybersecurity awareness assistant.");
            AppendBotMessage("Here's what I can do:\n\n" +
                             "  [Lock]  Ask about security topics — phishing, passwords, 2FA, malware, VPNs\n" +
                             "  [Task]  Manage tasks — try 'add task enable two-factor authentication'\n" +
                             "  [Time]  Set reminders — try 'remind me to update my password in 3 days'\n" +
                             "  [Quiz]  Take the quiz — click 'Start Quiz' or type 'start quiz'\n" +
                             "  [Log]   View your history — type 'show log' or open Activity Log\n\n" +
                             "Type 'help' for the full command list.");
        }

        // ── Navigation ────────────────────────────────────────────────────────
        private void NavChat_Click(object sender, RoutedEventArgs e)   => ShowView("Chat");
        private void NavTasks_Click(object sender, RoutedEventArgs e)  => ShowView("Tasks");
        private void NavQuiz_Click(object sender, RoutedEventArgs e)   => ShowView("Quiz");
        private void NavLog_Click(object sender, RoutedEventArgs e)    => ShowView("Log");

        private void ShowView(string view)
        {
            ChatView.Visibility  = view == "Chat"  ? Visibility.Visible : Visibility.Collapsed;
            TaskView.Visibility  = view == "Tasks" ? Visibility.Visible : Visibility.Collapsed;
            QuizView.Visibility  = view == "Quiz"  ? Visibility.Visible : Visibility.Collapsed;
            LogView.Visibility   = view == "Log"   ? Visibility.Visible : Visibility.Collapsed;
            PageTitle.Text       = view;

            // Update nav button styles
            NavChat.Style  = view == "Chat"  ? (Style)FindResource("NavBtnActive") : (Style)FindResource("NavBtn");
            NavTasks.Style = view == "Tasks" ? (Style)FindResource("NavBtnActive") : (Style)FindResource("NavBtn");
            NavQuiz.Style  = view == "Quiz"  ? (Style)FindResource("NavBtnActive") : (Style)FindResource("NavBtn");
            NavLog.Style   = view == "Log"   ? (Style)FindResource("NavBtnActive") : (Style)FindResource("NavBtn");

            // Update top-bar badge
            PageBadgeText.Text = view switch
            {
                "Chat"  => "Live",
                "Tasks" => $"{_chatbot.Tasks.Count} task(s)",
                "Quiz"  => "11 questions",
                "Log"   => $"{Math.Min(_chatbot.ActivityLog.Count, 10)} entries",
                _       => view
            };

            if (view == "Tasks") RefreshTaskPanel();
            if (view == "Log")   RefreshLogPanel();
            if (view == "Quiz" && !_chatbot.QuizActive) ShowQuizLanding();
        }

        // ── Chat ──────────────────────────────────────────────────────────────
        private void SendBtn_Click(object sender, RoutedEventArgs e) => ProcessInput();
        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift))
            { e.Handled = true; ProcessInput(); }
        }

        private void ClearChat_Click(object sender, RoutedEventArgs e)
        {
            ChatPanel.Children.Clear();
            ShowWelcome();
            PlayGreeting();
        }

        private void VoiceBtn_Click(object sender, RoutedEventArgs e)
            => AppendBotMessage("Voice recognition requires the System.Speech NuGet package. Type your message instead.");

        private void StartQuizBtn_Click(object sender, RoutedEventArgs e)
            => ShowView("Quiz");

        private void QuickTopic_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string topic)
            {
                ShowView("Chat");
                SendMessage(topic);
            }
        }

        private void ProcessInput()
        {
            string text = InputBox.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            InputBox.Clear();
            SendMessage(text);
        }

        private void SendMessage(string text)
        {
            AppendUserMessage(text);
            string response = _chatbot.ProcessInput(text);
            AppendBotMessage(response);
            ChatScroll.ScrollToBottom();
        }

        // ── Chat bubble builders ──────────────────────────────────────────────
        private void AppendUserMessage(string text)
        {
            var border = new Border { Style = (Style)FindResource("BubbleUser") };
            border.Child = MakeText(text, _textPri);
            ChatPanel.Children.Add(border);
        }

        private void AppendBotMessage(string text)
        {
            var border = new Border { Style = (Style)FindResource("BubbleBot") };

            // Colour-code accent lines
            if (text.Contains("Correct!"))
                border.Child = MakeText(text, _success);
            else if (text.Contains("Incorrect"))
                border.Child = MakeText(text, _danger);
            else if (text.Contains("Quiz complete"))
                border.Child = MakeText(text, _warning);
            else
                border.Child = MakeText(text, _textPri);

            ChatPanel.Children.Add(border);
        }

        private TextBlock MakeText(string text, SolidColorBrush fg)
            => new TextBlock
            {
                Text = text,
                Foreground = fg,
                FontSize = 13.5,
                FontFamily = _uiFont,
                LineHeight = 22,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 600
            };

        // ── Task panel ────────────────────────────────────────────────────────
        private void TaskTitleBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddTask();
        }

        private void AddTaskBtn_Click(object sender, RoutedEventArgs e) => AddTask();

        private void AddTask()
        {
            string title = TaskTitleBox.Text.Trim();
            if (string.IsNullOrEmpty(title)) return;

            string command = "add task " + title;

            // Apply reminder date if chosen
            DateTime? reminder = ReminderPicker.SelectedDate;

            string response = _chatbot.ProcessInput(command);

            // If a reminder was selected via DatePicker, apply it directly
            if (reminder.HasValue && _chatbot.Tasks.Any())
            {
                var last = _chatbot.Tasks.Last();
                last.ReminderDate = reminder.Value;
                // Auto-answer the reminder prompt
                _chatbot.ProcessInput("no"); // suppress follow-up
                _chatbot.ActivityLog.Insert(0, new ActivityEntry($"Reminder set for '{last.Title}' on {reminder.Value:dd MMM yyyy}"));
            }

            TaskTitleBox.Clear();
            ReminderPicker.SelectedDate = null;
            RefreshTaskPanel();

            // Echo to chat
            AppendBotMessage($"Task added: '{title}'{(reminder.HasValue ? $" | Reminder: {reminder.Value:dd MMM yyyy}" : "")}");
            ShowView("Tasks");
        }

        private void RefreshTaskPanel()
        {
            TaskPanel.Children.Clear();

            if (!_chatbot.Tasks.Any())
            {
                TaskPanel.Children.Add(new TextBlock
                {
                    Text = "No tasks yet. Type a task above and press '+ Add Task'.",
                    Foreground = _textSec,
                    FontFamily = _uiFont,
                    FontSize = 13,
                    Margin = new Thickness(0, 20, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                return;
            }

            foreach (var task in _chatbot.Tasks)
            {
                var card = BuildTaskCard(task);
                TaskPanel.Children.Add(card);
            }
        }

        private Border BuildTaskCard(CyberTask task)
        {
            var card = new Border { Style = (Style)FindResource("TaskCard") };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Left: title + meta
            var info = new StackPanel();
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };

            // Status badge
            var badge = new Border
            {
                Style = task.IsCompleted
                    ? (Style)FindResource("BadgeDone")
                    : (Style)FindResource("BadgePending")
            };
            badge.Child = new TextBlock
            {
                Text = task.IsCompleted ? "Done" : "Pending",
                Foreground = task.IsCompleted ? _success : _warning,
                FontSize = 10, FontFamily = _uiFont
            };
            titleRow.Children.Add(badge);

            titleRow.Children.Add(new TextBlock
            {
                Text = $"  #{task.Id}  {task.Title}",
                Foreground = task.IsCompleted ? _textSec : _textPri,
                FontSize = 13, FontFamily = _uiFont,
                FontWeight = FontWeights.SemiBold,
                TextDecorations = task.IsCompleted ? TextDecorations.Strikethrough : null,
                VerticalAlignment = VerticalAlignment.Center
            });

            info.Children.Add(titleRow);

            if (task.ReminderDate.HasValue)
            {
                info.Children.Add(new TextBlock
                {
                    Text = $"  Reminder: {task.ReminderDate.Value:dd MMM yyyy HH:mm}",
                    Foreground = _accent,
                    FontSize = 11,
                    FontFamily = _uiFont,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }

            info.Children.Add(new TextBlock
            {
                Text = $"  {task.Description}",
                Foreground = _textSec,
                FontSize = 11,
                FontFamily = _uiFont,
                Margin = new Thickness(0, 2, 0, 0)
            });

            Grid.SetColumn(info, 0);

            // Right: action buttons
            var btns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (!task.IsCompleted)
            {
                var completeBtn = new Button
                {
                    Style = (Style)FindResource("ActionBtn"),
                    Content = "Complete",
                    Tag = task.Id,
                    Padding = new Thickness(10, 5, 10, 5),
                    Margin = new Thickness(0, 0, 6, 0)
                };
                completeBtn.Click += CompleteTaskBtn_Click;
                btns.Children.Add(completeBtn);
            }

            var delBtn = new Button
            {
                Style = (Style)FindResource("DangerBtn"),
                Content = "Delete",
                Tag = task.Id,
                Padding = new Thickness(10, 5, 10, 5)
            };
            delBtn.Click += DeleteTaskBtn_Click;
            btns.Children.Add(delBtn);

            Grid.SetColumn(btns, 1);
            grid.Children.Add(info);
            grid.Children.Add(btns);
            card.Child = grid;
            return card;
        }

        private void CompleteTaskBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                _chatbot.ProcessInput($"complete task {id}");
                RefreshTaskPanel();
            }
        }

        private void DeleteTaskBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                _chatbot.ProcessInput($"delete task {id}");
                RefreshTaskPanel();
            }
        }

        // ── Quiz panel ────────────────────────────────────────────────────────
        private void ShowQuizLanding()
        {
            QuizPanel.Children.Clear();

            // Icon
            QuizPanel.Children.Add(new TextBlock
            {
                Text = "🎯",
                FontSize = 40,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            });

            QuizPanel.Children.Add(new TextBlock
            {
                Text = "Cybersecurity Quiz",
                Foreground = _textPri,
                FontSize = 24, FontWeight = FontWeights.Bold,
                FontFamily = _uiFont,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });

            QuizPanel.Children.Add(new TextBlock
            {
                Text = "11 questions · Multiple choice & True/False · Instant feedback",
                Foreground = _textSec,
                FontSize = 13, FontFamily = _uiFont,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 32)
            });

            var startBtn = new Button
            {
                Style = (Style)FindResource("ActionBtn"),
                Content = "Start Quiz",
                Padding = new Thickness(36, 13, 36, 13),
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 14
            };
            startBtn.Click += (s, e) => BeginQuiz();
            QuizPanel.Children.Add(startBtn);
        }

        private void BeginQuiz()
        {
            string intro = _chatbot.ProcessInput("start quiz");
            ShowQuizQuestion();
        }

        private void ShowQuizQuestion()
        {
            QuizPanel.Children.Clear();

            if (!_chatbot.QuizActive)
            {
                ShowQuizLanding();
                return;
            }

            var q = _chatbot.CurrentQuestion;

            // Header label
            QuizPanel.Children.Add(new TextBlock
            {
                Text = "CYBERSECURITY QUIZ",
                Foreground = _accent,
                FontSize = 10, FontWeight = FontWeights.SemiBold,
                FontFamily = _uiFont,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            });

            // Question card
            QuizPanel.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(25, 32, 53)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(60, 79, 142, 247)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(24, 18, 24, 18),
                Margin = new Thickness(0, 0, 0, 20),
                Child = new TextBlock
                {
                    Text = q.Question,
                    Foreground = _textPri,
                    FontSize = 15, FontWeight = FontWeights.SemiBold,
                    FontFamily = _uiFont,
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 24
                }
            });

            // Answer options
            string[] letters = { "A", "B", "C", "D" };
            for (int i = 0; i < q.Options.Length; i++)
            {
                string letter = letters[i];
                string answer = letter.ToLower();
                var optBorder = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(20, 27, 45)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(30, 42, 66)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(16, 12, 16, 12),
                    Margin = new Thickness(0, 4, 0, 4),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(30, 42, 66)),
                    Width = 28, Height = 28,
                    CornerRadius = new CornerRadius(14),
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = new TextBlock
                    {
                        Text = letter,
                        Foreground = _accent,
                        FontSize = 12, FontWeight = FontWeights.Bold,
                        FontFamily = _uiFont,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
                row.Children.Add(new TextBlock
                {
                    Text = q.Options[i],
                    Foreground = _textPri,
                    FontSize = 13, FontFamily = _uiFont,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    MaxWidth = 460
                });
                optBorder.Child = row;

                var optBtn = new Button
                {
                    Content = optBorder,
                    Style = (Style)FindResource("GhostBtn"),
                    Padding = new Thickness(0),
                    Margin = new Thickness(0),
                    BorderThickness = new Thickness(0),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Tag = answer
                };
                optBtn.Click += QuizOption_Click;
                QuizPanel.Children.Add(optBtn);
            }
        }

        private void QuizOption_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string answer)
            {
                string response = _chatbot.ProcessInput(answer);
                ShowQuizFeedback(response);
            }
        }

        private void ShowQuizFeedback(string response)
        {
            QuizPanel.Children.Clear();

            bool correct = response.StartsWith("Correct");
            bool finished = response.Contains("Quiz complete");

            // Result icon
            QuizPanel.Children.Add(new TextBlock
            {
                Text = correct ? "✅" : "❌",
                FontSize = 36,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            });

            QuizPanel.Children.Add(new TextBlock
            {
                Text = correct ? "Correct!" : "Incorrect",
                Foreground = correct ? _success : _danger,
                FontSize = 20, FontWeight = FontWeights.Bold,
                FontFamily = _uiFont,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            });

            // Explanation card
            QuizPanel.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(20, 27, 45)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(30, 42, 66)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 14, 20, 14),
                Margin = new Thickness(0, 0, 0, 24),
                Child = new TextBlock
                {
                    Text = response,
                    Foreground = _textPri,
                    FontSize = 13, TextWrapping = TextWrapping.Wrap,
                    FontFamily = _uiFont, LineHeight = 22
                }
            });

            if (finished)
            {
                var restartBtn = new Button
                {
                    Style = (Style)FindResource("ActionBtn"),
                    Content = "Play Again",
                    Padding = new Thickness(24, 10, 24, 10),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                restartBtn.Click += (s, ev) => ShowQuizLanding();
                QuizPanel.Children.Add(restartBtn);
                RefreshLogPanel();
            }
            else
            {
                var nextBtn = new Button
                {
                    Style = (Style)FindResource("ActionBtn"),
                    Content = "Next Question",
                    Padding = new Thickness(24, 10, 24, 10),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                nextBtn.Click += (s, ev) => ShowQuizQuestion();
                QuizPanel.Children.Add(nextBtn);
            }
        }

        // ── Log panel ─────────────────────────────────────────────────────────
        private void RefreshLogPanel()
        {
            LogPanel.Children.Clear();

            if (!_chatbot.ActivityLog.Any())
            {
                LogPanel.Children.Add(new TextBlock
                {
                    Text = "No activity recorded yet.",
                    Foreground = _textSec,
                    FontFamily = _uiFont,
                    FontSize = 13
                });
                return;
            }

            int n = 1;
            foreach (var entry in _chatbot.ActivityLog.Take(10))
            {
                var card = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(25, 32, 53)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(30, 42, 66)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(16, 12, 16, 12),
                    Margin = new Thickness(0, 4, 0, 4)
                };

                var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

                // Number badge
                row.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(30, 50, 96)),
                    Width = 26, Height = 26, CornerRadius = new CornerRadius(13),
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = new TextBlock
                    {
                        Text = $"{n++}",
                        Foreground = _accent, FontSize = 11, FontWeight = FontWeights.Bold,
                        FontFamily = _uiFont,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });

                row.Children.Add(new TextBlock
                {
                    Text = entry.ToString(),
                    Foreground = _textPri,
                    FontFamily = _uiFont,
                    FontSize = 13, LineHeight = 20,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 700
                });

                card.Child = row;
                LogPanel.Children.Add(card);
            }
        }
    }
}
