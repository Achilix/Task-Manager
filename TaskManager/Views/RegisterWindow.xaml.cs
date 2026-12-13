using System.Windows;
using TaskManager.Models;
using TaskManager.Services;

namespace TaskManager.Views;

/// <summary>
/// Registration dialog for creating a new user account.
/// </summary>
public partial class RegisterWindow : Window
{
    private readonly AuthService _authService;

    public string? RegisteredUsername { get; private set; }

    public RegisterWindow(AuthService authService)
    {
        InitializeComponent();
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        Loaded += (_, _) => UsernameTextBox.Focus();
    }

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;

        try
        {
            ServiceResult<User> result = _authService.Register(
                UsernameTextBox.Text,
                PasswordBox.Password,
                ConfirmPasswordBox.Password);

            if (!result.Success || result.Data is null)
            {
                ErrorText.Text = result.Message;
                ErrorBanner.Visibility = Visibility.Visible;
                return;
            }

            RegisteredUsername = result.Data.Username;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = $"Unable to create account: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }
}
