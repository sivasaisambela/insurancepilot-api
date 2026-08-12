using InsuranceCopilot.Domain.Entities;
using InsuranceCopilot.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Infrastructure.Services
{
    public class GoogleLlmService : ILlmService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _embeddingModel;
        private readonly string _chatModel;

        public GoogleLlmService(IConfiguration config, HttpClient httpClient)
        {
            _httpClient = httpClient;
            _apiKey = config["GoogleAI:ApiKey"] ?? throw new InvalidOperationException("GoogleAI:ApiKey is missing.");

            // Default fallback to text-embedding-004 if not present in appsettings
            _embeddingModel = config["GoogleAI:EmbeddingModel"] ?? "text-embedding-004";
            _chatModel = config["GoogleAI:ChatModel"] ?? "gemini-1.5-flash";
        }

        public async Task<float[]> GenerateEmbeddingAsync(string text)
        {
            // Google Gemini embedContent REST endpoint format:
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_embeddingModel}:embedContent?key={_apiKey}";

            var payload = new
            {
                model = $"models/{_embeddingModel}",
                content = new
                {
                    parts = new[] { new { text = text } }
                }
            };

            var response = await _httpClient.PostAsJsonAsync(url, payload);

            // Throws exception with status code if not 200 OK
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<GeminiEmbeddingResult>();
            return result?.Embedding?.Values ?? Array.Empty<float>();
        }

        public async Task<string> GenerateGroundedAnswerAsync(string question, List<DocumentChunk> contexts)
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_chatModel}:generateContent?key={_apiKey}";
            var contextText = string.Join("\n---\n", contexts.Select(c => $"[Page {c.PageNumber}]: {c.Content}"));

            var prompt = $"""
            You are an expert Insurance Policy Q&A Assistant.
            Answer the user's question strictly relying ONLY on the policy context provided below.

            Grounding Rules:
            1. Rely ONLY on facts stated directly in the context below.
            2. If the answer cannot be found, clearly state: "The provided policy document does not contain this information."
            3. Do NOT make assumptions or hallucinate.

            Context:
            {contextText}

            Question: {question}
            """;

            var payload = new
            {
                contents = new[]
                {
                new { parts = new[] { new { text = prompt } } }
            }
            };

            var response = await _httpClient.PostAsJsonAsync(url, payload);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<GeminiChatResult>();
            return result?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text
                   ?? "Unable to generate an answer.";
        }
    }

    // JSON Deserialization DTOs
    public class GeminiEmbeddingResult { public GeminiEmbeddingData? Embedding { get; set; } }
    public class GeminiEmbeddingData { public float[]? Values { get; set; } }
    public class GeminiChatResult { public List<GeminiCandidate>? Candidates { get; set; } }
    public class GeminiCandidate { public GeminiContent? Content { get; set; } }
    public class GeminiContent { public List<GeminiPart>? Parts { get; set; } }
    public class GeminiPart { public string? Text { get; set; } }
}
