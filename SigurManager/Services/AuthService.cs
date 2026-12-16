using SigurManager.Models.Authorization;

namespace SigurManager.Services
{
    public class AuthService
    {
        private const string AuthenticationEndpoint = "/api/v1/users/auth";
        private readonly ApiService _apiService;

        public AuthService(ApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<AuthResponse> AuthenticateAsync(AuthRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            AuthResponse? response = await _apiService.PostAsync<AuthResponse>(
                AuthenticationEndpoint,
                request,
                includeAuthorization: false);

            if (string.IsNullOrWhiteSpace(response?.Token))
            {
                throw new InvalidOperationException(
                    "The authentication response did not contain an access token.");
            }

            _apiService.SetAuthorizationHeader(response.Token);
            return response;
        }
    }
}


