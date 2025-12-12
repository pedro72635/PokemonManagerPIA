using Pokemon_MAUI.Views;

namespace Pokemon_MAUI
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Force Dark Mode ("Poké-Tech" Theme)
            UserAppTheme = AppTheme.Dark;
            
            // Start with Config Page to select Persistence Mode
            var configPage = MauiProgram.Services.GetService<ConfigPage>();
            MainPage = new NavigationPage(configPage);
        }
    }
}