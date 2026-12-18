
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AIServices.Models;
using Microsoft.Extensions.Options;

namespace AIServices.Services
{
    public class AIService : IAIService
    {
        private readonly HttpClient _httpClient;
        private readonly OpenAISettings _settings;

        public AIService(
            HttpClient httpClient,
            IOptions<OpenAISettings> settings)
        {
            _httpClient = httpClient;
            _settings = settings.Value;

            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
                throw new InvalidOperationException(
                    "OpenAI API Key is missing.");

            if (string.IsNullOrWhiteSpace(_settings.ApiUrl))
                throw new InvalidOperationException(
                    "OpenAI API URL is missing.");

            if (string.IsNullOrWhiteSpace(_settings.Model))
                throw new InvalidOperationException(
                    "OpenAI Model is missing.");

            if (!Uri.TryCreate(
                _settings.ApiUrl,
                UriKind.Absolute,
                out _))
            {
                throw new InvalidOperationException(
                    "Invalid OpenAI API URL.");
            }
        }

        public async Task<string> GetResponseAsync(
            IReadOnlyList<ChatMessage> messages)
        {
            if (messages == null || messages.Count == 0)
            {
                throw new ArgumentException(
                    "Conversation messages cannot be empty.");
            }

            var apiMessages = new List<object>
            {
                new
                {
                    role = "system",
                    content = """
                    You are a helpful and professional AI Assistant.

                    Answer questions clearly and accurately.

                    Follow these formatting rules:
                    - Use headings for different sections.
                    - Use bullet points for explanations.
                    - Use numbered steps for procedures.
                    - Use Markdown tables when comparing information.
                    - Put programming code inside fenced code blocks.
                    - Explain code in simple language when requested.
                    - For emails, applications and letters, provide
                      complete professional drafts.
                    - For diagrams, provide Mermaid diagram code
                      when suitable.
                    - Do not claim to have generated an image or file
                      unless that operation actually happened.
                    """
                }
            };

            foreach (var message in messages)
            {
                if (message.Role != "user" &&
                    message.Role != "assistant")
                {
                    continue;
                }

                apiMessages.Add(new
                {
                    role = message.Role,
                    content = message.Content
                });
            }

            var requestData = new
            {
                model = _settings.Model,
                messages = apiMessages
            };

            string json = JsonSerializer.Serialize(requestData);

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _settings.ApiUrl);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    _settings.ApiKey);

            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));

            request.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response = await _httpClient.SendAsync(request);

            string responseText =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // Do not display the complete API response or
                // configuration details directly to the user.
                throw new HttpRequestException(
                    $"AI service request failed with status code " +
                    $"{(int)response.StatusCode}.");
            }

            using var document = JsonDocument.Parse(responseText);

            if (!document.RootElement.TryGetProperty(
                "choices", out var choices) ||
                choices.GetArrayLength() == 0)
            {
                throw new InvalidOperationException(
                    "The AI service returned no answer.");
            }

            var answer = choices[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(answer))
            {
                throw new InvalidOperationException(
                    "The AI service returned an empty answer.");
            }

            return answer;
        }
    }
}
