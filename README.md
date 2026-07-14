# ⏱️💰 TimeMoney Manager

A smart personal **time & money management** web app — plan every day on a calendar (synced with Google Calendar), get reminded on time, and track income, expenses, budgets and savings goals. Built with **ASP.NET Core 8 MVC + jQuery**, mobile-first and desktop-friendly.

See [REQUIREMENTS.md](REQUIREMENTS.md) for the full specification.

## ✨ Features

- **Dashboard** — greeting, today's plan with one-tap complete, stat cards, spending doughnut, 6-month income/expense trend, budget snapshot.
- **Calendar** — FullCalendar month/week/day/list views, drag & drop rescheduling, click-a-day quick add, Google events shown alongside your tasks.
- **Tasks** — priorities, categories, statuses, filters (Today / Upcoming / Overdue / Completed), search, per-task reminders.
- **Google Calendar sync** — OAuth 2.0; push tasks to your primary calendar, edits & deletes stay in sync, Google events display in-app.
- **Notifications** — bell with unread badge, background reminder scheduler (checks every minute), budget alerts at 80% and 100%, browser push notifications.
- **Routines** — recurring habits (e.g. "Workout, Mon–Fri at 7:00") auto-generate tasks 7 days ahead on your calendar; pause/resume anytime.
- **Money** — income/expense transactions with categories & payment methods, monthly navigation, live summaries. Currency defaults to **৳ (Taka)**.
- **Budgets** — per-category monthly limits with progress bars, over-limit highlighting, "copy last month" button.
- **Savings goals** — target + deadline, contribution history, animated progress rings.
- **Reports & Insights** — every-month income/expense table & chart with year navigation, month expense breakdown by category, task analysis (completion rate, per-day trend, priority & weekday charts), CSV downloads (monthly transactions / yearly summary / task report) and Print → PDF.
- **Settings** — currency symbol, default reminder, Google connect/disconnect.

## 🚀 Run it

```bash
cd TimeMoneyManager
dotnet run
```

Open **http://localhost:5140**. On first run the **SQL Server** database `TimeMoneyManager` is created automatically (connection string in `appsettings.json`, currently `Server=DESKTOP-47ER5VK; User Id=sa`) with default categories **and demo data** so every screen looks alive.

- To start empty: set `"SeedDemoData": false` in `appsettings.json` and drop the `TimeMoneyManager` database.
- To reset: drop the `TimeMoneyManager` database in SQL Server and restart the app.

## 🏭 Production

`appsettings.Production.json` overrides the dev config when the app runs with `ASPNETCORE_ENVIRONMENT=Production`:
- put your production SQL Server connection string in `ConnectionStrings:Default`
- put your production Google OAuth credentials under `Google`
- demo seeding is already off and logging is reduced to warnings

## 🔗 Google Calendar (optional, one-time)

1. In [Google Cloud Console](https://console.cloud.google.com/): create a project → enable **Google Calendar API**.
2. Configure the OAuth consent screen (External, add yourself as test user).
3. Create an **OAuth client ID** (Web application) with redirect URI `http://localhost:5140/GoogleAuth/Callback`.
4. Put the Client ID/Secret in `appsettings.json` under `Google`.
5. Restart, then **Settings → Connect Google Calendar**.

The app also shows this guide at **/GoogleAuth/Setup** with your exact redirect URI ready to copy.

## 🧱 Tech stack

| Layer | Choice |
|---|---|
| Backend | ASP.NET Core 8 MVC |
| Database | SQL Server via EF Core 8 (auto-created) |
| Front-end | jQuery 3, Bootstrap 5.3, Bootstrap Icons |
| Calendar | FullCalendar 6 |
| Charts | Chart.js 4 |
| Google | Google.Apis.Calendar.v3 |
| Reminders | .NET BackgroundService (1-min scan) |

## 📱 Responsive design

- **Desktop:** gradient sidebar navigation + topbar with notification bell.
- **Mobile:** bottom navigation bar with a "More" sheet; touch-friendly cards, modals and calendar list view.
