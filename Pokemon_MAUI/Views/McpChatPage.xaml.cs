
using Pokemon_MAUI.Services;
using Pokemon_Core.Entities;
using System.Collections.ObjectModel;

namespace Pokemon_MAUI.Views
{
    public class ChatMessage
    {
        public string Text { get; set; }
        public Color TextColor { get; set; }
        public bool IsUser { get; set; }
        public bool IsAi => !IsUser;

        public LayoutOptions Alignment => IsUser ? LayoutOptions.End : LayoutOptions.Start;
        public Color BgColor => IsUser ? Color.FromArgb("#DCF8C6") : Colors.White; // WhatsApp-like green for user, White for AI
        // Or Pokemon style:
        // public Color BgColor => IsUser ? Color.FromArgb("#FFDE00") : Colors.White; 
    }

    public partial class McpChatPage : ContentPage
    {
        private readonly PokemonService _pokemonService;
        
        public ObservableCollection<ChatMessage> ChatMessages { get; set; } = new();
        public ObservableCollection<object> DataResults { get; set; } = new();
        
        public Command SendCommand { get; }

        public McpChatPage()
        {
            InitializeComponent();
            _pokemonService = MauiProgram.Services.GetService<PokemonService>();
            
            SendCommand = new Command(() => OnSendClicked(null, null));
            
            BindingContext = this;
            
            // Initial Welcome
            ChatMessages.Add(new ChatMessage { Text = "Hola. Soy tu Agente Pokemon. Pregúntame algo.", TextColor = Colors.Black, IsUser = false });
        }

        private async void OnSendClicked(object sender, EventArgs e)
        {
            var text = ChatInput.Text;
            if (string.IsNullOrWhiteSpace(text)) return;

            // Add User Message
            ChatMessages.Add(new ChatMessage 
            { 
                Text = text, 
                TextColor = Colors.Black, 
                IsUser = true 
            });
            
            ChatInput.Text = "";
            AiLoader.IsVisible = true;
            AiLoader.IsRunning = true;

            try
            {
                // Prepare History (Take last 10 messages for context)
                var history = ChatMessages
                    .Where(m => !string.IsNullOrEmpty(m.Text)) // Skip empty
                    .Skip(Math.Max(0, ChatMessages.Count - 10)) // Last 10
                    .Select(m => new ChatMessageDto 
                    { 
                        Role = m.IsUser ? "user" : "assistant", 
                        Content = m.Text 
                    })
                    .ToList();

                var result = await _pokemonService.SendMessageToAiAsync(text, history);

                if (result != null)
                {
                    // Add AI Text Response
                    ChatMessages.Add(new ChatMessage { Text = result.TextResponse, TextColor = Colors.Black, IsUser = false });

                    // Update Data Panel
                    DataResults.Clear();
                    if (result.Data != null)
                    {
                        foreach (var item in result.Data) DataResults.Add(item);
                    }
                }
                else
                {
                     ChatMessages.Add(new ChatMessage { Text = "Error: Sin respuesta del servidor.", TextColor = Colors.Red, IsUser = false });
                }
            }
            catch (Exception ex)
            {
                ChatMessages.Add(new ChatMessage { Text = $"Error: {ex.Message}", TextColor = Colors.Red, IsUser = false });
            }
            finally
            {
                AiLoader.IsRunning = false;
                AiLoader.IsVisible = false;
            }
        }
    }
}
