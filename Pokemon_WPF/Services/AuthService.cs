using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;
using System.Net.Http;
using System.Threading.Tasks;

namespace Pokemon_WPF.Services
{
    public class AuthService
    {
        private readonly HttpClient _httpClient;
        private string _jwtToken = string.Empty;
        public string UserRole { get; private set; } = "User";

        private readonly string _baseUrl = "http://localhost:5184/api/";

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
                    UserRole = role ?? "User"; 
                    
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
                
                // If BadRequest (400), it's likely "User already exists" or validation error.
                // If OK (200), message is "User registered successfully".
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

        public async Task<(bool Success, string Message)> SetPersistenceAsync(bool useDatabase, string? csvPath = null)
        {
            try
            {
                var client = GetAuthenticatedClient();
                using var content = new MultipartFormDataContent();
                
                content.Add(new StringContent(useDatabase.ToString()), "UseDatabase");

                if (!string.IsNullOrEmpty(csvPath))
                {
                    if (System.IO.File.Exists(csvPath))
                    {
                        // Upload file
                        var fileStream = System.IO.File.OpenRead(csvPath);
                        var fileContent = new StreamContent(fileStream);
                        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                        content.Add(fileContent, "File", System.IO.Path.GetFileName(csvPath));
                    }
                    else
                    {
                         // Treat as server-side path
                         content.Add(new StringContent(csvPath), "CsvFilePath");
                    }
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
