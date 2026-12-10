using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SigurManager.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly AuthTokenProvider _authTokenProvider;

        public ApiService(HttpClient httpClient, AuthTokenProvider authTokenProvider)
        {
            _httpClient = httpClient;
            _authTokenProvider = authTokenProvider;
        }

        public async Task<T?> HandleResponsesAsync<T>(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                string errorMessage = await response.Content.ReadAsStringAsync();

                string message = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.BadRequest => $"Bad request: {errorMessage}",
                    System.Net.HttpStatusCode.Unauthorized => "Unauthorized: authentication required or token is invalid.",
                    System.Net.HttpStatusCode.Forbidden => "Forbidden access.",
                    System.Net.HttpStatusCode.NotFound => "Resource not found.",
                    System.Net.HttpStatusCode.InternalServerError => $"Internal server error: {errorMessage}",
                    _ => $"Unexpected error: {response.StatusCode} - {errorMessage}"
                };

                throw new HttpRequestException(
                    $"{message}\n Additional information: {errorMessage}",
                    null,
                    response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<T>();
        }

        public async Task<T?> GetAsync<T>(string endpoint)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            return await SendAsync<T>(request);
        }

        public async Task<T?> PostAsync<T>(string endpoint, object data, bool includeAuthorization = true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(data)
            };

            return await SendAsync<T>(request, includeAuthorization);
        }

        public void SetAuthorizationHeader(string token)
        {
            _authTokenProvider.SetAccessToken(token);
        }

        private async Task<T?> SendAsync<T>(HttpRequestMessage request, bool includeAuthorization = true)
        {
            string? accessToken = _authTokenProvider.AccessToken;
            if (includeAuthorization && !string.IsNullOrWhiteSpace(accessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            return await HandleResponsesAsync<T>(response);
        }
    }
}
