using Microsoft.EntityFrameworkCore;
using TaskManager.Data;
using TaskManager.Models;
using TaskStatus = TaskManager.Models.TaskStatus;

namespace TaskManager.Services;

/// <summary>
/// Manages CRUD, search, and filtering operations for tasks scoped to the currently logged-in user.
/// </summary>
public class TaskService
{
    private readonly AuthService _authService;
    private readonly Func<AppDbContext> _contextFactory;

    public TaskService(AuthService authService)
        : this(authService, () => new AppDbContext())
    {
    }

    public TaskService(AuthService authService, Func<AppDbContext> contextFactory)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    }

    public IReadOnlyList<TaskItem> GetTasks(
        string? searchText = null,
        TaskStatus? statusFilter = null,
        TaskPriority? priorityFilter = null)
    {
        User? currentUser = _authService.CurrentUser;
        if (currentUser is null)
        {
            return Array.Empty<TaskItem>();
        }

        using AppDbContext db = _contextFactory();

        IQueryable<TaskItem> query = db.Tasks
            .AsNoTracking()
            .Where(t => t.UserId == currentUser.Id);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim().ToLowerInvariant();
            query = query.Where(t => t.Title.ToLower().Contains(term));
        }

        if (statusFilter.HasValue)
        {
            query = query.Where(t => t.Status == statusFilter.Value);
        }

        if (priorityFilter.HasValue)
        {
            query = query.Where(t => t.Priority == priorityFilter.Value);
        }

        return query
            .OrderBy(t => t.Status == TaskStatus.Done)
            .ThenBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.Priority)
            .ThenByDescending(t => t.CreatedAt)
            .ToList();
    }

    public ServiceResult<TaskItem> Add(
        string? title,
        string? description,
        DateTime? dueDate,
        TaskPriority priority,
        TaskStatus status)
    {
        User? currentUser = _authService.CurrentUser;
        if (currentUser is null)
        {
            return new ServiceResult<TaskItem>(false, null, "You must be logged in to add tasks.");
        }

        string normalizedTitle = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            return new ServiceResult<TaskItem>(false, null, "Task title is required.");
        }

        if (normalizedTitle.Length > 200)
        {
            return new ServiceResult<TaskItem>(false, null, "Task title must be 200 characters or fewer.");
        }

        var task = new TaskItem
        {
            UserId = currentUser.Id,
            Title = normalizedTitle,
            Description = (description ?? string.Empty).Trim(),
            DueDate = dueDate?.Date,
            Priority = priority,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        using AppDbContext db = _contextFactory();
        db.Tasks.Add(task);
        db.SaveChanges();

        return new ServiceResult<TaskItem>(true, task, "Task added successfully.");
    }

    public ServiceResult<TaskItem> Update(
        int taskId,
        string? title,
        string? description,
        DateTime? dueDate,
        TaskPriority priority,
        TaskStatus status)
    {
        User? currentUser = _authService.CurrentUser;
        if (currentUser is null)
        {
            return new ServiceResult<TaskItem>(false, null, "You must be logged in to update tasks.");
        }

        string normalizedTitle = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            return new ServiceResult<TaskItem>(false, null, "Task title is required.");
        }

        if (normalizedTitle.Length > 200)
        {
            return new ServiceResult<TaskItem>(false, null, "Task title must be 200 characters or fewer.");
        }

        using AppDbContext db = _contextFactory();
        TaskItem? task = db.Tasks.FirstOrDefault(t => t.Id == taskId && t.UserId == currentUser.Id);
        if (task is null)
        {
            return new ServiceResult<TaskItem>(false, null, "Task not found or access denied.");
        }

        task.Title = normalizedTitle;
        task.Description = (description ?? string.Empty).Trim();
        task.DueDate = dueDate?.Date;
        task.Priority = priority;
        task.Status = status;

        db.SaveChanges();

        return new ServiceResult<TaskItem>(true, task, "Task updated successfully.");
    }

    public ServiceResult Delete(int taskId)
    {
        User? currentUser = _authService.CurrentUser;
        if (currentUser is null)
        {
            return new ServiceResult(false, "You must be logged in to delete tasks.");
        }

        using AppDbContext db = _contextFactory();
        TaskItem? task = db.Tasks.FirstOrDefault(t => t.Id == taskId && t.UserId == currentUser.Id);
        if (task is null)
        {
            return new ServiceResult(false, "Task not found or access denied.");
        }

        db.Tasks.Remove(task);
        db.SaveChanges();

        return new ServiceResult(true, "Task deleted successfully.");
    }
}
