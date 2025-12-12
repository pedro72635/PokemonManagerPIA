using System.Windows;
using Pokemon_WPF.Views;
using Pokemon_WPF.Services;

namespace Pokemon_WPF
{
    /// <summary>
    /// Ventana Principal de la aplicación WPF.
    /// Gestiona la navegación entre vistas (Master/Detail, MCP, Config) y el estado visual del Sidebar.
    /// </summary>
    public partial class MainWindow : Window
    {
        public static MainWindow Instance { get; private set; }
        public AuthService AuthService { get; private set; }
        public PokemonService PokemonService { get; private set; }

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;

            // Simulación simple de Contenedor DI para el frontend
            AuthService = new AuthService();
            PokemonService = new PokemonService(AuthService);

            // Iniciar en la vista de Login
            NavigateTo(new LoginView());
        }

        /// <summary>
        /// Cambia la vista principal mostrada en el ContentControl.
        /// </summary>
        public void NavigateTo(object view)
        {
            MainContent.Content = view;
            UpdateSidebarState(view);
        }

        /// <summary>
        /// Oculta el Sidebar si estamos en la vista de Login.
        /// </summary>
        private void UpdateSidebarState(object view)
        {
            if (view is LoginView)
            {
                Sidebar.Visibility = Visibility.Collapsed;
                SidebarColumn.Width = new GridLength(0);
            }
            else
            {
                Sidebar.Visibility = Visibility.Visible;
                SidebarColumn.Width = GridLength.Auto;
            }
        }

        private void NavigateToMaster(object sender, RoutedEventArgs e) => NavigateTo(new MasterView());
        private void NavigateToMcp(object sender, RoutedEventArgs e) => NavigateTo(new McpView());
        private void NavigateToConfig(object sender, RoutedEventArgs e) => NavigateTo(new ConfigView());

        private void Logout(object sender, RoutedEventArgs e)
        {
            // Cierre de sesión y retorno a Login
            NavigateTo(new LoginView());
        }
    }
}