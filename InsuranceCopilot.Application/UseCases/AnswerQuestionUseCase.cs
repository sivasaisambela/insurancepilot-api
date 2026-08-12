using InsuranceCopilot.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static InsuranceCopilot.Application.Dtos.PolicyDtos;

namespace InsuranceCopilot.Application.UseCases
{
    public class AnswerQuestionUseCase
    {
        private readonly ILlmService _llmService;
        private readonly IVectorStoreService _vectorStore;

        public AnswerQuestionUseCase(ILlmService llmService, IVectorStoreService vectorStore)
        {
            _llmService = llmService;
            _vectorStore = vectorStore;
        }

        public async Task<AskQuestionResponse> ExecuteAsync(AskQuestionRequest request)
        {
            // 1. Vectorize the user query
            var queryVector = await _llmService.GenerateEmbeddingAsync(request.Question);

            // 2. Retrieve Top-K context passages from Vector Store
            var relevantChunks = await _vectorStore.SearchSimilarAsync(queryVector, topK: 4, policyId: request.PolicyId);

            if (!relevantChunks.Any())
            {
                return new AskQuestionResponse(
                    "I couldn't find any relevant clauses in your policy document to answer this question.",
                    new List<CitationDto>()
                );
            }

            // 3. Synthesize grounded answer via LLM
            var answer = await _llmService.GenerateGroundedAnswerAsync(request.Question, relevantChunks);

            var citations = relevantChunks.Select(c => new CitationDto(
                ContentSnippet: c.Content.Length > 150 ? c.Content[..150] + "..." : c.Content,
                PageNumber: c.PageNumber
            )).ToList();

            return new AskQuestionResponse(answer, citations);
        }
    }
}
