using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskManager.Models;
using TaskManager.Services;
using TaskStatus = TaskManager.Models.TaskStatus;

namespace TaskManager.Views;

/// <summary>
/// Main task dashboard for viewing, searching, filtering, creating, editing, and deleting user tasks.
/// </summary>
public partial class MainWindow : Window
{
    private sealed record FilterOption<T>(T? Value, string Label) where T : struct;

    private sealed class TaskRowViewModel
    {
        public TaskItem Task { get; }
        public string Title => Task.Title;
        public string DescriptionDisplay => string.IsNullOrWhiteSpace(Task.Description) ? "—" : Task.Description;
        public string PriorityLabel => Task.Priority.ToString();
        public string StatusLabel => Task.Status switch
        {
            TaskStatus.ToDo => "To Do",
            TaskStatus.InProgress => "In Progress",
            TaskStatus.Done => "Done",
            _ => Task.Status.ToString()
        };

        public bool IsOverdue =>
            Task.DueDate.HasValue &&
            Task.DueDate.Value.Date < DateTime.Today &&
            Task.Status != TaskStatus.Done;

        public string DueDateDisplay => Task.DueDate.HasValue
            ? (IsOverdue ? $"{Task.DueDate.Value:yyyy-MM-dd} (Overdue)" : $"{Task.DueDate.Value:yyyy-MM-dd}")
            : "—";

        public string CreatedDisplay => Task.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd");

        public Brush DueDateForeground => IsOverdue ? OverdueBrush : MutedTextBrush;
        public FontWeight DueDateFontWeight => IsOverdue ? FontWeights.SemiBold : FontWeights.Normal;

        public Brush PriorityBackground => Task.Priority switch
        {
            TaskPriority.High => HighPriorityBg,
            TaskPriority.Medium => MediumPriorityBg,
            _ => LowPriorityBg
        };

        public Brush PriorityForeground => Task.Priority switch
        {
            TaskPriority.High => HighPriorityFg,
            TaskPriority.Medium => MediumPriorityFg,
            _ => LowPriorityFg
        };

        public Brush StatusBackground => Task.Status switch
        {
            TaskStatus.Done => DoneStatusBg,
            TaskStatus.InProgress => InProgressStatusBg,
            _ => ToDoStatusBg
        };

        public Brush StatusForeground => Task.Status switch
        {
            TaskStatus.Done => DoneStatusFg,
            TaskStatus.InProgress => InProgressStatusFg,
            _ => ToDoStatusFg
        };

        public TaskRowViewModel(TaskItem task)
        {
            Task = task;
        }

        private static readonly Brush OverdueBrush = CreateBrush("#DC2626");
        private static readonly Brush MutedTextBrush = CreateBrush("#475569");

        private static readonly Brush HighPriorityBg = CreateBrush("#FEE2E2");
        private static readonly Brush HighPriorityFg = CreateBrush("#B91C1C");
        private static readonly Brush MediumPriorityBg = CreateBrush("#FEF3C7");
        private static readonly Brush MediumPriorityFg = CreateBrush("#B45309");
        private static readonly Brush LowPriorityBg = CreateBrush("#E0F2FE");
        private static readonly Brush LowPriorityFg = CreateBrush("#0369A1");

        private static readonly Brush DoneStatusBg = CreateBrush("#DCFCE7");
        private static readonly Brush DoneStatusFg = CreateBrush("#15803D");
        private static readonly Brush InProgressStatusBg = CreateBrush("#DBEAFE");
        private static readonly Brush InProgressStatusFg = CreateBrush("#1D4ED8");
        private static readonly Brush ToDoStatusBg = CreateBrush("#F1F5F9");
        private static readonly Brush ToDoStatusFg = CreateBrush("#334155");

        private static SolidColorBrush CreateBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }

    private readonly AuthService _authService;
    private readonly TaskService _taskService;
    private bool _isInitializingFilters;

    public bool LoggedOut { get; private set; }

    public MainWindow(AuthService authService, TaskService taskService)
    {
        InitializeComponent();
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));

        CurrentUserText.Text = $"Signed in as {_authService.CurrentUser?.Username ?? "Unknown"}";

        InitializeFilters();
        RefreshTasks();
    }

    private void InitializeFilters()
    {
        _isInitializingFilters = true;

        StatusFilterComboBox.ItemsSource = new[]
        {
            new FilterOption<TaskStatus>(null, "All Statuses"),
            new FilterOption<TaskStatus>(TaskStatus.ToDo, "To Do"),
            new FilterOption<TaskStatus>(TaskStatus.InProgress, "In Progress"),
            new FilterOption<TaskStatus>(TaskStatus.Done, "Done")
        };
        StatusFilterComboBox.SelectedIndex = 0;

        PriorityFilterComboBox.ItemsSource = new[]
        {
            new FilterOption<TaskPriority>(null, "All Priorities"),
            new FilterOption<TaskPriority>(TaskPriority.Low, "Low"),
            new FilterOption<TaskPriority>(TaskPriority.Medium, "Medium"),
            new FilterOption<TaskPriority>(TaskPriority.High, "High")
        };
        PriorityFilterComboBox.SelectedIndex = 0;

        _isInitializingFilters = false;
    }

    private void RefreshTasks()
    {
        if (_authService.CurrentUser is null)
        {
            return;
        }

        IReadOnlyList<TaskItem> allUserTasks = _taskService.GetTasks();
        UpdateSummaryCards(allUserTasks);

        string? searchText = SearchTextBox.Text;
        TaskStatus? statusFilter = (StatusFilterComboBox.SelectedItem as FilterOption<TaskStatus>)?.Value;
        TaskPriority? priorityFilter = (PriorityFilterComboBox.SelectedItem as FilterOption<TaskPriority>)?.Value;

        IReadOnlyList<TaskItem> filteredTasks = _taskService.GetTasks(searchText, statusFilter, priorityFilter);
        List<TaskRowViewModel> rows = filteredTasks.Select(t => new TaskRowViewModel(t)).ToList();

        TasksDataGrid.ItemsSource = rows;
        UpdateActionButtons();

        bool hasActiveFilter = !string.IsNullOrWhiteSpace(searchText) || statusFilter.HasValue || priorityFilter.HasValue;
        EmptyStatePanel.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyStateSubtext.Text = hasActiveFilter
            ? "Try clearing your search or filters."
            : "Click '+ Add Task' to create your first task.";

        FooterSummaryText.Text = hasActiveFilter
            ? $"Showing {rows.Count} of {allUserTasks.Count} task(s)"
            : $"Showing {rows.Count} task(s)";
    }

    private void UpdateSummaryCards(IReadOnlyList<TaskItem> allTasks)
    {
        DateTime today = DateTime.Today;
        TotalCountText.Text = allTasks.Count.ToString();
        ToDoCountText.Text = allTasks.Count(t => t.Status == TaskStatus.ToDo).ToString();
        InProgressCountText.Text = allTasks.Count(t => t.Status == TaskStatus.InProgress).ToString();
        DoneCountText.Text = allTasks.Count(t => t.Status == TaskStatus.Done).ToString();
        OverdueCountText.Text = allTasks.Count(t =>
            t.DueDate.HasValue && t.DueDate.Value.Date < today && t.Status != TaskStatus.Done).ToString();
    }

    private TaskItem? GetSelectedTask()
    {
        return (TasksDataGrid.SelectedItem as TaskRowViewModel)?.Task;
    }

    private void UpdateActionButtons()
    {
        bool hasSelection = GetSelectedTask() is not null;
        EditButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
    }

    private void FilterControl_Changed(object sender, EventArgs e)
    {
        if (_isInitializingFilters)
        {
            return;
        }

        RefreshTasks();
    }

    private void ClearFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        _isInitializingFilters = true;
        SearchTextBox.Text = string.Empty;
        StatusFilterComboBox.SelectedIndex = 0;
        PriorityFilterComboBox.SelectedIndex = 0;
        _isInitializingFilters = false;

        RefreshTasks();
    }

    private void TasksDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateActionButtons();
    }

    private void TasksDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GetSelectedTask() is not null)
        {
            OpenEditSelectedTask();
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var form = new TaskFormWindow(_taskService)
        {
            Owner = this
        };

        if (form.ShowDialog() == true)
        {
            RefreshTasks();
        }
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        OpenEditSelectedTask();
    }

    private void OpenEditSelectedTask()
    {
        TaskItem? selectedTask = GetSelectedTask();
        if (selectedTask is null)
        {
            return;
        }

        var form = new TaskFormWindow(_taskService, selectedTask)
        {
            Owner = this
        };

        if (form.ShowDialog() == true)
        {
            RefreshTasks();
        }
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        TaskItem? selectedTask = GetSelectedTask();
        if (selectedTask is null)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            this,
            $"Are you sure you want to delete \"{selectedTask.Title}\"?",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        ServiceResult result = _taskService.Delete(selectedTask.Id);
        if (!result.Success)
        {
            MessageBox.Show(this, result.Message, "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        RefreshTasks();
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        _authService.Logout();
        LoggedOut = true;
        Close();
    }
}
