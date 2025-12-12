using Pokemon_Core.Entities;
using Pokemon_MAUI.Services;

namespace Pokemon_MAUI.Views
{
    public partial class PokemonDetailsPage : ContentPage
    {
        private Pokemon _pokemon;
        private readonly AuthService _authService;
        private readonly PokemonService _pokemonService;

        public PokemonDetailsPage(Pokemon pokemon, AuthService authService)
        {
            InitializeComponent();
            _pokemon = pokemon;
            _authService = authService;
            _pokemonService = MauiProgram.Services.GetService<PokemonService>(); // Resolve manually as we are in NavigationPage
            
            BindingContext = _pokemon;

            if (_authService.IsAdmin)
            {
                EditBtn.IsVisible = true;
                DeleteBtn.IsVisible = true;
            }
        }

        private async void OnCloseClicked(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private async void OnEditClicked(object sender, EventArgs e)
        {
             // Open Edit Form
             await Navigation.PushAsync(new PokemonFormPage(_pokemon));
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
             bool confirm = await DisplayAlert("Borrar", "¿Seguro de borrar este Pokemon?", "Si", "No");
             if (confirm)
             {
                 bool success = await _pokemonService.DeleteAsync(_pokemon.Id);
                 if (success)
                 {
                     await DisplayAlert("Éxito", "Pokemon eliminado.", "OK");
                     await Navigation.PopModalAsync();
                 }
                 else
                 {
                     await DisplayAlert("Error", "No se pudo borrar.", "OK");
                 }
             }
        }
    }
}
