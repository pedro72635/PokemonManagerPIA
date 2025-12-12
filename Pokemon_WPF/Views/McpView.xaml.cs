using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Linq;
using System.Collections.Generic;
using Pokemon_WPF.Services;
using Pokemon_WPF; // For ChatMessageDto if using strict types

namespace Pokemon_WPF.Views
{
    // Helper View Model for Chat
    public class ChatMessageDisplay
    {
        public string Text { get; set; }
        public Brush TextColor { get; set; }
        public bool IsUser { get; set; }
        public HorizontalAlignment Alignment => IsUser ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        public Brush BgColor => IsUser ? (Brush)new SolidColorBrush(Color.FromRgb(220, 248, 198)) : Brushes.White;
        // WPF Brushes are different from MAUI Colors, keeping simple here
        // Actually lets match the dark theme: 
        // User: Primary (Red) ? No, maybe specific Green/Blue.
        // Let's use:
        // User: #007AFF (Secondary)
        // AI: #2C2C2E (Surface)
    }

    public partial class McpView : UserControl
    {
        public ObservableCollection<ChatMessageDisplay> ChatHistory { get; set; } = new ObservableCollection<ChatMessageDisplay>();

        public McpView()
        {
            InitializeComponent();
            ChatList.ItemsSource = ChatHistory;
            ChatHistory.Add(new ChatMessageDisplay 
            { 
                 Text = "Hola. Soy tu Agente Pokemon. Pregúntame algo.", 
                 TextColor = Brushes.Black, // If BG is white
                 IsUser = false 
            });
        }

        private void OnInputKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) OnSendClicked(null, null);
        }

        private async void OnSendClicked(object sender, RoutedEventArgs e)
        {
            var text = ChatInput.Text;
            if (string.IsNullOrWhiteSpace(text)) return;

            // Add User Message
            ChatHistory.Add(new ChatMessageDisplay 
            { 
                Text = text, 
                TextColor = Brushes.Black,
                IsUser = true
                // Override styling in XAML if checking properties there, 
                // but simpler for now implies using the binding.
                // I'll adjust the ViewModel property to return dynamic brushes
            });

            ChatInput.Text = "";
            Loader.Visibility = Visibility.Visible;
            ResultsGrid.ItemsSource = null;

            try
            {
                 var history = ChatHistory.Select(m => new ChatMessageDto 
                 { 
                     Role = m.IsUser ? "user" : "assistant", 
                     Content = m.Text 
                 }).ToList();

                 var result = await MainWindow.Instance.PokemonService.SendMessageToAiAsync(text, history);
                 
                 if (result != null)
                 {
                     ChatHistory.Add(new ChatMessageDisplay 
                     { 
                         Text = result.TextResponse, 
                         TextColor = Brushes.Black,
                         IsUser = false
                     });

                     if (result.Data != null)
                     {
                         ResultsGrid.ItemsSource = result.Data;
                     }
                 }
                 else
                 {
                     ChatHistory.Add(new ChatMessageDisplay { Text = "Error de conexión.", TextColor = Brushes.Red, IsUser = false });
                 }
            }
            catch (Exception ex)
            {
                 ChatHistory.Add(new ChatMessageDisplay { Text = ex.Message, TextColor = Brushes.Red, IsUser = false });
            }
            finally
            {
                Loader.Visibility = Visibility.Collapsed;
                // Scroll to bottom
                if (ChatList.Items.Count > 0)
                    ChatList.ScrollIntoView(ChatList.Items[ChatList.Items.Count - 1]);
            }
        }
    }
}
