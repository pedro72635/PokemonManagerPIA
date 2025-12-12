using System.Windows;
using System.Windows.Controls;
using Pokemon_WPF;

namespace Pokemon_WPF.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
            InitializeComponent();
            // PassEntry.Password = "admin"; // Removed for production/clean test
        }

        private async void OnLoginClicked(object sender, RoutedEventArgs e)
        {
            StatusLabel.Text = "Conectando...";
            StatusLabel.Foreground = System.Windows.Media.Brushes.White;

            string user = UserEntry.Text;
            string pass = PassEntry.Password;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                StatusLabel.Text = "Por favor, introduce usuario y contraseña.";
                StatusLabel.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["PrimaryLightBrush"];
                return;
            }

            bool success = await MainWindow.Instance.AuthService.LoginAsync(user, pass);

            if (success)
            {
                StatusLabel.Text = "Acceso Correcto";
                // Navigate to Config
                MainWindow.Instance.NavigateTo(new ConfigView());
            }
            else
            {
                StatusLabel.Text = "Login Incorrecto";
                StatusLabel.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["PrimaryLightBrush"];
            }
        }

        private void OnRegisterClicked(object sender, RoutedEventArgs e)
        {
            var regWindow = new RegisterWindow();
            regWindow.Owner = MainWindow.Instance; // Set parent to center it
            regWindow.ShowDialog();
        }
    }
}
