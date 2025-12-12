using System.Windows;
using System.Windows.Controls;
using Pokemon_Core.Entities;
using Pokemon_WPF;

namespace Pokemon_WPF.Views
{
    public partial class DetailView : UserControl
    {
        private Pokemon _pokemon;
        private bool _isEdit = false;

        public DetailView()
        {
            InitializeComponent();
            _pokemon = new Pokemon();
            SetupUI();
        }

        public DetailView(Pokemon pokemon)
        {
            InitializeComponent();
            _pokemon = pokemon;
            _isEdit = true;
            SetupUI();
        }

        private void SetupUI()
        {
            // Populate Types
            var types = new List<string> 
            { 
                "Normal", "Fire", "Water", "Grass", "Electric", "Ice", "Fighting", "Poison", "Ground", 
                "Flying", "Psychic", "Bug", "Rock", "Ghost", "Dragon", "Steel", "Dark", "Fairy" 
            };
            Type1Entry.ItemsSource = types;
            Type2Entry.ItemsSource = types;

            TitleLabel.Text = _isEdit ? "EDITAR POKEMON" : "NUEVO POKEMON";
            
            if (_isEdit)
            {
                IdEntry.IsReadOnly = true; 
                IdEntry.Text = _pokemon.Id.ToString();
                NameEntry.Text = _pokemon.Name;
                Type1Entry.SelectedItem = _pokemon.Type1;
                Type2Entry.SelectedItem = _pokemon.Type2;
                Type2Entry.SelectedItem = _pokemon.Type2;
                TotalEntry.Text = _pokemon.Total.ToString();
                HPEntry.Text = _pokemon.HP.ToString();
                AttackEntry.Text = _pokemon.Attack.ToString();
                DefenseEntry.Text = _pokemon.Defense.ToString();
                SpAtkEntry.Text = _pokemon.SpAtk.ToString();
                SpDefEntry.Text = _pokemon.SpDef.ToString();
                SpeedEntry.Text = _pokemon.Speed.ToString();
                GenEntry.Text = _pokemon.Generation.ToString();
                LegendaryCheck.IsChecked = _pokemon.Legendary;
            }
            else
            {
                IdEntry.IsReadOnly = false; // Editable for Manual Creation
            }
        }

        private async void OnSaveClicked(object sender, RoutedEventArgs e)
        {
            // Simple Validation
            if (string.IsNullOrWhiteSpace(NameEntry.Text) || string.IsNullOrWhiteSpace(Type1Entry.Text))
            {
                MessageBox.Show("Nombre y Tipo 1 son obligatorios.");
                return;
            }

            // Manual ID
            if (!_isEdit)
            {
                if (int.TryParse(IdEntry.Text, out int manualId))
                {
                    _pokemon.Id = manualId;
                }
                else
                {
                    MessageBox.Show("El ID debe ser un número válido.");
                    return;
                }
            }

            _pokemon.Name = NameEntry.Text;
            _pokemon.Type1 = Type1Entry.SelectedItem as string ?? Type1Entry.Text;
            _pokemon.Type2 = Type2Entry.SelectedItem as string; // Allow null
            _pokemon.Type2 = Type2Entry.SelectedItem as string; // Allow null
            
            int.TryParse(TotalEntry.Text, out int total);
            int.TryParse(HPEntry.Text, out int hp);
            int.TryParse(AttackEntry.Text, out int atk);
            int.TryParse(DefenseEntry.Text, out int def);
            int.TryParse(SpAtkEntry.Text, out int spa);
            int.TryParse(SpDefEntry.Text, out int spd);
            int.TryParse(SpeedEntry.Text, out int speed);
            int.TryParse(GenEntry.Text, out int gen);

            _pokemon.Total = total;
            _pokemon.HP = hp;
            _pokemon.Attack = atk;
            _pokemon.Defense = def;
            _pokemon.SpAtk = spa;
            _pokemon.SpDef = spd;
            _pokemon.Speed = speed;
            _pokemon.Generation = gen;
            
            _pokemon.Legendary = LegendaryCheck.IsChecked ?? false;

            bool success;
            if (_isEdit)
            {
                success = await MainWindow.Instance.PokemonService.UpdateAsync(_pokemon);
            }
            else
            {
                // Create with Manual ID
                success = await MainWindow.Instance.PokemonService.CreateAsync(_pokemon);
            }

            if (success)
            {
                // Close window if MDI, else navigate
                var parentWindow = Window.GetWindow(this);
                if (parentWindow != null && parentWindow != Application.Current.MainWindow)
                {
                    try
                    {
                        parentWindow.DialogResult = true;
                    }
                    catch (InvalidOperationException)
                    {
                        // Window was not opened as a dialog, or closed.
                        parentWindow.Close();
                    }
                }
                else
                {
                    MainWindow.Instance.NavigateTo(new MasterView());
                }
            }
            else
            {
                MessageBox.Show("Error al guardar.");
            }
        }

        private void OnCancelClicked(object sender, RoutedEventArgs e)
        {
            var parentWindow = Window.GetWindow(this);
            if (parentWindow != null && parentWindow != Application.Current.MainWindow)
            {
                parentWindow.Close();
            }
            else
            {
                MainWindow.Instance.NavigateTo(new MasterView());
            }
        }
    }
}
