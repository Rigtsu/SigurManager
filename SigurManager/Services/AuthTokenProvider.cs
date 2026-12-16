
namespace SigurManager.Services
{
    public sealed class AuthTokenProvider
    {
        public string? AccessToken { get; private set; }

        public void SetAccessToken(string token)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(token);
            AccessToken = token;
        }

        public void ClearAccessToken()
        {
            AccessToken = null;
        }
    }
}
