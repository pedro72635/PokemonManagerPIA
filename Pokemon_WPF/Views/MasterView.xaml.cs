using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pokemon_Core.Entities;
using Pokemon_WPF;
using System.Collections.Generic;

namespace Pokemon_WPF.Views
{
    public partial class MasterView : UserControl
    {
        public MasterView()
        {
            InitializeComponent();
            LoadData();
            
            // RBAC
            if (!MainWindow.Instance.AuthService.IsAdmin)
            {
                CreateButton.Visibility = Visibility.Collapsed;
                // Columns can be hidden too, but Template buttons handle click logic mostly
                // Better: Hide the Actions column entirely?
                PokemonGrid.Columns[6].Visibility = Visibility.Collapsed; // 6 is Actions
            }
        }

        private int _currentPage = 1;
        private const int _pageSize = 20;

        private async void LoadData(string term = "")
        {
            List<Pokemon> data;
            if (string.IsNullOrWhiteSpace(term))
            {
                data = await MainWindow.Instance.PokemonService.GetAllAsync(_currentPage, _pageSize);
                
                // Pagination UI
                PrevBtn.IsEnabled = _currentPage > 1;
                NextBtn.IsEnabled = data.Count == _pageSize;
                PageLabel.Text = $"PÁGINA {_currentPage}";
            }
            else
            {
                data = await MainWindow.Instance.PokemonService.SearchAsync(term);
                
                // Disable pagination during search
                PrevBtn.IsEnabled = false;
                NextBtn.IsEnabled = false;
                PageLabel.Text = "RESULTADOS";
            }
            PokemonGrid.ItemsSource = data;
        }

        private void OnPrevClicked(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                LoadData();
            }
        }

        private void OnNextClicked(object sender, RoutedEventArgs e)
        {
            _currentPage++;
            LoadData();
        }

        private void OnSearchKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                LoadData(SearchBox.Text);
            }
        }

        private void OnCreateClicked(object sender, RoutedEventArgs e)
        {
            var window = new Window
            {
                Title = "Gestión Pokemon",
                Content = new DetailView(),
                Width = 850,
                Height = 650,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = (System.Windows.Media.Brush)Application.Current.Resources["BackgroundDarkBrush"]
            };
            window.ShowDialog(); // Modal or Show() for non-modal. ShowDialog is often better for "Create" logic.
            LoadData(SearchBox.Text); // Refresh after close
        }

        private void OnEditClicked(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Pokemon p)
            {
                var window = new Window
                {
                    Title = "Editar Pokemon",
                    Content = new DetailView(p), // Edit Mode
                    Width = 850,
                    Height = 650,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    Background = (System.Windows.Media.Brush)Application.Current.Resources["BackgroundDarkBrush"]
                };
                window.ShowDialog();
                LoadData(SearchBox.Text); // Refresh changes
            }
        }

        private async void OnDeleteClicked(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Pokemon p)
            {
                var result = MessageBox.Show($"¿Eliminar a {p.Name}?", "Confirmar", MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    bool success = await MainWindow.Instance.PokemonService.DeleteAsync(p.Id);
                    if (success) LoadData(SearchBox.Text);
                    else MessageBox.Show("Error al eliminar.");
                }
            }
        }
    }
}
