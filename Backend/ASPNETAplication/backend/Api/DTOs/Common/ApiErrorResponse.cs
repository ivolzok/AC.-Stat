namespace Backend.Api.DTOs.Common;

internal sealed record ApiErrorResponse(
    string Title,
    int Status,
    Dictionary<string, string[]> Errors);
