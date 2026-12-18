
using System.Collections.Generic;

namespace AIServices.Models
{
    public class ChatViewModel
    {
        public List<ChatConversation> Conversations { get; set; }
            = new List<ChatConversation>();

        public List<ChatMessage> Messages { get; set; }
            = new List<ChatMessage>();

        public int? SelectedConversationId { get; set; }

        public string? Error { get; set; }
    }
}
