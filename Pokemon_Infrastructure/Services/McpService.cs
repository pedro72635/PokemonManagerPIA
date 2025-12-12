using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Pokemon_Infrastructure.Services
{
    public class McpResult
    {
        public string TextResponse { get; set; } = string.Empty;
        public List<Pokemon>? Data { get; set; }
        public string Source { get; set; } = "Server-Side AI";
    }

    public class ChatMessageDto
    {
        public string Role { get; set; } = "user";
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// Servicio central del Protocolo de Comunicación Manual (MCP).
    /// - CUMPLE REQUISITO: Router Inteligente Híbrido.
    /// - Combina reglas manuales deterministas (regex) para velocidad y precisión.
    /// - Utiliza IA (LLM Local) para consultas complejas de lenguaje natural.
    /// - Implementa filtros avanzados y seguridad de roles (Admin/User).
    /// </summary>
    public class McpService
    {
        private readonly IRepository<Pokemon> _repository;

        public McpService(IRepository<Pokemon> repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Procesa cualquier consulta de texto del usuario.
        /// 1. Intenta resolver con Reglas Manuales (Router Rápido).
        /// 2. Si es complejo, delega al LLM (Inteligencia Artificial).
        /// </summary>
        public async Task<McpResult> ProcessQueryAsync(string query, List<ChatMessageDto> history, string userRole = "user")
        {
            // 0. Router Manual: Ejecuta primero para respuestas instantáneas
            var manualResult = await ExecuteManualRulesAsync(query);
            if (manualResult != null) return manualResult;

            // 1. Construcción del Prompt del Sistema para el LLM
            // Define herramientas (SEARCH, FILTER, etc.) y reglas de seguridad.
            string systemPrompt = $@"
INSTRUCCIONES DEL SISTEMA:
Rol del Usuario Actual: {userRole.ToUpper()} (ADMIN/USER).
- ADMIN: Autorización Total. Puede ELIMINAR/MODIFICAR (DELETE/UPDATE).
- USER: Solo Lectura. No puede ELIMINAR ni MODIFICAR.

OBJETIVO: Traducir la petición del usuario a JSON.
FORMATO RESPUESTA: SOLO JSON. NO respondas con texto plano.

ACCIONES:
- SEARCH: {{ ""action"": ""search"", ""term"": ""..."" }} (Para buscar ID o Nombre específico)
- GET_ALL: {{ ""action"": ""get_all"" }}
- FILTER: {{ ""action"": ""filter"", ""type"": ""..."", ""sortBy"": ""..."", ""sortOrder"": ""desc"", ""limit"": 5 }}
  * Usa FILTER para: ""pokemon de fuego"", ""pokemon con mas ataque"", ""top 3 velocidad"".
  * Campos sortBy válidos: total, hp, attack, defense, spatk, spdef, speed, id.
- CHAT: {{ ""action"": ""chat"", ""message"": ""..."" }}
- DELETE: {{ ""action"": ""delete"", ""id"": 123 }} (Requiere confirmación explícita)
- UPDATE: {{ ""action"": ""update"", ""id"": 123, ""changes"": {{ ""Name"": ""..."" }} }} (Requiere confirmación interactiva)

REGLAS:
1. SI el Rol es USER y pide Modificar/Eliminar -> RECHAZA usando acción CHAT (Di que necesita ser Admin).
2. SI el Rol es ADMIN -> PROCEDE.
   - Para DELETE: Si dice ""Eliminar ID X"", responde: {{ ""action"": ""chat"", ""message"": ""¿Estás seguro de que deseas eliminar el ID X? (Si/No)"" }}
   - Si dice ""Si"", responde: {{ ""action"": ""delete"", ""id"": X }}
   - Para UPDATE: Pregunta campo por campo.

Ejemplos:
- (Admin) 'Eliminar ID 5' -> {{ ""action"": ""chat"", ""message"": ""¿Confirmas eliminar el ID 5?"" }}
- (Admin) 'Si' -> {{ ""action"": ""delete"", ""id"": 5 }}
- (User) 'Eliminar ID 5' -> {{ ""action"": ""chat"", ""message"": ""Permiso Denegado. Necesitas ser Administrador."" }}
- 'Busca ID 1' -> {{ ""action"": ""search"", ""term"": ""1"" }}
";

            // 2. Llamada al LLM
            var jsonResponse = await CallLlmAsync(query, systemPrompt, history);

            // 3. Parseo y Ejecución Robusta
            try
            {
                // Extracción segura de JSON (Manejo de alucinaciones de texto extra)
                int firstBrace = jsonResponse.IndexOf('{');
                if (firstBrace >= 0)
                {
                    int balance = 0;
                    int lastBrace = -1;
                    for (int i = firstBrace; i < jsonResponse.Length; i++)
                    {
                        if (jsonResponse[i] == '{') balance++;
                        else if (jsonResponse[i] == '}') 
                        {
                            balance--;
                            if (balance == 0)
                            {
                                lastBrace = i;
                                break;
                            }
                        }
                    }
                    
                    if (lastBrace > firstBrace)
                    {
                        jsonResponse = jsonResponse.Substring(firstBrace, lastBrace - firstBrace + 1);
                    }
                }
                else
                {
                     jsonResponse = jsonResponse.Replace("```json", "").Replace("```", "").Trim();
                }

                // Uso de JObject en lugar de dynamic para seguridad de tipos y compilación
                JObject action;
                try
                {
                    action = JObject.Parse(jsonResponse);
                }
                catch
                {
                    // Fallback: Si no es JSON válido, devolver como texto plano
                    return new McpResult 
                    { 
                        TextResponse = jsonResponse, 
                        Source = "Server AI (Fallback)" 
                    };
                }

                string act = (string?)action["action"] ?? "unknown";

                if (act == "get_all")
                {
                    var data = await _repository.GetAllAsync();
                    // Limitar a 100 para evitar sobrecarga
                    return new McpResult 
                    { 
                        TextResponse = "Aquí tienes los primeros 100 Pokémon:", 
                        Data = data.Take(100).ToList(),
                        Source = "Server AI (Get All)"
                    };
                }
                else if (act == "search")
                {
                    // Robustez: Buscar 'term', 'name' o 'id'
                    string term = (string?)action["term"] ?? (string?)action["name"] ?? action["id"]?.ToString() ?? "";
                    if (string.IsNullOrEmpty(term)) return new McpResult { TextResponse = "Lo siento, no entendí qué buscar.", Source = "Server AI (Error)" };
                    
                    var all = await _repository.GetAllAsync();
                    var termLower = term.ToLower().Trim();
                    
                    IEnumerable<Pokemon> results;

                    // Lógica Especializada (ID vs Leyenda vs Nombre/Tipo)
                    if (int.TryParse(term, out int id))
                    {
                        var p = await _repository.GetByIdAsync(id);
                        results = p != null ? new List<Pokemon> { p } : new List<Pokemon>();
                    }
                    else if (termLower.Contains("legend"))
                    {
                        results = all.Where(p => p.Legendary);
                    }
                    else
                    {
                         results = all.Where(p => 
                            p.Name.ToLower().Contains(termLower) || 
                            p.Type1.ToLower() == termLower || 
                            p.Type2.ToLower() == termLower
                         );
                    }

                    return new McpResult 
                    { 
                        TextResponse = $"He encontrado {results.Count()} resultados para '{term}':", 
                        Data = results.ToList(),
                        Source = "Server AI (Search)"
                    };
                }
                else if (act == "delete")
                {
                    // Seguridad: Solo Admin
                    if (userRole?.Trim().ToLower() != "admin") return new McpResult { TextResponse = "⛔ Permiso Denegado: Solo los administradores pueden eliminar Pokemon.", Source = "Server Security" };

                    int id = (int?)action["id"] ?? -1;
                    if (id == -1) return new McpResult { TextResponse = "Error: Falta el ID.", Source = "Server AI" };

                    var exists = await _repository.GetByIdAsync(id);
                    if (exists == null) return new McpResult { TextResponse = $"Error: ID {id} no encontrado.", Source = "Server AI" };

                    await _repository.DeleteAsync(id);
                    return new McpResult { TextResponse = $"Pokemon ID {id} ({exists.Name}) eliminado correctamente.", Source = "Server AI (Delete)" };
                }
                else if (act == "update")
                {
                    // Seguridad: Solo Admin
                    if (userRole?.Trim().ToLower() != "admin") return new McpResult { TextResponse = "⛔ Permiso Denegado: Solo los administradores pueden modificar datos.", Source = "Server Security" };
                    if (action["id"] == null) return new McpResult { TextResponse = "Error: Falta el ID.", Source = "Server AI" };

                    int id = (int)action["id"]!;
                    var p = await _repository.GetByIdAsync(id);
                    if (p == null) return new McpResult { TextResponse = $"Error: ID {id} no encontrado.", Source = "Server AI" };

                    // Aplicar cambios dinámicos
                    var changes = action["changes"] as JObject;
                    if (changes != null)
                    {
                        if (changes["Name"] != null) p.Name = (string?)changes["Name"] ?? p.Name;
                        if (changes["Type1"] != null) p.Type1 = (string?)changes["Type1"] ?? p.Type1;
                        if (changes["Type2"] != null) p.Type2 = (string?)changes["Type2"] ?? p.Type2;
                        if (changes["Total"] != null) p.Total = (int?)changes["Total"] ?? p.Total;
                        // Add more fields if needed
                    }

                    await _repository.UpdateAsync(p);
                    return new McpResult { TextResponse = $"Pokemon ID {id} actualizado correctamente.", Data = new List<Pokemon> { p }, Source = "Server AI (Update)" };
                }
                else if (act == "chat")
                {
                    return new McpResult { TextResponse = (string?)action["message"] ?? "", Source = "Server AI (Chat)" };
                }
                else if (act == "filter")
                {
                    // ----------------------------------------------------
                    // lógica de Filtrado Avanzado (Complex Queries)
                    // Soporte: Tipos Múltiples (AND), Ordenamiento, Límites
                    // ----------------------------------------------------
                    var data = await _repository.GetAllAsync();
                    IEnumerable<Pokemon> queryData = data;

                    // 1. Filtrado por Tipos (Robusto: String o Array)
                    var typesToFilter = new List<string>();

                    // Recolectar de varios campos posibles (Alucinaciones LLM)
                    var t1 = action["type"];
                    if (t1 != null)
                    {
                        if (t1 is JArray arr) foreach (var item in arr) typesToFilter.Add(item.ToString());
                        else typesToFilter.Add(t1.ToString());
                    }

                    var t2 = action["types"];
                    if (t2 != null)
                    {
                        if (t2 is JArray arr) foreach (var item in arr) typesToFilter.Add(item.ToString());
                        else typesToFilter.Add(t2.ToString());
                    }

                    var t3 = action["secondaryType"];
                    if (t3 != null)
                    {
                        if (t3 is JArray arr) foreach (var item in arr) typesToFilter.Add(item.ToString());
                        else typesToFilter.Add(t3.ToString());
                    }

                    if (typesToFilter.Any())
                    {
                        // Mapeo Español -> Inglés (Requisito de Idioma)
                        var typeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            { "fuego", "Fire" }, { "agua", "Water" }, { "planta", "Grass" }, { "hierba", "Grass" },
                            { "electrico", "Electric" }, { "eléctrico", "Electric" }, { "hielo", "Ice" },
                            { "lucha", "Fighting" }, { "veneno", "Poison" }, { "tierra", "Ground" },
                            { "volador", "Flying" }, { "psiquico", "Psychic" }, { "psíquico", "Psychic" },
                            { "bicho", "Bug" }, { "roca", "Rock" }, { "fantasma", "Ghost" },
                            { "dragon", "Dragon" }, { "dragón", "Dragon" }, { "acero", "Steel" },
                            { "hada", "Fairy" }, { "normal", "Normal" }, { "siniestro", "Dark" }
                        };

                        var translatedTypes = typesToFilter
                            .Select(t => t.Trim().ToLower())
                            .Where(t => t != "pokemon") // Ignorar palabra genérica
                            .Select(t => typeMap.ContainsKey(t) ? typeMap[t] : (typeMap.ContainsKey(t.Replace("tipo ", "")) ? typeMap[t.Replace("tipo ", "")] : t))
                            .Select(t => t.ToLower())
                            .Distinct()
                            .ToList();

                        if (translatedTypes.Any())
                        {
                            // Lógica AND: Debe tener TODOS los tipos solicitados
                            queryData = queryData.Where(p => 
                                translatedTypes.All(requiredType => 
                                    p.Type1.ToLower().Contains(requiredType) || 
                                    (p.Type2 != null && p.Type2.ToLower().Contains(requiredType))
                                )
                            );
                        }
                    }

                    // 2. Ordenamiento
                    string sortBy = (string?)action["sortBy"] ?? "";
                    string sortOrder = (string?)action["sortOrder"] ?? "desc";
                    
                    if (!string.IsNullOrEmpty(sortBy))
                    {
                         sortBy = sortBy.ToLower().Trim();
                         Func<Pokemon, int> keySelector = p => 0;
                         
                         // Mapeo de campos Español/Inglés
                         switch(sortBy)
                         {
                             case "total": keySelector = p => p.Total; break;
                             case "hp": case "vida": case "salud": case "ps": keySelector = p => p.HP; break;
                             case "attack": case "ataque": case "atk": case "fuerza": keySelector = p => p.Attack; break;
                             case "defense": case "defensa": case "def": keySelector = p => p.Defense; break;
                             case "spatk": case "sp_atk": case "sp.atk": case "ataque especial": case "especial": keySelector = p => p.SpAtk; break;
                             case "spdef": case "sp_def": case "sp.def": case "defensa especial": keySelector = p => p.SpDef; break;
                             case "speed": case "velocidad": case "vel": case "rapidez": keySelector = p => p.Speed; break;
                             case "generation": case "generacion": case "generación": keySelector = p => p.Generation; break;
                             case "id": case "numero": case "número": keySelector = p => p.Id; break;
                             default: keySelector = p => p.Total; break; 
                         }

                         if (sortOrder.ToLower() == "asc")
                             queryData = queryData.OrderBy(keySelector);
                         else
                             queryData = queryData.OrderByDescending(keySelector);
                    }

                    // 3. Límite
                    int limit = (int?)action["limit"] ?? 5;
                    var results = queryData.Take(limit).ToList();

                    return new McpResult 
                    { 
                        TextResponse = results.Any() 
                            ? $"He encontrado estos {results.Count} Pokemon coincidiendo con tu filtro:" 
                            : $"No encontré ningún Pokemon con esos criterios (Filtros: {string.Join(",", typesToFilter)}, Sort: {sortBy}).", 
                        Data = results, 
                        Source = "Server AI (Filter)" 
                    };
                }
                else
                {
                    return new McpResult { TextResponse = "No he entendido qué quieres hacer. Intenta ser más específico.", Source = "Server AI (Unknown)" };
                }
            }
            catch (Exception)
            {
                // Fallback: Si el LLM devuelve solo texto (no JSON), lo trata como CHAT.
                // Esto soluciona el error "Unexpected character" cuando la IA olvida el formato JSON.
                return new McpResult 
                { 
                    TextResponse = jsonResponse, 
                    Source = "Server AI (Fallback)" 
                };
            }
        }

        private async Task<string> CallLlmAsync(string query, string systemPrompt, List<ChatMessageDto> history)
        {
            using var client = new HttpClient();
            // Important: Use longer timeout for LLM
            client.Timeout = TimeSpan.FromSeconds(30);

            var messages = new List<object>
            {
                new { role = "system", content = systemPrompt }
            };

            // Inject History
            if (history != null)
            {
                foreach (var msg in history)
                {
                    messages.Add(new { role = msg.Role, content = msg.Content });
                }
            }

            // Current user query
            messages.Add(new { role = "user", content = query });

            var requestData = new
            {
                model = "local-model",
                messages = messages,
                temperature = 0.7
            };

            var content = new StringContent(JsonConvert.SerializeObject(requestData), Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync("http://localhost:1234/v1/chat/completions", content);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    dynamic result = JsonConvert.DeserializeObject(json)!;
                    return result.choices[0].message.content;
                }
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
        
        /// <summary>
        /// Router Manual: Reglas deterministas para consultas simples.
        /// Evita el uso innecesario del LLM para búsquedas exactas o comandos conocidos.
        /// </summary>
        private async Task<McpResult?> ExecuteManualRulesAsync(string query)
        {
             string q = query.Trim().ToLower();
             
             // Regla 1: Ayuda
            if (Regex.IsMatch(q, @"^(?:ayuda|help|que puedes hacer|comandos)$"))
            {
                return new McpResult 
                { 
                    TextResponse = "Soy tu Asistente Pokemon. Puedo buscar por ID/Nombre o listar todos. Ejemplos:\n- 'Listar todos'\n- 'Buscar ID 25'\n- 'Buscar Charizard'", 
                    Source = "Manual Router (Rules)" 
                };
            }

            // Regla 2: Listar Todos
            if (Regex.IsMatch(q, @"^(?:list(?:ar|a)|ver|trae|dame)\s*(?:todos|lista|pokemons)$"))
            {
                var data = await _repository.GetAllAsync();
                return new McpResult 
                { 
                    TextResponse = "Aquí tienes los primeros 100 Pokémon (Ruta Manual):", 
                    Data = data.Take(100).ToList(),
                    Source = "Manual Router (Get All)"
                };
            }

            // Regla 3: Búsqueda por ID específica
            var idMatch = Regex.Match(q, @"^(?:busc(?:ar|a)|trae|dame)?\s*(?:el|al)?\s*pokemon\s*(?:con)?\s*(?:id)?\s*(\d+)$");
            if (idMatch.Success)
            {
                if (int.TryParse(idMatch.Groups[1].Value, out int id))
                {
                     var p = await _repository.GetByIdAsync(id);
                     var list = p != null ? new List<Pokemon> { p } : new List<Pokemon>();
                     return new McpResult 
                     { 
                        TextResponse = list.Any() ? $"Encontrado: {p.Name}" : "No encontrado.",
                        Data = list,
                        Source = "Manual Router (Search ID)"
                     };
                }
            }

            // Regla 4: Búsqueda por Nombre (con Heurística de Complejidad)
            var nameMatch = Regex.Match(q, @"^(?:busc(?:ar|a)|trae|dame|encuentra)\s+(?:a\s+)?([a-zA-Z0-9ñÑáéíóúÁÉÍÓÚ\-\s]+)$");
            if (nameMatch.Success)
            {
                 string term = nameMatch.Groups[1].Value.Trim();
                 
                 // Heurística: Si detectamos palabras clave de complejidad (atributos, comparativos),
                 // saltamos el Router Manual y vamos directo al LLM.
                 string[] complexKeywords = new[] { "tipo", "con", "mas", "más", "menos", "mayor", "menor", "ataque", "defensa", "hp", "vida", "velocidad", "generacion", "legendario", "fuerte", "debil" };
                 
                 bool isComplex = complexKeywords.Any(k => term.ToLower().Contains(" " + k + " ") || term.ToLower().StartsWith(k + " ") || term.ToLower().EndsWith(" " + k));
                 
                 // También si la consulta es muy larga (>3 palabras), asumimos complejidad.
                 if (term.Split(' ').Length > 3) isComplex = true;

                 if (!isComplex && term.ToLower() != "todos" && term.ToLower() != "lista")
                 {
                     var all = await _repository.GetAllAsync();
                     var results = all.Where(p => p.Name.ToLower().Contains(term.ToLower())).ToList();
                     
                     return new McpResult 
                     { 
                        TextResponse = results.Any() 
                            ? $"He encontrado {results.Count} resultados para '{term}':" 
                            : $"No encontré ningún Pokemon llamado '{term}'.",
                        Data = results,
                        Source = "Manual Router (Search Name)"
                     };
                 }
            }
            
            return null; // Si no hay coincidencia manual, usar LLM
        }
    }
}
