namespace InfiniteLoop.Api.Infrastructure;

/// <summary>
/// One implementation per application module. Each module maps its own <c>MapGroup</c> under the shared <c>/api/v1</c> group.
/// </summary>
public interface IApiModule
{
    void MapEndpoints(RouteGroupBuilder v1);
}
