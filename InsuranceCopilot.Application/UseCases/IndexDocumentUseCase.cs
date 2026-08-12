using InsuranceCopilot.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static InsuranceCopilot.Application.Dtos.PolicyDtos;
using Microsoft.AspNetCore.Http;

namespace InsuranceCopilot.Application.UseCases
{
    public class IndexDocumentUseCase
    {
        private readonly IDocumentExtractor _extractor;
        private readonly ILlmService _llmService;
        private readonly IVectorStoreService _vectorStore;

        public IndexDocumentUseCase(
            IDocumentExtractor extractor,
            ILlmService llmService,
            IVectorStoreService vectorStore)
        {
            _extractor = extractor;
            _llmService = llmService;
            _vectorStore = vectorStore;
        }

        public async Task<IndexDocumentResponse> ExecuteAsync(IFormFile file, string policyId)
        {
            using var stream = file.OpenReadStream();

            // 1. Extract text and split into logical chunks
            var chunks = await _extractor.ExtractAndChunkAsync(stream, file.FileName, policyId);

            // 2. Embed each chunk
            var embeddedChunks = new List<Domain.Entities.DocumentChunk>();
            foreach (var chunk in chunks)
            {
                var vector = await _llmService.GenerateEmbeddingAsync(chunk.Content);
                embeddedChunks.Add(chunk with { Vector = vector });
            }

            // 3. Store in Vector DB
            await _vectorStore.IndexChunksAsync(embeddedChunks);

            return new IndexDocumentResponse(policyId, embeddedChunks.Count, "Document processed successfully.");
        }
    }
}
