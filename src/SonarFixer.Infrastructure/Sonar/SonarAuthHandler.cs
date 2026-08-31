using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using SonarFixer.Application.Configuration;

namespace SonarFixer.Infrastructure.Sonar;

public sealed class SonarAuthHandler(IOptions<SonarFixerOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var bytes = Encoding.ASCII.GetBytes($"{options.Value.SonarToken}:");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes));
        return base.SendAsync(request, cancellationToken);
    }
}
