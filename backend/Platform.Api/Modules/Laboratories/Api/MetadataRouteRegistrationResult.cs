namespace Platform.Api.Modules.Laboratories.Api;

public sealed record MetadataRouteRegistrationResult(
    IEndpointRouteBuilder? Endpoints,
    string? Error)
{
    public bool IsSuccess => Endpoints is not null && Error is null;
}
