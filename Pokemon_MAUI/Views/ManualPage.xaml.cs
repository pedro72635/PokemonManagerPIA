using Pokemon_MAUI.Services;
using Pokemon_Core.Entities;
using System.Collections.ObjectModel;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Devices;

namespace Pokemon_MAUI.Views
{
    public class PokemonItemViewModel : System.ComponentModel.INotifyPropertyChanged
    {
        public Pokemon Pokemon { get; set; }
        public bool IsAdmin { get; set; }

        private bool _isExpanded;
        public bool IsExpanded 
        { 
            get => _isExpanded; 
            set 
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged(nameof(IsExpanded));
                    OnPropertyChanged(nameof(ArrowIcon));
                }
            }
        }

        public string ArrowIcon => IsExpanded ? "🔼" : "🔽";
        public string LegendaryDisplay => Pokemon.Legendary ? "Sí" : "No";
        
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
        
        public void Toggle() => IsExpanded = !IsExpanded;
    }

    public partial class ManualPage : ContentPage
    {
        private readonly PokemonService _pokemonService;
        private readonly AuthService _authService;
        public ObservableCollection<PokemonItemViewModel> Pokemons { get; set; } = new();

        private int _currentPage = 1;
        private const int _pageSize = 20;
        
        public bool IsAdmin => _authService?.IsAdmin ?? false;

        public ManualPage()
        {
            InitializeComponent();
            _pokemonService = MauiProgram.Services.GetService<PokemonService>();
            _authService = MauiProgram.Services.GetService<AuthService>();
            
            BindingContext = this; 
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (Pokemons.Count == 0) // Prevent reset on re-appearing
            {
                await LoadData();
            }
        }

        private bool _isLoadingMoreVal = false;
        public bool IsLoadingMore 
        {
            get => _isLoadingMoreVal;
            set
            {
                if (_isLoadingMoreVal != value)
                {
                    _isLoadingMoreVal = value;
                    OnPropertyChanged(nameof(IsLoadingMore));
                }
            }
        }
        
        private bool _canLoadMore = true;

        private async Task LoadData(int? specificId = null, string? searchName = null, bool isIncremental = false)
        {
            if (IsLoadingMore) return;
            IsLoadingMore = true;

            if (ListLoader != null && !isIncremental) 
            {
                ListLoader.IsVisible = true;
                ListLoader.IsRunning = true;
            }

            try 
            {
                IEnumerable<Pokemon> list;
                if (specificId.HasValue)
                {
                    var p = await _pokemonService.GetByIdAsync(specificId.Value);
                    list = p != null ? new List<Pokemon> { p } : new List<Pokemon>();
                    _canLoadMore = false; // Search result is finite
                    Pokemons.Clear();
                }
                else if (!string.IsNullOrWhiteSpace(searchName))
                {
                    // Search by Name (String)
                    list = await _pokemonService.SearchAsync(searchName);
                    _canLoadMore = false; // Search result is usually finite/all returned
                    Pokemons.Clear();
                }
                else
                {
                   if (!isIncremental) 
                   {
                       _currentPage = 1; 
                       Pokemons.Clear(); 
                       _canLoadMore = true;
                   }

                   list = await _pokemonService.GetAllAsync(_currentPage, _pageSize);
                   
                   if (!list.Any())
                   {
                       _canLoadMore = false;
                   }
                   else
                   {
                       _currentPage++; // Prepare for next page
                   }
                }

                bool admin = IsAdmin;
                foreach (var p in list) 
                {
                    Pokemons.Add(new PokemonItemViewModel { Pokemon = p, IsAdmin = admin });
                }
            }
            finally
            {
                IsLoadingMore = false;
                if (ListLoader != null)
                {
                    ListLoader.IsRunning = false;
                    ListLoader.IsVisible = false;
                }
            }
        }

        private async void OnThresholdReached(object sender, EventArgs e)
        {
            if (_canLoadMore && !IsLoadingMore && string.IsNullOrWhiteSpace(SearchEntry.Text))
            {
                await LoadData(null, null, isIncremental: true);
            }
        }

        private async void OnSearchClicked(object sender, EventArgs e)
        {
            string txt = SearchEntry.Text;
            if (string.IsNullOrWhiteSpace(txt)) 
            { 
               await LoadData(); 
            }
            else if (int.TryParse(txt, out int id))
            {
                await LoadData(specificId: id);
            }
            else
            {
               // Assume string search
               await LoadData(searchName: txt);
            }
        }

        private async void OnReloadClicked(object sender, EventArgs e)
        {
            SearchEntry.Text = "";
            await LoadData();
        }

        // Actions
        private async void OnEditClicked(object sender, EventArgs e)
        {
            if (!IsAdmin) return;
            var btn = sender as Button;
            if (btn?.CommandParameter is PokemonItemViewModel vm)
            {
                 await Navigation.PushModalAsync(new NavigationPage(new PokemonFormPage(vm.Pokemon)));
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (!IsAdmin) return;
            var btn = sender as Button;
            if (btn?.CommandParameter is PokemonItemViewModel vm)
            {
                 bool confirm = await DisplayAlert("Confirmar", $"¿Borrar a {vm.Pokemon.Name}?", "Si", "No");
                 if (confirm)
                 {
                     if (await _pokemonService.DeleteAsync(vm.Pokemon.Id))
                         await LoadData();
                     else
                         await DisplayAlert("Error", "Fallo al borrar.", "OK");
                 }
            }
        }

        private void OnItemTapped(object sender, EventArgs e)
        {
             var frame = sender as Element;
             if (frame?.BindingContext is PokemonItemViewModel vm)
             {
                 vm.Toggle();
             }
        }

        private async void OnImportClicked(object sender, EventArgs e)
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Selecciona el archivo CSV de Pokemon",
                    FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.WinUI, new[] { ".csv" } },
                        { DevicePlatform.Android, new[] { "text/csv", "text/comma-separated-values" } }
                    })
                });

                if (result != null)
                {
                    ListLoader.IsVisible = true;
                    ListLoader.IsRunning = true;

                    var response = await _pokemonService.UploadCsvAsync(result);
                    
                    ListLoader.IsRunning = false;
                    ListLoader.IsVisible = false;

                    if (!string.IsNullOrEmpty(response))
                    {
                        await DisplayAlert("Éxito", "Importación completada. Recarga la lista para ver los cambios.", "OK");
                        await LoadData();
                    }
                    else
                    {
                        await DisplayAlert("Error", "Falló la importación. Revisa el formato del CSV.", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                ListLoader.IsRunning = false;
                ListLoader.IsVisible = false;
                await DisplayAlert("Error", $"Error al seleccionar archivo: {ex.Message}", "OK");
            }
        }

        private async void OnCreateClicked(object sender, EventArgs e)
        {
            if (!IsAdmin) return;
            await Navigation.PushModalAsync(new NavigationPage(new PokemonFormPage(null)));
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Salir", "¿Cerrar sesión?", "Sí", "No");
            if (confirm)
            {
                Application.Current.MainPage = new NavigationPage(new LoginPage(_authService));
            }
        }

        private void OnConfigClicked(object sender, EventArgs e)
        {
            Application.Current.MainPage = new ConfigPage(_authService);
        }
    }
}
