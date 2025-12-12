using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Pokemon_API.Middleware
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        /// <summary>
        /// Intercepta TODAS las peticiones HTTP entrantes.
        /// FUNCIÓN: Envuelve la ejecución en un bloque Try/Catch global.
        /// UTILIDAD: Si ocurre cualquier error no controlado en los Controladores o Repositorios,
        /// evita que la API se cierre inesperadamente y delega el error a 'HandleExceptionAsync'.
        /// </summary>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unhandled exception has occurred.");
                await HandleExceptionAsync(context, ex);
            }
        }

        /// <summary>
        /// Genera una respuesta JSON estandarizada cuando ocurre un error.
        /// FUNCIÓN: Oculta los detalles técnicos del error (Stack Trace) para seguridad.
        /// LÓGICA:
        /// - Si es error de Base de Datos -> Devuelve 503 (Servicio No Disponible).
        /// - Si es otro error -> Devuelve 500 (Error Interno).
        /// </summary>
        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";
            
            var response = new ErrorResponse
            {
                Message = "An internal error occurred."
            };

            // Verificar si es excepción específica de base de datos
            if (IsDatabaseConnectionError(exception))
            {
                context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
                response.Message = "Database is currently unavailable. Please try again later.";
                response.Details = exception.Message; // Opcional: mostrar mensaje seguro
            }
            else
            {
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                // En desarrollo podríamos querer ver la excepción completa, pero por seguridad solo mensaje
                response.Details = exception.Message; 
            }

            var json = JsonSerializer.Serialize(response);
            return context.Response.WriteAsync(json);
        }

        /// <summary>
        /// Analiza recursivamente si la excepción fue causada por un fallo de conexión a MySQL.
        /// FUNCIÓN: Detecta 'MySqlException' o 'DbUpdateException' incluso si están anidadas dentro de una 'AggregateException'.
        /// UTILIDAD: Permite diferenciar un bug de código (NullPointer) de un fallo de infraestructura (MySQL caído).
        /// </summary>
        private static bool IsDatabaseConnectionError(Exception ex)
        {
            // Desempaquetar AggregateException si existe (común en tareas asíncronas)
            if (ex is AggregateException agg)
            {
                return agg.InnerExceptions.Any(IsDatabaseConnectionError);
            }

            // Verificar MySqlException o EF Core DbUpdateException
            if (ex is MySqlException || (ex is DbUpdateException && ex.InnerException is MySqlException))
            {
                return true; 
            }
            
            // Verificar mensajes genéricos de fallo de conexión
            if (ex.Message.Contains("Unable to connect", StringComparison.OrdinalIgnoreCase) || 
                ex.Message.Contains("Connection refused", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (ex.InnerException != null)
            {
                return IsDatabaseConnectionError(ex.InnerException);
            }

            return false;
        }
    }

    public class ErrorResponse
    {
        public string Message { get; set; } = string.Empty;
        public string? Details { get; set; }
    }
}
