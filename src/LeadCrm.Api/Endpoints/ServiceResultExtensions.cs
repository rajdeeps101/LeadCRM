using LeadCrm.Services.Results;

namespace LeadCrm.Api.Endpoints;

/// <summary>Turns a service result into the matching HTTP response.</summary>
internal static class ServiceResultExtensions
{
    public static IResult ToHttpResult<T>(this ServiceResult<T> result, Func<T, string>? createdLocation = null) =>
        result.Status switch
        {
            ServiceResultStatus.Ok => Results.Ok(result.Value),
            ServiceResultStatus.Created => Results.Created(createdLocation?.Invoke(result.Value!), result.Value),
            ServiceResultStatus.NotFound => Results.NotFound(),
            ServiceResultStatus.Invalid => Results.ValidationProblem(
                result.Errors.ToDictionary(error => error.Key, error => error.Value)),
            ServiceResultStatus.Unavailable => Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: result.Title,
                detail: result.Detail),
            _ => throw new InvalidOperationException($"Unhandled service result status '{result.Status}'.")
        };
}
