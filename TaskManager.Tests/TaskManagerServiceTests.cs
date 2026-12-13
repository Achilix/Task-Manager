using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManager.Data;
using TaskManager.Models;
using TaskManager.Services;
using TaskStatus = TaskManager.Models.TaskStatus;

namespace TaskManager.Tests;

/// <summary>
/// Integration tests for AuthService, TaskService, and SQLite persistence covering the design report test plan.
/// </summary>
public sealed class TaskManagerServiceTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public TaskManagerServiceTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"taskmanager_test_{Guid.NewGuid():N}.db");
        _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;

        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    private AppDbContext CreateContext() => new(_dbOptions);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }

    [Fact]
    public void Register_ExistingUsername_IsRejectedWithMessage()
    {
        var auth = new AuthService(CreateContext);

        ServiceResult<User> first = auth.Register("alice", "Password123", "Password123");
        ServiceResult<User> duplicate = auth.Register("Alice", "Password456", "Password456");

        Assert.True(first.Success);
        Assert.False(duplicate.Success);
        Assert.False(string.IsNullOrWhiteSpace(duplicate.Message));
    }

    [Fact]
    public void Register_ShortPasswordOrMismatchedConfirmation_IsRejected()
    {
        var auth = new AuthService(CreateContext);

        ServiceResult<User> shortPwd = auth.Register("bob", "short", "short");
        ServiceResult<User> mismatch = auth.Register("bob", "Password123", "Password999");

        Assert.False(shortPwd.Success);
        Assert.Contains("8", shortPwd.Message);
        Assert.False(mismatch.Success);
        Assert.Contains("match", mismatch.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Register_StoresBCryptHashInsteadOfPlainText()
    {
        var auth = new AuthService(CreateContext);
        const string plainPassword = "SuperSecretPassword1";

        ServiceResult<User> result = auth.Register("charlie", plainPassword, plainPassword);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotEqual(plainPassword, result.Data!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(plainPassword, result.Data.PasswordHash));
    }

    [Fact]
    public void Login_WrongPasswordAndWrongUsername_ReturnSameDeniedMessage()
    {
        var auth = new AuthService(CreateContext);
        auth.Register("alice", "Password123", "Password123");

        ServiceResult<User> wrongPassword = auth.Login("alice", "WrongPassword");
        ServiceResult<User> wrongUsername = auth.Login("nonexistent", "Password123");

        Assert.False(wrongPassword.Success);
        Assert.False(wrongUsername.Success);
        Assert.Equal(wrongUsername.Message, wrongPassword.Message);
        Assert.Null(auth.CurrentUser);
    }

    [Fact]
    public void SaveTask_WithoutTitle_IsRejectedWithMessage()
    {
        var auth = new AuthService(CreateContext);
        auth.Register("alice", "Password123", "Password123");
        auth.Login("alice", "Password123");

        var taskService = new TaskService(auth, CreateContext);
        ServiceResult<TaskItem> addResult = taskService.Add("   ", "Some description", null, TaskPriority.Medium, TaskStatus.ToDo);

        Assert.False(addResult.Success);
        Assert.Contains("title", addResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AddEditDeleteTask_PersistsAcrossRestart()
    {
        // Session 1: register, login, and add task
        var auth1 = new AuthService(CreateContext);
        auth1.Register("alice", "Password123", "Password123");
        auth1.Login("alice", "Password123");
        var service1 = new TaskService(auth1, CreateContext);

        DateTime due = DateTime.Today.AddDays(3);
        ServiceResult<TaskItem> added = service1.Add("Write report", "Finish section 5", due, TaskPriority.High, TaskStatus.ToDo);
        Assert.True(added.Success);
        int taskId = added.Data!.Id;

        // Session 2 (simulates app restart): login again and verify task persisted, then edit
        var auth2 = new AuthService(CreateContext);
        Assert.True(auth2.Login("alice", "Password123").Success);
        var service2 = new TaskService(auth2, CreateContext);

        IReadOnlyList<TaskItem> loaded = service2.GetTasks();
        TaskItem item = Assert.Single(loaded);
        Assert.Equal("Write report", item.Title);
        Assert.Equal(TaskPriority.High, item.Priority);

        ServiceResult<TaskItem> updated = service2.Update(
            taskId,
            "Write final report",
            "Completed all sections",
            due.AddDays(1),
            TaskPriority.Low,
            TaskStatus.Done);
        Assert.True(updated.Success);

        // Session 3 (another restart): verify edit persisted, then delete and verify deletion persisted
        var auth3 = new AuthService(CreateContext);
        auth3.Login("alice", "Password123");
        var service3 = new TaskService(auth3, CreateContext);

        TaskItem afterEdit = Assert.Single(service3.GetTasks());
        Assert.Equal("Write final report", afterEdit.Title);
        Assert.Equal(TaskStatus.Done, afterEdit.Status);
        Assert.Equal(TaskPriority.Low, afterEdit.Priority);

        Assert.True(service3.Delete(taskId).Success);
        Assert.Empty(service3.GetTasks());
    }

    [Fact]
    public void SecondUser_CannotViewEditOrDeleteFirstUsersTasks()
    {
        var auth = new AuthService(CreateContext);
        auth.Register("user1", "Password123", "Password123");
        auth.Register("user2", "Password123", "Password123");

        auth.Login("user1", "Password123");
        var taskService = new TaskService(auth, CreateContext);
        ServiceResult<TaskItem> user1Task = taskService.Add("User 1 Private Task", "", null, TaskPriority.High, TaskStatus.ToDo);
        Assert.True(user1Task.Success);
        auth.Logout();

        auth.Login("user2", "Password123");
        Assert.Empty(taskService.GetTasks());
        Assert.False(taskService.Update(user1Task.Data!.Id, "Hacked", "", null, TaskPriority.Low, TaskStatus.Done).Success);
        Assert.False(taskService.Delete(user1Task.Data!.Id).Success);
        auth.Logout();

        auth.Login("user1", "Password123");
        TaskItem intact = Assert.Single(taskService.GetTasks());
        Assert.Equal("User 1 Private Task", intact.Title);
    }

    [Fact]
    public void SearchAndFilter_ReturnsOnlyMatchingTasks()
    {
        var auth = new AuthService(CreateContext);
        auth.Register("alice", "Password123", "Password123");
        auth.Login("alice", "Password123");
        var taskService = new TaskService(auth, CreateContext);

        taskService.Add("Prepare presentation", "Slides", null, TaskPriority.High, TaskStatus.InProgress);
        taskService.Add("Buy groceries", "Milk and bread", null, TaskPriority.Low, TaskStatus.ToDo);
        taskService.Add("Prepare demo script", "SQLite demo", null, TaskPriority.Medium, TaskStatus.Done);

        IReadOnlyList<TaskItem> searchResults = taskService.GetTasks(searchText: "prepare");
        Assert.Equal(2, searchResults.Count);

        IReadOnlyList<TaskItem> statusResults = taskService.GetTasks(statusFilter: TaskStatus.Done);
        TaskItem doneTask = Assert.Single(statusResults);
        Assert.Equal("Prepare demo script", doneTask.Title);

        IReadOnlyList<TaskItem> priorityResults = taskService.GetTasks(priorityFilter: TaskPriority.High);
        TaskItem highTask = Assert.Single(priorityResults);
        Assert.Equal("Prepare presentation", highTask.Title);

        IReadOnlyList<TaskItem> combined = taskService.GetTasks(
            searchText: "prepare",
            statusFilter: TaskStatus.InProgress,
            priorityFilter: TaskPriority.High);
        Assert.Single(combined);
    }

    [Fact]
    public void DbSeeder_SeedsDemoUsersOnce_AndIsolatesTheirTasks()
    {
        using (var db = CreateContext())
        {
            DbSeeder.SeedIfEmpty(db);
            DbSeeder.SeedIfEmpty(db); // Should be idempotent when called again
        }

        var auth = new AuthService(CreateContext);
        var taskService = new TaskService(auth, CreateContext);

        Assert.True(auth.Login("alice", DbSeeder.DemoPassword).Success);
        Assert.Equal(4, taskService.GetTasks().Count);
        auth.Logout();

        Assert.True(auth.Login("bob", DbSeeder.DemoPassword).Success);
        Assert.Equal(2, taskService.GetTasks().Count);
    }
}
