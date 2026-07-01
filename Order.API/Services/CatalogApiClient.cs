using Order.API.DTOs;
using System.Net.Http.Json;

namespace Order.API.Services
{
    public class CatalogApiClient
    {
        private readonly HttpClient _httpClient;

        public CatalogApiClient(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("CatalogApi");
        }

        public async Task<ProductInfoDto?> GetProductByIdAsync(int productId)
        {
            var response = await _httpClient.GetAsync($"api/products/{productId}");

            if (!response.IsSuccessStatusCode)
                return null;

            var product = await response.Content.ReadFromJsonAsync<ProductInfoDto>();
            return product;
        }

        public async Task<bool> ReduceStockAsync(int productId, int quantity)
        {
            var response = await _httpClient.PatchAsync(
                $"api/products/{productId}/reduce-stock?quantity={quantity}", null);

            return response.IsSuccessStatusCode;
        }
    }
}