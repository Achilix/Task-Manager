namespace TaskManager.Services;

/// <summary>
/// Represents the outcome of a service operation with a user-facing message.
/// </summary>
public sealed record ServiceResult(bool Success, string Message = "");

/// <summary>
/// Represents the outcome of a service operation returning a payload.
/// </summary>
public sealed record ServiceResult<T>(bool Success, T? Data, string Message = "");
