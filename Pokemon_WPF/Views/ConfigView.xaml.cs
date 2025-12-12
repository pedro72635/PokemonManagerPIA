using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Pokemon_WPF;

namespace Pokemon_WPF.Views
{
    public partial class ConfigView : UserControl
    {
        private bool _useDatabase = false;
        private string? _csvPath = null;
        private Brush _selectedBrush = (Brush)Application.Current.Resources["PrimaryBrush"];
        private Brush _defaultBorder = Brushes.White;

        public ConfigView()
        {
            InitializeComponent();
        }

        private void OnMemorySelected(object sender, MouseButtonEventArgs e)
        {
            _useDatabase = false;
            UpdateSelectionUI();
        }

        private void OnDatabaseSelected(object sender, MouseButtonEventArgs e)
        {
            _useDatabase = true;
            UpdateSelectionUI();
        }

        private void UpdateSelectionUI()
        {
            // Reset file selection on mode change to prevent accidental cross-mode upload
            _csvPath = null;
            MemoryFileLabel.Text = "Ningún archivo";
            MemoryFileLabel.Foreground = Brushes.Gray;

            MemoryCard.BorderBrush = !_useDatabase ? _selectedBrush : _defaultBorder;
            MemoryCard.BorderThickness = new Thickness(!_useDatabase ? 3 : 1);
            
            DatabaseCard.BorderBrush = _useDatabase ? _selectedBrush : _defaultBorder;
            DatabaseCard.BorderThickness = new Thickness(_useDatabase ? 3 : 1);

            // Toggle Panels
            MemoryConfigPanel.Visibility = !_useDatabase ? Visibility.Visible : Visibility.Collapsed;
            DatabaseConfigPanel.Visibility = _useDatabase ? Visibility.Visible : Visibility.Collapsed;
            
            // Continue button visible in both cases now (logic handles validation)
            ContinueBtn.Visibility = Visibility.Visible;
        }

        private void OnMemoryCsvClicked(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv" };
            if (openFileDialog.ShowDialog() == true)
            {
                _csvPath = openFileDialog.FileName;
                MemoryFileLabel.Text = System.IO.Path.GetFileName(_csvPath);
                MemoryFileLabel.Foreground = Brushes.LightGreen;
            }
        }

        private void OnDbUploadClicked(object sender, RoutedEventArgs e)
        {
             var openFileDialog = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv" };
             if (openFileDialog.ShowDialog() == true)
             {
                 _csvPath = openFileDialog.FileName;
                 // Visual feedback?
                 MessageBox.Show($"Archivo {System.IO.Path.GetFileName(_csvPath)} seleccionado para subir a BBDD.", "Archivo Seleccionado", MessageBoxButton.OK, MessageBoxImage.Information);
             }
        }
        
        private async void OnContinueClicked(object sender, RoutedEventArgs e)
        {
             // 1. Validation: Memory Mode requires CSV
             if (!_useDatabase && string.IsNullOrEmpty(_csvPath))
             {
                 MessageBox.Show("Para el modo 'En Memoria', es OBLIGATORIO seleccionar un archivo CSV inicial.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                 return;
             }

             // If DB mode and NO file selected, _csvPath should be null (reset if switched modes?)
             // Ideally we reset _csvPath when switching modes.
             // But let's assume if user selected file in Memory tab then clicked Database tab, we might not want to send that file?
             // Actually, the _csvPath variable is shared. I should clear it on mode switch.
             
             // 2. Set Persistence (Uploads file automatically if path is local)

             // 2. Set Persistence (Uploads file automatically if path is local)
             var result = await MainWindow.Instance.AuthService.SetPersistenceAsync(_useDatabase, _csvPath);
             
             if (result.Success)
             {
                 if (!string.IsNullOrEmpty(result.Message))
                 {
                    MessageBox.Show(result.Message, "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                 }
                 MainWindow.Instance.NavigateTo(new MasterView());
             }
             else
             {
                 MessageBox.Show($"Error setting persistence: {result.Message}");
             }
        }
    }
}
