# Task Manager

A Windows desktop application for personal task management with user accounts, built with **C#**, **.NET 10**, **WPF**, **Entity Framework Core**, **SQLite**, and **BCrypt.Net-Next**.

## Features

- **User Accounts & Authentication**
  - Register a new account with a unique username and password (minimum 8 characters with confirmation).
  - Passwords are hashed using BCrypt (`BCrypt.Net-Next`) and never stored or displayed in plain text.
  - Sign in and sign out cleanly; failed sign-in attempts return the same generic error message for invalid usernames and wrong passwords.
- **Personal Task Management**
  - Create, view, edit, and delete tasks with title, description, optional due date, priority (`Low`, `Medium`, `High`), and status (`ToDo`, `InProgress`, `Done`).
  - Confirmation prompt before deleting a task.
  - Strict data isolation: all reads, updates, and deletions are filtered by the logged-in user's ID.
- **Search, Filtering & Dashboard**
  - Live search by task title and filtering by status and priority.
  - Summary counters (`Total Tasks`, `To Do`, `In Progress`, `Done`, `Overdue`) and visual highlighting for overdue tasks.

## Architecture & Project Structure

The solution follows a three-layer architecture separating WPF screens, business/service logic, and EF Core data access:

```text
TaskManager.slnx
├── TaskManager/
│   ├── Models/
│   │   ├── User.cs
│   │   ├── TaskItem.cs
│   │   ├── TaskPriority.cs
│   │   └── TaskStatus.cs
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   └── DbSeeder.cs
│   ├── Services/
│   │   ├── AuthService.cs
│   │   ├── TaskService.cs
│   │   └── ServiceResult.cs
│   ├── Views/
│   │   ├── LoginWindow.xaml(.cs)
│   │   ├── RegisterWindow.xaml(.cs)
│   │   ├── MainWindow.xaml(.cs)
│   │   └── TaskFormWindow.xaml(.cs)
│   ├── App.xaml(.cs)
│   └── TaskManager.csproj
└── TaskManager.Tests/
    ├── TaskManagerServiceTests.cs
    └── TaskManager.Tests.csproj
```

## Database

On startup, `AppDbContext` initializes a local SQLite database at:

```text
%LocalAppData%\TaskManager\taskmanager.db
```

- **Users**: `Id` (PK), `Username` (required, unique), `PasswordHash` (required), `CreatedAt`
- **Tasks**: `Id` (PK), `UserId` (FK to `Users.Id`), `Title` (required), `Description`, `DueDate` (optional), `Priority`, `Status`, `CreatedAt`

## Demo Accounts

When the `Users` table is empty on startup, `DbSeeder.SeedIfEmpty` seeds two demo accounts for testing and demonstrating user isolation:

| Username | Password | Seeded Tasks |
| --- | --- | --- |
| `alice` | `Password123!` | 4 sample tasks (`ToDo`, `InProgress`, `Done`, including an overdue task) |
| `bob` | `Password123!` | 2 separate sample tasks |

You can also create new accounts anytime from the **Register** link on the sign-in screen.

## Getting Started

### Prerequisites

- Windows OS
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Build

```powershell
dotnet build TaskManager.slnx
```

### Run the Application

```powershell
dotnet run --project TaskManager/TaskManager.csproj
```

### Run Tests

The xUnit test suite in `TaskManager.Tests` tests registration validation, BCrypt hashing, login error handling, task validation, SQLite persistence across sessions, user isolation, and search/filtering:

```powershell
dotnet test TaskManager.slnx
```
