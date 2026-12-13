using System.Windows;
using System.Windows.Media;
using TaskManager.Models;
using TaskManager.Services;

namespace TaskManager.Views;

/// <summary>
/// Sign-in screen allowing users to authenticate or navigate to registration.
/// </summary>
public partial class LoginWindow : Window
{
    private readonly AuthService _authService;

    public LoginWindow(AuthService authService)
    {
        InitializeComponent();
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        Loaded += (_, _) => UsernameTextBox.Focus();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        HideBanner();

        try
        {
            ServiceResult<User> result = _authService.Login(
                UsernameTextBox.Text,
                PasswordBox.Password);

            if (!result.Success)
            {
                ShowBanner(result.Message, isError: true);
                PasswordBox.Clear();
                PasswordBox.Focus();
                return;
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            ShowBanner($"Unable to sign in: {ex.Message}", isError: true);
        }
    }

    private void RegisterLink_Click(object sender, RoutedEventArgs e)
    {
        HideBanner();

        var registerWindow = new RegisterWindow(_authService)
        {
            Owner = this
        };

        if (registerWindow.ShowDialog() == true && !string.IsNullOrWhiteSpace(registerWindow.RegisteredUsername))
        {
            UsernameTextBox.Text = registerWindow.RegisteredUsername;
            PasswordBox.Clear();
            PasswordBox.Focus();
            ShowBanner("Account created successfully. Please sign in.", isError: false);
        }
    }

    private void ShowBanner(string message, bool isError)
    {
        StatusText.Text = message;
        if (isError)
        {
            StatusBanner.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF2F2"));
            StatusBanner.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FECACA"));
            StatusText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B91C1C"));
        }
        else
        {
            StatusBanner.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0FDF4"));
            StatusBanner.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BBF7D0"));
            StatusText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D"));
        }

        StatusBanner.Visibility = Visibility.Visible;
    }

    private void HideBanner()
    {
        StatusBanner.Visibility = Visibility.Collapsed;
        StatusText.Text = string.Empty;
    }
}
