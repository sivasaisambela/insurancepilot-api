using InsuranceCopilot.Domain.Entities;
using InsuranceCopilot.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;
using OpenAI.Embeddings;

namespace InsuranceCopilot.Infrastructure.Services
{
    public class OpenAiLlmService : ILlmService
    {
        private readonly EmbeddingClient _embeddingClient;
        private readonly ChatClient _chatClient;

        public OpenAiLlmService(IConfiguration config)
        {
            var apiKey = config["OpenAI:ApiKey"];
            _embeddingClient = new EmbeddingClient("text-embedding-3-small", apiKey);
            _chatClient = new ChatClient("gpt-4o-mini", apiKey);
        }

        public async Task<float[]> GenerateEmbeddingAsync(string text)
        {
            OpenAIEmbedding embedding = await _embeddingClient.GenerateEmbeddingAsync(text);
            return embedding.ToFloats().ToArray();
        }

        public async Task<string> GenerateGroundedAnswerAsync(string question, List<DocumentChunk> contexts)
        {
            var contextText = string.Join("\n---\n", contexts.Select(c => $"[Page {c.PageNumber}]: {c.Content}"));

            var prompt = $"""
            You are a strict Insurance Policy Q&A assistant.
            Answer the user's question relying ONLY on the context provided below.
            If the context does not contain enough information to answer, state clearly that the document does not cover it.
            Do NOT hallucinate or extrapolate beyond these facts.

            Context:
            {contextText}

            Question: {question}
            """;

            ChatCompletion completion = await _chatClient.CompleteChatAsync(prompt);
            return completion.Content[0].Text;
        }
    }
}
