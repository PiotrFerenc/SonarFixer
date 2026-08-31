using Microsoft.Extensions.Options;
using SonarFixer.Application.Configuration;

namespace SonarFixer.Infrastructure.GitLab;

public sealed class GitLabAuthHandler(IOptions<SonarFixerOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Add("PRIVATE-TOKEN", options.Value.GitLabToken);
        return base.SendAsync(request, cancellationToken);
    }
}
