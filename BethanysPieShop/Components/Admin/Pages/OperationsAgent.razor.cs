using BethanysPieShop.Contracts.Services;
using BethanysPieShop.Model;
using Microsoft.AspNetCore.Components;

namespace BethanysPieShop.Components.Admin.Pages
{
    public partial class OperationsAgent
    {
        private string _conversationId = Guid.NewGuid().ToString();

        [Inject]
        public IOperationsAgentService OperationsAgentService { get; set; } = default!;

        protected string Prompt { get; set; } = string.Empty;
        protected bool UseKnowledgeTools { get; set; } = true;
        protected bool EnableGuardrails { get; set; } = true;
        protected bool IsRunning { get; set; }
        protected List<ChatMessageViewModel> Messages { get; set; } = [];

        protected async Task AskAgent()
        {
            string prompt = Prompt.Trim();

            if (string.IsNullOrWhiteSpace(prompt))
            {
                return;
            }

            Prompt = string.Empty;
            IsRunning = true;

            Messages.Add(new ChatMessageViewModel("Staff", prompt));
            ChatMessageViewModel agentMessage = new("Operations Agent", string.Empty);
            Messages.Add(agentMessage);

            OperationsAgentRequest request = new(_conversationId, prompt, UseKnowledgeTools, EnableGuardrails);

            await foreach (string update in OperationsAgentService.StreamResponseAsync(request))
            {
                agentMessage.Content += update;
                StateHasChanged();
            }

            IsRunning = false;
        }

        protected void UsePrompt(string prompt)
        {
            Prompt = prompt;
        }

        protected void ClearConversation()
        {
            _conversationId = Guid.NewGuid().ToString();
            Messages.Clear();
            Prompt = string.Empty;
        }

        protected sealed class ChatMessageViewModel
        {
            public ChatMessageViewModel(string author, string content)
            {
                Author = author;
                Content = content;
            }

            public string Author { get; }
            public string Content { get; set; }
        }
    }
}
