using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace SigurManager.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;

        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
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
            var response = await _httpClient.GetAsync(endpoint);
            return await HandleResponsesAsync<T>(response);
        }

        public async Task<T?> PostAsync<T>(string endpoint, object data)
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, data);
            return await HandleResponsesAsync<T>(response);
        }

        public void SetAuthorizationHeader(string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }
    }
}
