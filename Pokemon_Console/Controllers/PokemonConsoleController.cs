using Pokemon_Core.Entities;
using Pokemon_Console.Services;
using System.Linq;

namespace Pokemon_Console.Controllers
{
    public class PokemonConsoleController
    {
        private readonly PokemonClient _client;

        public PokemonConsoleController(PokemonClient client)
        {
            _client = client;
        }

        private string GetValidOption(string prompt, string[] validOptions)
        {
            while (true)
            {
                Console.Write(prompt);
                var input = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(input) && validOptions.Contains(input)) 
                    return input;
                
                Console.WriteLine($"Opción inválida. Por favor elija: {string.Join(", ", validOptions)}");
            }
        }

        public async Task AuthFlowAsync()
        {
            Console.WriteLine("\n=== BIENVENIDO ===");
            Console.WriteLine("1. Iniciar Sesión");
            Console.WriteLine("2. Registrarse");
            
            var choice = GetValidOption("Opción: ", new[] { "1", "2" });
            
            if (choice == "2")
            {
                await RegisterFlowAsync();
            }
            else
            {
                await PerformLoginAsync();
            }
        }

        private async Task PerformLoginAsync()
        {
            Console.Write("Usuario: ");
            var username = Console.ReadLine();
            Console.Write("Contraseña: ");
            var password = Console.ReadLine();

            if (await _client.LoginAsync(username!, password!))
            {
                Console.WriteLine("Login exitoso!");
            }
            else
            {
                Console.WriteLine("Login fallido. Intente nuevamente.");
            }
        }

        private async Task RegisterFlowAsync()
        {
            Console.WriteLine("\n--- REGISTRO ---");
            Console.Write("Nuevo Usuario: ");
            var username = Console.ReadLine();
            Console.Write("Nueva Contraseña: ");
            var password = Console.ReadLine();
            
            Console.WriteLine("Rol:");
            Console.WriteLine("1. Usuario (Lectura)");
            Console.WriteLine("2. Administrador (Control Total)");
            
            var roleChoice = GetValidOption("Seleccione: ", new[] { "1", "2" });
            
            string role = roleChoice == "2" ? "Admin" : "User";
            
            if (await _client.RegisterAsync(username!, password!, role))
            {
                Console.WriteLine("¡Registro exitoso! Ahora por favor inicie sesión.");
            }
            else
            {
                Console.WriteLine("Error en el registro (quizás el usuario ya existe).");
            }
        }

        public bool IsLoggedIn => _client.IsLoggedIn;
        public bool IsAdmin => _client.IsAdmin;

        public async Task ShowAllPokemonsAsync()
        {
            int page = 1;
            int pageSize = 20;
            bool keepBrowsing = true;

            while (keepBrowsing)
            {
                Console.Clear();
                var pokemons = await _client.GetAllPokemonsAsync(page, pageSize);
                
                if (pokemons != null && pokemons.Any())
                {
                    Console.WriteLine($"\n--- LISTADO DE POKEMONS (Página {page}) ---");
                    foreach (var p in pokemons)
                    {
                        Console.WriteLine($"#{p.Id} - {p.Name} ({p.Type1}{(string.IsNullOrEmpty(p.Type2) ? "" : "/" + p.Type2)})");
                    }
                    Console.WriteLine("------------------------------------------");
                    Console.WriteLine("[A]nterior  |    [S]iguiente    |  [M]enú Principal");
                    
                    var key = Console.ReadKey(true).Key;
                    if (key == ConsoleKey.S)
                    {
                        page++;
                    }
                    else if (key == ConsoleKey.A)
                    {
                        if (page > 1) page--;
                        else Console.WriteLine("\n¡Ya estás en la primera página!");
                    }
                    else if (key == ConsoleKey.M)
                    {
                        keepBrowsing = false;
                    }
                }
                else
                {
                    if (page > 1)
                    {
                        Console.WriteLine("\n[INFO] No hay más resultados en esta dirección.");
                        page--; // Go back
                        Console.WriteLine("Presione cualquier tecla para volver...");
                        Console.ReadKey(true);
                    }
                    else
                    {
                        Console.WriteLine("\nNo hay datos cargados o error de conexión.");
                        keepBrowsing = false;
                        Console.WriteLine("Presione cualquier tecla para salir...");
                        Console.ReadKey(true);
                    }
                }
            }
        }

        public async Task SearchPokemonByIdAsync()
        {
            Console.Write("ID del Pokemon: ");
            if (int.TryParse(Console.ReadLine(), out int id))
            {
                var p = await _client.GetPokemonByIdAsync(id);
                if (p != null)
                {
                    Console.WriteLine("\n==========================================");
                    Console.WriteLine($" FICHA TÉCNICA: {p.Name?.ToUpper()}");
                    Console.WriteLine("==========================================");
                    Console.WriteLine($" ID:          {p.Id}");
                    Console.WriteLine($" Nombre:      {p.Name}");
                    Console.WriteLine($" Tipo 1:      {p.Type1}");
                    Console.WriteLine($" Tipo 2:      {p.Type2}");
                    Console.WriteLine("------------------------------------------");
                    Console.WriteLine(" ESTADÍSTICAS BASE");
                    Console.WriteLine($" Total:       {p.Total}");
                    Console.WriteLine($" HP:          {p.HP}");
                    Console.WriteLine($" Ataque:      {p.Attack}");
                    Console.WriteLine($" Defensa:     {p.Defense}");
                    Console.WriteLine($" At. Esp:     {p.SpAtk}");
                    Console.WriteLine($" Def. Esp:    {p.SpDef}");
                    Console.WriteLine($" Velocidad:   {p.Speed}");
                    Console.WriteLine("------------------------------------------");
                    Console.WriteLine($" Generación:  {p.Generation}");
                    Console.WriteLine($" Legendario:  {p.Legendary}");
                    Console.WriteLine("==========================================\n");
                }
                else
                {
                    Console.WriteLine("Pokemon no encontrado.");
                }
            }
        }

        public async Task CreatePokemonFlowAsync()
        {
            Console.WriteLine("\n=== CREACIÓN MANUAL DE POKEMON ===");
            
            try 
            {
                var p = new Pokemon();
                
                Console.Write("ID: ");
                p.Id = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("Nombre: ");
                p.Name = Console.ReadLine() ?? "Desconocido";

                Console.Write("Tipo 1: ");
                p.Type1 = Console.ReadLine() ?? "Normal";

                Console.Write("Tipo 2 (Enter si no tiene): ");
                p.Type2 = Console.ReadLine() ?? "";

                Console.Write("Total: ");
                p.Total = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("HP: ");
                p.HP = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("Ataque: ");
                p.Attack = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("Defensa: ");
                p.Defense = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("At. Esp: ");
                p.SpAtk = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("Def. Esp: ");
                p.SpDef = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("Velocidad: ");
                p.Speed = int.Parse(Console.ReadLine() ?? "0");

                Console.Write("Generación: ");
                p.Generation = int.Parse(Console.ReadLine() ?? "1");

                Console.Write("¿Es Legendario? (true/false): ");
                p.Legendary = bool.Parse(Console.ReadLine() ?? "false");

                Console.WriteLine("\nEnviando datos...");
                var result = await _client.CreatePokemonAsync(p);

                if (result.Success) 
                {
                    Console.WriteLine("\n¡POKEMON CREADO EXITOSAMENTE!");
                    Console.WriteLine($"Has dado vida a: {p.Name} (#{p.Id})");
                }
                else 
                {
                    Console.WriteLine($"\n[ERROR]: {result.Message}");
                }
            }
            catch (FormatException)
            {
                Console.WriteLine("\n[ERROR] Has introducido un formato inválido.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] Ocurrió un problema: {ex.Message}");
            }
        }

        public async Task SetupPersistenceFlowAsync()
        {
             Console.WriteLine("\n--- Configurar Persistencia ---");
             Console.WriteLine("Seleccione el modo de almacenamiento (esto cargará datos si está vacío):");
             Console.WriteLine("1. Memoria (LINQ / Datos volátiles)");
             Console.WriteLine("2. Base de Datos MySQL");
             
             var choice = GetValidOption("Opción: ", new[] { "1", "2" });

             bool useDb = choice == "2";
             string? csvPath = null;

             if (!useDb)
             {
                 Console.Write("Ruta del fichero CSV local (Enter para default/server-side): ");
                 csvPath = Console.ReadLine();
                 // Removing quotes if user copied as path
                 if (!string.IsNullOrWhiteSpace(csvPath))
                 {
                     csvPath = csvPath.Replace("\"", "").Trim();
                 }
                 
                 if (string.IsNullOrWhiteSpace(csvPath)) csvPath = null;
             }
             
             Console.WriteLine("Configurando...");
             var result = await _client.SetPersistenceAsync(useDb, csvPath);
             
             if (result.Success) Console.WriteLine($"[EXITO] {result.Message}");
             else Console.WriteLine($"[ERROR] {result.Message}");
        }

        public async Task DeletePokemonFlowAsync()
        {
             Console.Write("ID a eliminar: ");
             if (int.TryParse(Console.ReadLine(), out int id))
             {
                 var result = await _client.DeletePokemonAsync(id);
                 if (result.Success) 
                 {
                     Console.WriteLine($"[ÉXITO] {result.Message}");
                 }
                 else 
                 {
                     Console.WriteLine($"[ERROR] {result.Message}");
                 }
             }
        }

        public async Task PreFlightDataCheckAsync()
        {
            Console.WriteLine("Verificando estado del sistema...");
            // Check if there is any data (Page 1, Size 1)
            var pokemons = await _client.GetAllPokemonsAsync(1, 1);
            
            if (pokemons == null || !pokemons.Any())
            {
                Console.WriteLine("\n[AVISO] El sistema parece estar vacío (No se encontraron Pokemons).");
                Console.WriteLine("Iniciando configuración de datos...");
                
                // Directly enter persistence flow without asking
                await SetupPersistenceFlowAsync();
            }
            else
            {
                Console.WriteLine("[OK] Sistema listo.");
            }
        }
    }
}
