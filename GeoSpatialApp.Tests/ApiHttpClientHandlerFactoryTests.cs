using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using GeoSpatialApp.Core.Services;

namespace GeoSpatialApp.Tests;

public sealed class ApiHttpClientHandlerFactoryTests
{
#if DEBUG
    [Theory]
    [InlineData("https://10.0.2.2:7288")]
    [InlineData("https://localhost:7288")]
    [InlineData("https://127.0.0.1:7288")]
    [InlineData("https://[::1]:7288")]
    public void DebugAcceptsCertificateErrorsOnlyForTheLocalDevelopmentEndpoint(string url)
    {
        using var certificate = CreateCertificate();

        Assert.True(Validate(url, certificate,
            SslPolicyErrors.RemoteCertificateChainErrors | SslPolicyErrors.RemoteCertificateNameMismatch));
    }

    [Theory]
    [InlineData("https://example.com:7288")]
    [InlineData("https://10.0.2.20:7288")]
    [InlineData("https://10.0.2.2")]
    [InlineData("https://localhost:7443")]
    [InlineData("http://10.0.2.2:7288")]
    public void DebugRejectsCertificateErrorsForOtherHostsPortsAndSchemes(string url)
    {
        using var certificate = CreateCertificate();

        Assert.False(Validate(url, certificate, SslPolicyErrors.RemoteCertificateChainErrors));
    }

    [Fact]
    public void DebugPreservesNormalValidationForTrustedRemoteServers()
    {
        using var certificate = CreateCertificate();

        Assert.True(Validate("https://example.com", certificate, SslPolicyErrors.None));
    }

    [Fact]
    public void DebugRejectsMissingServerCertificates()
    {
        Assert.False(Validate("https://10.0.2.2:7288", null, SslPolicyErrors.RemoteCertificateNotAvailable));
    }

    private static bool Validate(string url, X509Certificate2? certificate, SslPolicyErrors errors)
    {
        using var handler = ApiHttpClientHandlerFactory.Create();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var callback = handler.ServerCertificateCustomValidationCallback
            ?? throw new InvalidOperationException("The Debug certificate policy was not configured.");
        return callback(request, certificate, null, errors);
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=Development test", key, HashAlgorithmName.SHA256);
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }
#else
    [Fact]
    public void ReleaseUsesUnmodifiedPlatformCertificateValidation()
    {
        using var handler = ApiHttpClientHandlerFactory.Create();

        Assert.Null(handler.ServerCertificateCustomValidationCallback);
    }
#endif
}
