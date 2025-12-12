using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Pokemon_Infrastructure.Data;
using Pokemon_Infrastructure.Repositories;
using Pokemon_Infrastructure.Services;
using System.Text;

/// <summary>
/// Punto de entrada de la API.
/// Configura los servicios, la Inyección de Dependencias (DI), 
/// la Autenticación JWT y la conexión a Base de Datos.
/// </summary>
var builder = WebApplication.CreateBuilder(args);

// Configuración de Servicios
builder.Services.AddControllers();
// Configuración de OpenAPI
builder.Services.AddOpenApi();

// Configuración de AppSettings (Cadena de conexión, Claves JWT)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var csvFilePath = builder.Configuration.GetValue<string>("PersistenceSettings:CsvFilePath");
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

// Autenticación JWT (Seguridad)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(secretKey)
    };
});

// Configuración de Persistencia (Base de Datos MySQL)
builder.Services.AddDbContext<PokemonContext>(options =>
{
    ServerVersion serverVersion;
    try 
    {
        serverVersion = ServerVersion.AutoDetect(connectionString);
    }
    catch (MySqlConnector.MySqlException)
    {
        // Fallback: Si la BD no responde al inicio, usar versión por defecto para no bloquear el arranque
        serverVersion = new MySqlServerVersion(new Version(8, 0, 0));
    }
    catch (Exception)
    {
         serverVersion = new MySqlServerVersion(new Version(8, 0, 0));
    }

    options.UseMySql(connectionString, serverVersion);
});

// Registro de Servicios (Inyección de Dependencias)
builder.Services.AddSingleton<CsvDataLoader>();
builder.Services.AddSingleton<PersistenceService>();

// Repositorios Concretos
builder.Services.AddScoped<SqlRepository>();
builder.Services.AddScoped<SqlUserRepository>();

// Repositorios en Memoria (Singleton para persistencia entre requests en modo memoria)
builder.Services.AddSingleton<MemoryRepository>();
builder.Services.AddSingleton<MemoryUserRepository>();

// Repositorios Híbridos (Implementación de Interfaces)
// CUMPLE REQUISITO: Patrón Open/Close mediante DI
builder.Services.AddScoped<IRepository<Pokemon>, HybridPokemonRepository>();
builder.Services.AddScoped<IUserRepository, HybridUserRepository>();

// Servicio MCP (Protocolo de Comunicación Manual)
builder.Services.AddScoped<McpService>();

var app = builder.Build();

// Inicialización de Datos (Seeding)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var persistenceService = services.GetRequiredService<PersistenceService>();
    try
    {
        var context = services.GetRequiredService<PokemonContext>();
        // Verificar conexión a BD
        context.Database.EnsureCreated();
        persistenceService.IsDatabaseOnline = true;
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error conectando a la BD. Estableciendo modo Offline.");
        persistenceService.IsDatabaseOnline = false;
    }
    
    // Inicializar Usuarios en Memoria (Usuario por defecto)
    var memUserRepo = services.GetRequiredService<MemoryUserRepository>();
    memUserRepo.SeedDefaults();
}

// Pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<Pokemon_API.Middleware.ExceptionHandlingMiddleware>();
app.UseMiddleware<Pokemon_API.Middleware.DatabaseStatusMiddleware>();

// app.UseHttpsRedirection(); // Desactivado para entorno local simple

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
