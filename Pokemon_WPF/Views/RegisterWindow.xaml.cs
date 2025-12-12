using System.Windows;

namespace Pokemon_WPF.Views
{
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }

        private async void OnRegisterClicked(object sender, RoutedEventArgs e)
        {
            StatusLabel.Text = "Procesando...";
            StatusLabel.Foreground = System.Windows.Media.Brushes.White;

            string user = UserEntry.Text;
            string pass = PassEntry.Password;
            
            // Fix: Get Content from SelectedItem, not .Text which might be empty or wrong class name
            string role = "User";
            if (RoleCombo.SelectedItem is System.Windows.Controls.ComboBoxItem item)
            {
                role = item.Content.ToString() ?? "User";
            }

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                StatusLabel.Text = "Todos los campos son obligatorios.";
                StatusLabel.Foreground = System.Windows.Media.Brushes.Orange;
                return;
            }

            // Using the Instance from MainWindow might be risky if MainWindow isn't fully ready, 
            // but since we are launching from LoginView (which is in MainWindow), it's fine.
            var result = await MainWindow.Instance.AuthService.RegisterAsync(user, pass, role);

            if (result.Success)
            {
                StatusLabel.Text = "¡Cuenta creada con éxito!";
                StatusLabel.Foreground = System.Windows.Media.Brushes.LightGreen;
                await Task.Delay(1000);
                
                // Auto-fill login in parent if possible, but here just close
                this.Close();
                MessageBox.Show($"Usuario {user} ({role}) creado. Ya puedes iniciar sesión.", "Registro Exitoso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                // Display the specific error from API (e.g. "El usuario ya existe.")
                StatusLabel.Text = !string.IsNullOrEmpty(result.Message) ? result.Message : "Error en el registro.";
                StatusLabel.Foreground = System.Windows.Media.Brushes.Red;
            }
        }
    }
}
