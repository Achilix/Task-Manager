using TaskManager.Models;
using TaskStatus = TaskManager.Models.TaskStatus;

namespace TaskManager.Data;

/// <summary>
/// Seeds sample user accounts and tasks on first launch when the database is empty.
/// </summary>
public static class DbSeeder
{
    public const string DemoPassword = "Password123!";

    public static void SeedIfEmpty(AppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (db.Users.Any())
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        DateTime today = DateTime.Today;

        var alice = new User
        {
            Username = "alice",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword),
            CreatedAt = now,
            Tasks = new List<TaskItem>
            {
                new()
                {
                    Title = "Prepare WPF UI demo",
                    Description = "Verify login, task form, search, and filters before presentation.",
                    DueDate = today.AddDays(-1),
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    CreatedAt = now.AddDays(-3)
                },
                new()
                {
                    Title = "Finish C# project report",
                    Description = "Finalize architecture diagram and testing plan results.",
                    DueDate = today.AddDays(2),
                    Priority = TaskPriority.High,
                    Status = TaskStatus.InProgress,
                    CreatedAt = now.AddDays(-2)
                },
                new()
                {
                    Title = "Review EF Core SQLite schema",
                    Description = "Confirm foreign key and unique username constraints.",
                    DueDate = today.AddDays(-2),
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Done,
                    CreatedAt = now.AddDays(-4)
                },
                new()
                {
                    Title = "Organize project backlog",
                    Description = "Optional improvements for categories and dark mode.",
                    DueDate = null,
                    Priority = TaskPriority.Low,
                    Status = TaskStatus.ToDo,
                    CreatedAt = now.AddDays(-1)
                }
            }
        };

        var bob = new User
        {
            Username = "bob",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword),
            CreatedAt = now,
            Tasks = new List<TaskItem>
            {
                new()
                {
                    Title = "Test multi-user isolation",
                    Description = "Confirm alice's tasks are never visible to bob.",
                    DueDate = today.AddDays(3),
                    Priority = TaskPriority.High,
                    Status = TaskStatus.ToDo,
                    CreatedAt = now.AddDays(-1)
                },
                new()
                {
                    Title = "Push commits to GitHub",
                    Description = "Sync TaskManager solution and unit tests.",
                    DueDate = today.AddDays(-1),
                    Priority = TaskPriority.Medium,
                    Status = TaskStatus.Done,
                    CreatedAt = now.AddDays(-2)
                }
            }
        };

        db.Users.AddRange(alice, bob);
        db.SaveChanges();
    }
}
