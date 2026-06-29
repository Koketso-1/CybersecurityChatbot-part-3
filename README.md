# CyberGuard — Cybersecurity Awareness Chatbot (Part 3 / POE)

## Overview

A WPF desktop application built in C# for PROG6221 POE Part 3. It extends the Part 1 and Part 2 chatbot
with a full graphical interface, task management, a cybersecurity quiz, NLP keyword detection, and an
activity log.

## Features

### Task 1 — Task Assistant with Reminders
- Add cybersecurity tasks (e.g. "Enable two-factor authentication")
- Optional reminder date via DatePicker or natural language ("remind me in 3 days")
- View all tasks with status badges (Pending / Done)
- Mark tasks as completed or delete them
- All task events are logged to the activity log

### Task 2 — Cybersecurity Mini-Game (Quiz)
- 11 questions covering phishing, passwords, 2FA, VPNs, malware, ransomware, encryption
- Mix of multiple-choice (A/B/C/D) and true/false questions
- Immediate feedback with explanation after each answer
- Final score with motivational message
- Scores logged to activity log

### Task 3 — NLP Simulation
- Keyword detection using `string.Contains()` across synonym arrays
- Handles varied phrasing: "remind me to update my password" → adds a reminder task
- Fallback: "I didn't quite understand that. Could you rephrase?"
- Recognised keywords: phishing, password, 2FA, malware, vpn, firewall, encryption, privacy, backup, update, social engineering, safe browsing

### Task 4 — Activity Log
- Logs every significant action: task added/completed/deleted, quiz started/answered/completed, reminders set
- Accessible via 'show log' in chat or the Activity Log nav panel
- Displays last 10 actions with timestamps

## How to Run

1. Open `CybersecurityChatbot.sln` in Visual Studio 2022+
2. Ensure .NET 8 SDK is installed
3. Press F5 to build and run

## Optional Voice Greeting

Place a file named `greeting.wav` in the build output folder (`bin\Debug\net8.0-windows\`) to play a
custom audio greeting on startup.

## Project Structure

```
CybersecurityChatbot/
    ChatbotEngine.cs        - NLP engine, task manager, quiz engine, activity log
    MainWindow.xaml         - Dark terminal-style UI layout
    MainWindow.xaml.cs      - Code-behind: navigation, chat, task panel, quiz panel, log panel
    App.xaml / App.xaml.cs  - Application entry point
    CybersecurityChatbot.csproj
```

## Student

ST10493160 — IIE Rosebank College Durban, PROG6221 POE 2026
