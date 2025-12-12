using Pokemon_Core.Entities;
using Pokemon_MAUI.Services;

namespace Pokemon_MAUI.Views
{
    public partial class PokemonFormPage : ContentPage
    {
        private Pokemon? _pokemon; // Null if Create
        private readonly PokemonService _pokemonService;

        public PokemonFormPage(Pokemon? pokemonToEdit)
        {
            InitializeComponent();
            _pokemonService = MauiProgram.Services.GetService<PokemonService>();
            _pokemon = pokemonToEdit;

            if (_pokemon != null)
            {
                Title = "Editar Pokemon";
                LoadData();
                IdEntry.IsEnabled = false; // ID cannot be changed usually
            }
            else
            {
                Title = "Crear Pokemon";
            }
        }

        private void LoadData()
        {
            IdEntry.Text = _pokemon.Id.ToString();
            NameEntry.Text = _pokemon.Name;
            Type1Entry.Text = _pokemon.Type1;
            Type2Entry.Text = _pokemon.Type2;
            TotalEntry.Text = _pokemon.Total.ToString();
            HPEntry.Text = _pokemon.HP.ToString();
            AtkEntry.Text = _pokemon.Attack.ToString();
            DefEntry.Text = _pokemon.Defense.ToString();
            SpAtkEntry.Text = _pokemon.SpAtk.ToString();
            SpDefEntry.Text = _pokemon.SpDef.ToString();
            SpeedEntry.Text = _pokemon.Speed.ToString();
            GenEntry.Text = _pokemon.Generation.ToString();
            LegendSwitch.IsToggled = _pokemon.Legendary;
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            // Validate & Build
            try
            {
                var p = new Pokemon
                {
                    Id = int.Parse(IdEntry.Text),
                    Name = NameEntry.Text,
                    Type1 = Type1Entry.Text,
                    Type2 = Type2Entry.Text ?? "",
                    Total = int.Parse(TotalEntry.Text),
                    HP = int.Parse(HPEntry.Text),
                    Attack = int.Parse(AtkEntry.Text),
                    Defense = int.Parse(DefEntry.Text),
                    SpAtk = int.Parse(SpAtkEntry.Text),
                    SpDef = int.Parse(SpDefEntry.Text),
                    Speed = int.Parse(SpeedEntry.Text),
                    Generation = int.Parse(GenEntry.Text),
                    Legendary = LegendSwitch.IsToggled
                };

                bool success;
                if (_pokemon == null) // Create
                {
                    success = await _pokemonService.CreateAsync(p);
                }
                else // Update
                {
                    success = await _pokemonService.UpdateAsync(p);
                }

                if (success)
                {
                    await DisplayAlert("Éxito", "Guardado correctamente.", "OK");
                    await Navigation.PopModalAsync(); // Always pop the modal
                }
                else
                {
                    await DisplayAlert("Error", "Fallo al guardar.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error Validación", $"Revisa los campos numéricos. {ex.Message}", "OK");
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}
