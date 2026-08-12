using InsuranceCopilot.Domain.Entities;
using InsuranceCopilot.Domain.Interfaces;
using InsuranceCopilot.Domain.Entities;
using InsuranceCopilot.Domain.Interfaces;
using UglyToad.PdfPig;
using Grpc.Core;
using static System.Formats.Asn1.AsnWriter;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Xml;
using System;

namespace InsuranceCopilot.Infrastructure.Services
{
    public class PdfExtractorService : IDocumentExtractor
    {
        private const int ChunkSizeWords = 200;
        private const int OverlapWords = 30;

        public Task<List<DocumentChunk>> ExtractAndChunkAsync(Stream fileStream, string fileName, string policyId)
        {
            var chunks = new List<DocumentChunk>();

            // Open the PDF stream using PdfPig
            using var pdfDocument = PdfDocument.Open(fileStream);

            foreach (var page in pdfDocument.GetPages())
            {
                var text = page.Text;
                if (string.IsNullOrWhiteSpace(text)) continue;

                // Chunk the text extracted from each page
                var pageChunks = ChunkText(text, page.Number, policyId);
                chunks.AddRange(pageChunks);
            }

            return Task.FromResult(chunks);
        }
        /// <summary>
        /// Purpose: Implements word-based sliding window text chunking for policy document indexing in RAG pipelines.

        //Context Preservation: Uses a configurable window size(ChunkSizeWords, e.g., 200) with a step overlap(OverlapWords, e.g., 30) to prevent context loss at chunk boundaries(e.g., split sentences or fragmented clauses across chunks).

// Metadata Tagging: Generates a unique ChunkId(GUID) and tags each chunk with PolicyId and PageNumber to facilitate precise vector store filtering and citation generation in the LLM response.
        /// </summary>
        /// <param name="text"></param>
        /// <param name="pageNumber"></param>
        /// <param name="policyId"></param>
        /// <returns></returns>
        private static List<DocumentChunk> ChunkText(string text, int pageNumber, string policyId)
        {
            var words = text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var chunks = new List<DocumentChunk>();

            int step = ChunkSizeWords - OverlapWords;
            for (int i = 0; i < words.Length; i += step)
            {
                var segment = words.Skip(i).Take(ChunkSizeWords);
                var content = string.Join(" ", segment);

                if (!string.IsNullOrWhiteSpace(content))
                {
                    chunks.Add(new DocumentChunk(
                        ChunkId: Guid.NewGuid().ToString("N"),
                        PolicyId: policyId,
                        Content: content,
                        PageNumber: pageNumber
                    ));
                }

                if (i + ChunkSizeWords >= words.Length) break;
            }

            return chunks;
        }
    }
}
