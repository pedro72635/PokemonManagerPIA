using Pokemon_MAUI.Services;

namespace Pokemon_MAUI.Views;

public partial class RegisterPage : ContentPage
{
    private readonly AuthService _authService;

	public RegisterPage()
	{
		InitializeComponent();
        _authService = MauiProgram.Services.GetService<AuthService>();
	}

    private async void OnDoRegisterClicked(object sender, EventArgs e)
    {
        RegStatusLabel.Text = "Procesando...";
        RegStatusLabel.TextColor = Colors.White;

        string user = RegUserEntry.Text;
        string pass = RegPassEntry.Text;

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            RegStatusLabel.Text = "Campos vacíos.";
            RegStatusLabel.TextColor = Colors.Orange;
            return;
        }

        string role = RolePicker.SelectedItem?.ToString() ?? "User";

        var result = await _authService.RegisterAsync(user, pass, role);

        if (result.Success)
        {
            RegStatusLabel.Text = "¡Cuenta Creada! Volviendo...";
            RegStatusLabel.TextColor = Colors.LightGreen;
            await Task.Delay(1000);
            await Navigation.PopAsync(); // Go back to Login
        }
        else
        {
            RegStatusLabel.Text = !string.IsNullOrEmpty(result.Message) ? result.Message : "Error al registrar.";
            RegStatusLabel.TextColor = Colors.Red;
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
