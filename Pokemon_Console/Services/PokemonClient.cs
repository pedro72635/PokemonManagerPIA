using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Pokemon_Core.Entities;

namespace Pokemon_Console.Services
{
    public class PokemonClient
    {
        private readonly HttpClient _client;
        private string _baseUrl = "http://localhost:5184/api"; 
        private string _jwtToken = string.Empty;
        private string _currentRole = "User";

        public PokemonClient()
        {
            _client = new HttpClient();
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            var loginModel = new { Username = username, Password = password };
            var content = new StringContent(JsonConvert.SerializeObject(loginModel), Encoding.UTF8, "application/json");

            try
            {
                var response = await _client.PostAsync($"{_baseUrl}/auth/login", content);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    dynamic result = JsonConvert.DeserializeObject(json)!;
                    _jwtToken = result.token;
                    _currentRole = result.role ?? "User";
                    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RegisterAsync(string username, string password, string role)
        {
            var model = new { Username = username, Password = password, Role = role };
            var content = new StringContent(JsonConvert.SerializeObject(model), Encoding.UTF8, "application/json");

            try
            {
                var response = await _client.PostAsync($"{_baseUrl}/auth/register", content);
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public bool IsLoggedIn => !string.IsNullOrEmpty(_jwtToken);
        public bool IsAdmin => _currentRole == "Admin";

        public async Task<List<Pokemon>?> GetAllPokemonsAsync(int page = 1, int pageSize = 20)
        {
            try
            {
                var response = await _client.GetAsync($"{_baseUrl}/data?page={page}&pageSize={pageSize}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<Pokemon>>(json);
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<Pokemon?> GetPokemonByIdAsync(int id)
        {
            try 
            {
                var response = await _client.GetAsync($"{_baseUrl}/data/{id}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<Pokemon>(json);
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<(bool Success, string Message)> CreatePokemonAsync(Pokemon pokemon)
        {
            try
            {
                var content = new StringContent(JsonConvert.SerializeObject(pokemon), Encoding.UTF8, "application/json");
                var response = await _client.PostAsync($"{_baseUrl}/data", content);
                
                if (response.IsSuccessStatusCode) return (true, "Pokemon creado.");
                
                if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    return (false, "ACCESO DENEGADO: No tienes permisos de Administrador para crear Pokemon.");
                }

                var error = await response.Content.ReadAsStringAsync();
                return (false, $"Error: {error}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool Success, string Message)> DeletePokemonAsync(int id)
        {
             try
             {
                 var response = await _client.DeleteAsync($"{_baseUrl}/data/{id}");
                 
                 if (response.IsSuccessStatusCode) return (true, "Pokemon eliminado.");

                 if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                 {
                     return (false, "ACCESO DENEGADO: No tienes permisos de Administrador para eliminar Pokemon.");
                 }

                 return (false, "Error al eliminar (quizás el ID no existe).");
             }
             catch (Exception ex)
             {
                 return (false, ex.Message);
             }
        }

        public async Task<(bool Success, string Message)> SetPersistenceAsync(bool useDatabase, string? csvPath = null)
        {
             try
             {
                  using var content = new MultipartFormDataContent();
                  content.Add(new StringContent(useDatabase.ToString()), "UseDatabase");

                  if (!string.IsNullOrEmpty(csvPath))
                  {
                      if (System.IO.File.Exists(csvPath))
                      {
                          var fileStream = System.IO.File.OpenRead(csvPath);
                          var fileContent = new StreamContent(fileStream);
                          fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                          content.Add(fileContent, "File", System.IO.Path.GetFileName(csvPath));
                      }
                      else
                      {
                           content.Add(new StringContent(csvPath), "CsvFilePath");
                      }
                  }

                  var response = await _client.PostAsync($"{_baseUrl}/config/persistence", content);
                  var msg = await response.Content.ReadAsStringAsync();
                  
                  return (response.IsSuccessStatusCode, msg);
             }
             catch (Exception ex)
             {
                 return (false, ex.Message);
             }
        }
    }
}
