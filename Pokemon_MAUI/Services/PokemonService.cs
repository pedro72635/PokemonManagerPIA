using Newtonsoft.Json;
using Pokemon_Core.Entities;
using System.Text;
using System.Net.Http;
using System.Net.Http.Headers;
using Microsoft.Maui.Storage;

namespace Pokemon_MAUI.Services
{
    public class ServerMcpResult
    {
        public string TextResponse { get; set; } = string.Empty;
        public List<Pokemon>? Data { get; set; }
        public string Source { get; set; } = "Server";
    }

    public class ChatMessageDto
    {
        public string Role { get; set; }
        public string Content { get; set; }
    }

    public class PokemonService
    {
        private readonly AuthService _authService;

        public PokemonService(AuthService authService)
        {
            _authService = authService;
        }

        public async Task<List<Pokemon>> GetAllAsync(int page = 1, int pageSize = 20)
        {
            var client = _authService.GetAuthenticatedClient();
            try 
            {
                var response = await client.GetAsync($"data?page={page}&pageSize={pageSize}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<Pokemon>>(json) ?? new List<Pokemon>();
                }
            }
            catch { }
            return new List<Pokemon>();
        }

        // Overload for search
        public async Task<List<Pokemon>> SearchAsync(string term)
        {
            var client = _authService.GetAuthenticatedClient();
            try 
            {
                var response = await client.GetAsync($"data?search={term}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<Pokemon>>(json) ?? new List<Pokemon>();
                }
            }
            catch { }
            return new List<Pokemon>();
        }

        public async Task<Pokemon?> GetByIdAsync(int id)
        {
            var client = _authService.GetAuthenticatedClient();
            try
            {
                var response = await client.GetAsync($"data/{id}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<Pokemon>(json);
                }
            }
            catch { }
            return null;
        }

        public async Task<bool> CreateAsync(Pokemon pokemon)
        {
            var client = _authService.GetAuthenticatedClient();
            var content = new StringContent(JsonConvert.SerializeObject(pokemon), Encoding.UTF8, "application/json");
            var response = await client.PostAsync("data", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateAsync(Pokemon pokemon)
        {
            var client = _authService.GetAuthenticatedClient();
            var content = new StringContent(JsonConvert.SerializeObject(pokemon), Encoding.UTF8, "application/json");
            var response = await client.PutAsync($"data/{pokemon.Id}", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var client = _authService.GetAuthenticatedClient();
            var response = await client.DeleteAsync($"data/{id}");
            return response.IsSuccessStatusCode;
        }
        public async Task<string> UploadCsvAsync(FileResult file)
        {
            var client = _authService.GetAuthenticatedClient();
            using var stream = await file.OpenReadAsync();
            using var content = new MultipartFormDataContent();
            using var fileContent = new StreamContent(stream);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/csv");
            
            content.Add(fileContent, "file", file.FileName);

            var response = await client.PostAsync("data/upload", content);
            if (response.IsSuccessStatusCode)
            {
                 var json = await response.Content.ReadAsStringAsync();
                 // Expecting { "message": "Imported X lines", ... }
                 return json; // Or just return Success Message
            }
            return string.Empty;
        }

        public async Task<ServerMcpResult?> SendMessageToAiAsync(string message, List<ChatMessageDto> history)
        {
            var client = _authService.GetAuthenticatedClient();
             var payload = new 
            { 
                Query = message,
                History = history 
            };
            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

            try
            {
                // Important: Server needs time to think
                client.Timeout = TimeSpan.FromSeconds(45); 
                
                var response = await client.PostAsync("mcp/query", content);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<ServerMcpResult>(json);
                }
            }
            catch (Exception ex)
            {
                return new ServerMcpResult { TextResponse = $"Error de Conexión: {ex.Message}" };
            }
            return new ServerMcpResult { TextResponse = "Error desconocido del servidor." };
        }
    }
}
