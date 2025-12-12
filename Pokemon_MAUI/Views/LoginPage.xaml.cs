using Pokemon_MAUI.Services;

namespace Pokemon_MAUI.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly AuthService _authService;

        public LoginPage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UserEntry.Text) || string.IsNullOrWhiteSpace(PassEntry.Text))
            {
                await DisplayAlert("Error", "Campos vacíos", "OK");
                return;
            }

            bool success = await _authService.LoginAsync(UserEntry.Text, PassEntry.Text);
            if (success)
            {
                // Navigate to Main Shell
                Application.Current.MainPage = new AppShell();
            }
            else
            {
                StatusLabel.Text = "Credenciales incorrectas o API caída.";
            }
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
             // Navigate to Register Page
             await Navigation.PushAsync(new RegisterPage());
        }
    }
}
