using Pokemon_Infrastructure.Services;

namespace Pokemon_API.Middleware
{
    public class DatabaseStatusMiddleware
    {
        private readonly RequestDelegate _next;

        public DatabaseStatusMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        /// <summary>
        /// Método principal del middleware que intercepta cada petición HTTP.
        /// FUNCIÓN: Comprueba el estado global de la base de datos (Online/Offline) inyectado en PersistenceService.
        /// ACCIÓN: Agrega el encabezado "X-Database-Status" a la respuesta para que el cliente (WPF/MAUI) sepa si puede realizar operaciones de escritura.
        /// </summary>
        /// <param name="context">El contexto HTTP actual.</param>
        /// <param name="persistenceService">Servicio Singleton que mantiene el estado de conexión.</param>
        public async Task InvokeAsync(HttpContext context, PersistenceService persistenceService)
        {
            // Inyectar header indicando estado de BD
            var status = persistenceService.IsDatabaseOnline ? "Online" : "Offline";
            context.Response.Headers.Append("X-Database-Status", status);

            // Continuar con el siguiente middleware en la tubería
            await _next(context);
        }
    }
}
