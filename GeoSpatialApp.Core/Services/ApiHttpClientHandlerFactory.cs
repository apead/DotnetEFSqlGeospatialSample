using System.Net.Security;

namespace GeoSpatialApp.Core.Services;

public static class ApiHttpClientHandlerFactory
{
    public static HttpClientHandler Create()
    {
        var handler = new HttpClientHandler();

#if DEBUG
        handler.ServerCertificateCustomValidationCallback = (request, certificate, _, errors) =>
        {
            if (errors == SslPolicyErrors.None)
            {
                return true;
            }

            var uri = request.RequestUri;
            return certificate is not null
                && (errors & SslPolicyErrors.RemoteCertificateNotAvailable) == 0
                && uri is not null
                && uri.Scheme == Uri.UriSchemeHttps
                && uri.Port == 7288
                && (uri.IsLoopback || uri.Host == "10.0.2.2");
        };
#endif

        return handler;
    }
}
