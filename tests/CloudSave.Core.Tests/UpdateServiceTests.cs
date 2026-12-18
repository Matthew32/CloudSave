using CloudSave.Core.Services;
using Xunit;

namespace CloudSave.Core.Tests;

public sealed class UpdateServiceTests
{
    [Theory]
    [InlineData("0.1.5", "0.1.4", true)]
    [InlineData("0.2.0", "0.1.9", true)]
    [InlineData("1.0.0", "0.9.9", true)]
    [InlineData("0.1.10", "0.1.9", true)]        // por números, no por texto
    [InlineData("0.2.0", "0.2.0-dev.7", true)]   // la definitiva sustituye a la de desarrollo
    [InlineData("0.1.4", "0.1.4", false)]
    [InlineData("0.1.3", "0.1.4", false)]
    [InlineData("0.1.4", "0.2.0-dev.7", false)]  // compilación de desarrollo más nueva
    [InlineData("0.2.0-beta", "0.1.4", true)]
    [InlineData("basura", "0.1.4", false)]
    [InlineData("0.1", "0.0.9", false)]          // formato distinto de 1.2.3: no se avisa
    public void IsNewer(string latest, string current, bool expected) =>
        Assert.Equal(expected, UpdateService.IsNewer(latest, current));
}

public sealed class SessionRejectedTests
{
    [Fact]
    public void RecognisesRejectedSessions()
    {
        var revoked = new Google.Apis.Auth.OAuth2.Responses.TokenResponseException(
            new Google.Apis.Auth.OAuth2.Responses.TokenErrorResponse { Error = "invalid_grant" });
        Assert.True(GoogleDriveService.IsSessionRejected(revoked));
        Assert.True(GoogleDriveService.IsSessionRejected(new HttpRequestException("x", revoked)));
        Assert.True(GoogleDriveService.IsSessionRejected(new SessionExpiredException("caducada")));
    }

    [Fact]
    public void NetworkErrorsAreNotARejectedSession()
    {
        Assert.False(GoogleDriveService.IsSessionRejected(new HttpRequestException("sin conexión")));
        Assert.False(GoogleDriveService.IsSessionRejected(new TaskCanceledException()));
        Assert.False(GoogleDriveService.IsSessionRejected(new CloudSaveException("otro error")));
        var serverError = new Google.Apis.Auth.OAuth2.Responses.TokenResponseException(
            new Google.Apis.Auth.OAuth2.Responses.TokenErrorResponse { Error = "temporarily_unavailable" });
        Assert.False(GoogleDriveService.IsSessionRejected(serverError));
    }
}
