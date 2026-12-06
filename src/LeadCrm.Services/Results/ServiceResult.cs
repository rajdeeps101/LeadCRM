namespace LeadCrm.Services.Results;

/// <summary>What happened in a service call. The API turns each status into an HTTP response.</summary>
public enum ServiceResultStatus
{
    Ok,
    Created,
    NotFound,
    Invalid,
    Unavailable
}

/// <summary>
/// A typed result instead of an exception for expected outcomes (not found, bad input).
/// Services stay free of HTTP; the API decides the status code.
/// </summary>
public sealed class ServiceResult<T>
{
    private ServiceResult(
        ServiceResultStatus status,
        T? value = default,
        IReadOnlyDictionary<string, string[]>? errors = null,
        string? title = null,
        string? detail = null)
    {
        Status = status;
        Value = value;
        Errors = errors ?? new Dictionary<string, string[]>();
        Title = title;
        Detail = detail;
    }

    public ServiceResultStatus Status { get; }
    public T? Value { get; }
    public IReadOnlyDictionary<string, string[]> Errors { get; }
    public string? Title { get; }
    public string? Detail { get; }

    public static ServiceResult<T> Ok(T value) => new(ServiceResultStatus.Ok, value);
    public static ServiceResult<T> Created(T value) => new(ServiceResultStatus.Created, value);
    public static ServiceResult<T> NotFound() => new(ServiceResultStatus.NotFound);

    public static ServiceResult<T> Invalid(string field, string message) =>
        Invalid(new Dictionary<string, string[]> { [field] = [message] });

    public static ServiceResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(ServiceResultStatus.Invalid, errors: errors);

    public static ServiceResult<T> Unavailable(string title, string detail) =>
        new(ServiceResultStatus.Unavailable, title: title, detail: detail);
}
