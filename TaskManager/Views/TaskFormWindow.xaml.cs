using System.Windows;
using TaskManager.Models;
using TaskManager.Services;
using TaskStatus = TaskManager.Models.TaskStatus;

namespace TaskManager.Views;

/// <summary>
/// Modal form window for creating or editing a user task.
/// </summary>
public partial class TaskFormWindow : Window
{
    private sealed record EnumOption<T>(T Value, string Label);

    private readonly TaskService _taskService;
    private readonly TaskItem? _editingTask;

    public TaskFormWindow(TaskService taskService, TaskItem? existingTask = null)
    {
        InitializeComponent();
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        _editingTask = existingTask;

        InitializeDropdowns();
        PopulateFields();

        Loaded += (_, _) =>
        {
            TitleTextBox.Focus();
            TitleTextBox.CaretIndex = TitleTextBox.Text.Length;
        };
    }

    private void InitializeDropdowns()
    {
        PriorityComboBox.ItemsSource = new[]
        {
            new EnumOption<TaskPriority>(TaskPriority.Low, "Low"),
            new EnumOption<TaskPriority>(TaskPriority.Medium, "Medium"),
            new EnumOption<TaskPriority>(TaskPriority.High, "High")
        };

        StatusComboBox.ItemsSource = new[]
        {
            new EnumOption<TaskStatus>(TaskStatus.ToDo, "To Do"),
            new EnumOption<TaskStatus>(TaskStatus.InProgress, "In Progress"),
            new EnumOption<TaskStatus>(TaskStatus.Done, "Done")
        };
    }

    private void PopulateFields()
    {
        if (_editingTask is null)
        {
            Title = "Add Task";
            HeaderTitle.Text = "Add Task";
            HeaderSubtitle.Text = "Create a new task in your personal list.";
            PriorityComboBox.SelectedValue = TaskPriority.Medium;
            StatusComboBox.SelectedValue = TaskStatus.ToDo;
            return;
        }

        Title = "Edit Task";
        HeaderTitle.Text = "Edit Task";
        HeaderSubtitle.Text = "Update the details for this task.";
        TitleTextBox.Text = _editingTask.Title;
        DescriptionTextBox.Text = _editingTask.Description;
        DueDatePicker.SelectedDate = _editingTask.DueDate;
        PriorityComboBox.SelectedValue = _editingTask.Priority;
        StatusComboBox.SelectedValue = _editingTask.Status;
    }

    private void ClearDateButton_Click(object sender, RoutedEventArgs e)
    {
        DueDatePicker.SelectedDate = null;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;

        TaskPriority priority = PriorityComboBox.SelectedValue is TaskPriority p
            ? p
            : TaskPriority.Medium;
        TaskStatus status = StatusComboBox.SelectedValue is TaskStatus s
            ? s
            : TaskStatus.ToDo;

        try
        {
            ServiceResult<TaskItem> result = _editingTask is null
                ? _taskService.Add(
                    TitleTextBox.Text,
                    DescriptionTextBox.Text,
                    DueDatePicker.SelectedDate,
                    priority,
                    status)
                : _taskService.Update(
                    _editingTask.Id,
                    TitleTextBox.Text,
                    DescriptionTextBox.Text,
                    DueDatePicker.SelectedDate,
                    priority,
                    status);

            if (!result.Success)
            {
                ErrorText.Text = result.Message;
                ErrorBanner.Visibility = Visibility.Visible;
                return;
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = $"Unable to save task: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }
}
