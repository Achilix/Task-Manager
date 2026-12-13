using System.Windows;
using TaskManager.Data;
using TaskManager.Services;
using TaskManager.Views;

namespace TaskManager;

/// <summary>
/// Controls application startup, database initialization, and the Login -> MainWindow -> Logout flow.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            using var db = new AppDbContext();
            db.Database.EnsureCreated();
            DbSeeder.SeedIfEmpty(db);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to initialize the local database: {ex.Message}",
                "Database Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var authService = new AuthService();
        var taskService = new TaskService(authService);

        RunApplicationLoop(authService, taskService);
    }

    private void RunApplicationLoop(AuthService authService, TaskService taskService)
    {
        while (true)
        {
            var loginWindow = new LoginWindow(authService);
            bool? loginResult = loginWindow.ShowDialog();

            if (loginResult != true || authService.CurrentUser is null)
            {
                Shutdown();
                return;
            }

            var mainWindow = new MainWindow(authService, taskService);
            mainWindow.ShowDialog();

            if (!mainWindow.LoggedOut)
            {
                Shutdown();
                return;
            }
        }
    }
}
