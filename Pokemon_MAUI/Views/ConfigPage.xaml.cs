using Pokemon_MAUI.Services;

namespace Pokemon_MAUI.Views
{
    public partial class ConfigPage : ContentPage
    {
        private readonly AuthService _authService;

        public ConfigPage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
        }

        private async void OnMemoryClicked(object sender, EventArgs e)
        {
            var action = await DisplayActionSheet("Seleccionar Origen de Datos", "Cancelar", null, "Seleccionar Archivo CSV");
            
            if (action == "Seleccionar Archivo CSV")
            {
                // File Picker
                try
                {
                    var customFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.iOS, new[] { "public.comma-separated-values-text" } },
                        { DevicePlatform.Android, new[] { "text/csv", "text/comma-separated-values" } },
                        { DevicePlatform.WinUI, new[] { ".csv" } },
                        { DevicePlatform.Tizen, new[] { "*/*" } },
                        { DevicePlatform.macOS, new[] { "public.comma-separated-values-text" } },
                    });

                    var result = await FilePicker.Default.PickAsync(new PickOptions
                    {
                        PickerTitle = "Selecciona tu archivo Pokemon.csv",
                        FileTypes = customFileType
                    });

                    if (result != null)
                    {
                        await SetPersistence(false, result);
                    }
                }
                catch (Exception ex)
                {
                   await DisplayAlert("Error", $"No se pudo cargar el archivo: {ex.Message}", "OK");
                }
            }
            // If Cancel, do nothing
        }

        private async void OnDatabaseClicked(object sender, EventArgs e)
        {
            await SetPersistence(true, null);
        }

        private async Task SetPersistence(bool useDb, FileResult? file)
        {
            LoadingSpinner.IsVisible = true;
            LoadingSpinner.IsRunning = true;
            
            var result = await _authService.SetPersistenceAsync(useDb, file);
            
            LoadingSpinner.IsRunning = false;
            LoadingSpinner.IsVisible = false;

            if (result.Success)
            {
                if (!string.IsNullOrEmpty(result.Message))
                {
                    await DisplayAlert("Info", result.Message, "OK");
                }
                
                // Correct Flow: Config -> Login -> AppShell
                Application.Current.MainPage = new NavigationPage(MauiProgram.Services.GetService<LoginPage>()); 
            }
            else
            {
                await DisplayAlert("Error", $"No se pudo configurar: {result.Message}", "OK");
            }
        }
    }
}
