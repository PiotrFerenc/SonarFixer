using Refit;

namespace SonarFixer.Infrastructure.Sonar;

public interface ISonarQubeApi
{
    [Get("/api/issues/search")]
    Task<SonarIssuesSearchResponse> SearchIssuesAsync(
        [Query] string componentKeys,
        [Query] string types,
        [Query] int ps,
        CancellationToken ct = default);
}
