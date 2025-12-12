using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Maui.Devices;

namespace Pokemon_MAUI.Services
{
    public class AuthService
    {
        private readonly HttpClient _httpClient;
        private string _jwtToken = string.Empty;
        public string UserRole { get; private set; } = "User";

        // Base URL handled here. 
#if ANDROID
        private readonly string _baseUrl = "http://10.0.2.2:5184/api/";
#else
        private readonly string _baseUrl = "http://localhost:5184/api/";
#endif

        public AuthService()
        {
            var handler = new HttpClientHandler();
            // Bypass SSL for dev
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
            _httpClient = new HttpClient(handler) { BaseAddress = new Uri(_baseUrl) };
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            var loginModel = new { Username = username, Password = password };
            var content = new StringContent(JsonConvert.SerializeObject(loginModel), Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync("auth/login", content);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    dynamic result = JsonConvert.DeserializeObject(json)!;
                    
                    _jwtToken = result.token;
                    string role = result.role;
                    UserRole = role ?? "User"; // Capture role
                    
                    // Set default header for future requests if we shared this client, 
                    // but we will expose a method to get a client with headers.
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Login Error: {ex.Message}");
            }
            return false;
        }

        public async Task<(bool Success, string Message)> RegisterAsync(string username, string password, string role = "User")
        {
            var registerModel = new { Username = username, Password = password, Role = role };
            var content = new StringContent(JsonConvert.SerializeObject(registerModel), Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync("auth/register", content);
                string message = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, message);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Register Error: {ex.Message}");
                return (false, "Error de conexión o servidor.");
            }
        }

        public HttpClient GetAuthenticatedClient()
        {
            var client = new HttpClient(new HttpClientHandler 
            { 
                ServerCertificateCustomValidationCallback = (m, c, ch, e) => true 
            });
            client.BaseAddress = new Uri(_baseUrl);
            
            if (!string.IsNullOrEmpty(_jwtToken))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            }
            return client;
        }

        public async Task<(bool Success, string Message)> SetPersistenceAsync(bool useDatabase, FileResult? file = null)
        {
            try
            {
                var client = GetAuthenticatedClient();
                using var content = new MultipartFormDataContent();
                
                content.Add(new StringContent(useDatabase.ToString()), "UseDatabase");

                if (file != null)
                {
                    var stream = await file.OpenReadAsync();
                    var fileContent = new StreamContent(stream);
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                    content.Add(fileContent, "File", file.FileName);
                }

                var response = await client.PostAsync("config/persistence", content);
                string message = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, message);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Persistence Error: {ex.Message}");
                return (false, ex.Message);
            }
        }

        public bool IsAdmin => UserRole == "Admin";
    }
}
