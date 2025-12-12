using Microsoft.Extensions.Logging;
using Pokemon_MAUI.Services;
using Pokemon_MAUI.MCP;
using Pokemon_MAUI.Views;


namespace Pokemon_MAUI
{
    /// <summary>
    /// Punto de Entrada y Configuración de MAUI.
    /// Define la inyección de dependencias para la aplicación móvil/multi-plataforma.
    /// </summary>
    public static class MauiProgram
    {
        public static IServiceProvider Services { get; private set; }

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif
            // Servicios del Frontend
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<PokemonService>();

            // Router MCP en Cliente (si aplica lógica local)
            builder.Services.AddSingleton<McpRouter>();
            

            // Registro de Páginas (Vistas)
            builder.Services.AddTransient<ConfigPage>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<ManualPage>();
            builder.Services.AddTransient<McpChatPage>();
            builder.Services.AddTransient<PokemonDetailsPage>();
            builder.Services.AddTransient<PokemonFormPage>();
            builder.Services.AddTransient<RegisterPage>();

            var app = builder.Build();
            Services = app.Services;
            return app;
        }
    }
}
