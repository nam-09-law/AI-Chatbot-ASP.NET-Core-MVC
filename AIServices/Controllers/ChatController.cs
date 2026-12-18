
using AIServices.Data;
using AIServices.Models;
using AIServices.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIServices.Controllers
{
    public class ChatController : Controller
    {
        private readonly IAIService _aiService;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatController> _logger;

        public ChatController(
            IAIService aiService,
            ApplicationDbContext context,
            ILogger<ChatController> logger)
        {
            _aiService = aiService;
            _context = context;
            _logger = logger;
        }


        [HttpGet]
        public async Task<IActionResult> Index(int? id)
        {
            var model = new ChatViewModel
            {
                Conversations = await _context.ChatConversations
                    .OrderByDescending(c => c.UpdatedAt)
                    .ToListAsync(),

                Messages = new List<ChatMessage>()
            };

            // New Chat: blank screen
            if (!id.HasValue)
            {
                model.SelectedConversationId = null;
                return View("Index", model);
            }

            // Existing Chat: load selected conversation
            var conversation = await _context.ChatConversations
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == id.Value);

            if (conversation == null)
                return NotFound();

            model.SelectedConversationId = conversation.Id;

            model.Messages = conversation.Messages
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.Id)
                .ToList();

            return View("Index", model);
        }


        [HttpGet]
        public async Task<IActionResult> NewChat()
        {
            var model = new ChatViewModel
            {
                SelectedConversationId = null,

                Messages = new List<ChatMessage>(),

                Conversations = await _context.ChatConversations
                    .OrderByDescending(c => c.UpdatedAt)
                    .ToListAsync()
            };

            return View("Index", model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index( string question,  int? conversationId)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return await LoadChatPage(
                    conversationId,
                    "Please enter your question.");
            }

            ChatConversation? conversation = null;

            try
            {
                // Load existing conversation or create a new one.
                if (conversationId.HasValue)
                {
                    conversation = await _context.ChatConversations
                        .FirstOrDefaultAsync(
                            c => c.Id == conversationId.Value);

                    if (conversation == null)
                        return NotFound();
                }
                else
                {
                    conversation = new ChatConversation
                    {
                        Title = question.Length > 50
                            ? question[..50] + "..."
                            : question,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    _context.ChatConversations.Add(conversation);
                    await _context.SaveChangesAsync();

                    conversationId = conversation.Id;
                }

                // Save the user's question.
                var userMessage = new ChatMessage
                {
                    ConversationId = conversation.Id,
                    Role = "user",
                    Content = question.Trim(),
                    CreatedAt = DateTime.UtcNow
                };

                _context.ChatMessages.Add(userMessage);
                await _context.SaveChangesAsync();

                // Load conversation history, including this question.
                var conversationMessages =
                    await _context.ChatMessages
                        .Where(m => m.ConversationId == conversation.Id)
                        .OrderBy(m => m.CreatedAt)
                        .ThenBy(m => m.Id)
                        .ToListAsync();

                // Keep the latest 30 messages as context.
                var history = conversationMessages
                    .TakeLast(30)
                    .ToList();

                // Generate the AI response using conversation history.
                var aiResponse =
                    await _aiService.GetResponseAsync(history);

                // Save the AI response.
                var assistantMessage = new ChatMessage
                {
                    ConversationId = conversation.Id,
                    Role = "assistant",
                    Content = aiResponse,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ChatMessages.Add(assistantMessage);

                conversation.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return RedirectToAction(
                    nameof(Index),
                    new { id = conversation.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error generating AI response for conversation {Id}",
                    conversationId);

                return await LoadChatPage(
                    conversationId,
                    "Unable to generate a response right now. " +
                    "Please check your AI configuration and try again.");
            }
        }

        private async Task<IActionResult> LoadChatPage( int? conversationId ,  string error)
        {
            var model = new ChatViewModel
            {
                Error = error,
                Conversations = await _context.ChatConversations
                    .OrderByDescending(c => c.UpdatedAt)
                    .ToListAsync()
            };

            if (conversationId.HasValue)
            {
                var conversation = await _context.ChatConversations
                    .Include(c => c.Messages)
                    .FirstOrDefaultAsync(
                        c => c.Id == conversationId.Value);

                if (conversation != null)
                {
                    model.SelectedConversationId = conversation.Id;

                    model.Messages = conversation.Messages
                        .OrderBy(m => m.CreatedAt)
                        .ThenBy(m => m.Id)
                        .ToList();
                }
            }

            return View("Index", model);
        }
    }
}
