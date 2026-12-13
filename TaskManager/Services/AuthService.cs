using TaskManager.Data;
using TaskManager.Models;

namespace TaskManager.Services;

/// <summary>
/// Handles user registration, authentication, and session state using BCrypt password hashing.
/// </summary>
public class AuthService
{
    public const int MinimumPasswordLength = 8;
    private const string InvalidCredentialsMessage = "Invalid username or password.";

    private readonly Func<AppDbContext> _contextFactory;

    public User? CurrentUser { get; private set; }

    public AuthService() : this(() => new AppDbContext())
    {
    }

    public AuthService(Func<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    }

    public ServiceResult<User> Register(string? username, string? password, string? confirmPassword)
    {
        string normalizedUsername = (username ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            return new ServiceResult<User>(false, null, "Username is required.");
        }

        if (normalizedUsername.Length > 100)
        {
            return new ServiceResult<User>(false, null, "Username must be 100 characters or fewer.");
        }

        if (string.IsNullOrEmpty(password) || password.Length < MinimumPasswordLength)
        {
            return new ServiceResult<User>(
                false,
                null,
                $"Password must be at least {MinimumPasswordLength} characters long.");
        }

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            return new ServiceResult<User>(false, null, "Passwords do not match.");
        }

        using AppDbContext db = _contextFactory();
        string lowerUsername = normalizedUsername.ToLowerInvariant();

        bool usernameExists = db.Users.Any(u => u.Username.ToLower() == lowerUsername);
        if (usernameExists)
        {
            return new ServiceResult<User>(false, null, "That username is already taken.");
        }

        var user = new User
        {
            Username = normalizedUsername,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        db.SaveChanges();

        return new ServiceResult<User>(true, user, "Account created successfully.");
    }

    public ServiceResult<User> Login(string? username, string? password)
    {
        string normalizedUsername = (username ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(normalizedUsername) || string.IsNullOrEmpty(password))
        {
            return new ServiceResult<User>(false, null, InvalidCredentialsMessage);
        }

        using AppDbContext db = _contextFactory();
        string lowerUsername = normalizedUsername.ToLowerInvariant();

        User? user = db.Users.FirstOrDefault(u => u.Username.ToLower() == lowerUsername);
        if (user is null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            return new ServiceResult<User>(false, null, InvalidCredentialsMessage);
        }

        CurrentUser = user;
        return new ServiceResult<User>(true, user, "Login successful.");
    }

    public void Logout()
    {
        CurrentUser = null;
    }
}
