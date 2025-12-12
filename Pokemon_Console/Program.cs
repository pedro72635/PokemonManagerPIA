using Pokemon_Console.Controllers;
using Pokemon_Console.Services;

namespace Pokemon_Console
{
    /// <summary>
    /// Cliente de Consola Interactivo.
    /// Funciona como interfaz de texto para interactuar con la API.
    /// Implementa autenticación y menús dinámicos según el rol (Admin/User).
    /// </summary>
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Inyección de Dependencias Manual
            var client = new PokemonClient();
            var controller = new PokemonConsoleController(client);

            Console.WriteLine("=== Pokemon Console Client ===");
            
            // 0. Pre-Flight Check (Advertencia/Configuración de Base de Datos es gestionada por la API, aquí solo comprobamos conexión)
            await controller.PreFlightDataCheckAsync();

            // 1. Flujo de Autenticación (Requisito: Login)
            while (!controller.IsLoggedIn)
            {
                await controller.AuthFlowAsync();
            }

            bool exit = false;
            while (!exit)
            {
                Console.WriteLine("\n--- Menu ---");
                Console.WriteLine("1. Ver Todos los Pokemon");
                Console.WriteLine("2. Buscar Pokemon por ID");

                // Menú Dinámico según Rol
                if (controller.IsAdmin)
                {
                    Console.WriteLine("3. Crear Pokemon (Manual)");
                    Console.WriteLine("4. Eliminar Pokemon");
                    Console.WriteLine("5. Salir");
                }
                else
                {
                    Console.WriteLine("3. Salir");
                }

                Console.Write("Seleccione una opción: ");
                var option = Console.ReadLine();

                if (controller.IsAdmin)
                {
                    switch (option)
                    {
                        case "1": await controller.ShowAllPokemonsAsync(); break;
                        case "2": await controller.SearchPokemonByIdAsync(); break;
                        case "3": await controller.CreatePokemonFlowAsync(); break;
                        case "4": await controller.DeletePokemonFlowAsync(); break;
                        case "5": exit = true; break;
                        default: Console.WriteLine("Opción inválida."); break;
                    }
                }
                else
                {
                    switch (option)
                    {
                        case "1": await controller.ShowAllPokemonsAsync(); break;
                        case "2": await controller.SearchPokemonByIdAsync(); break;
                        case "3": exit = true; break;
                        default: Console.WriteLine("Opción inválida."); break;
                    }
                }
            }
        }
    }
}
