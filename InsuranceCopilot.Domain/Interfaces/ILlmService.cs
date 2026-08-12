using InsuranceCopilot.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Domain.Interfaces
{
    public interface ILlmService
    {
        Task<float[]> GenerateEmbeddingAsync(string text);
        Task<string> GenerateGroundedAnswerAsync(string question, List<DocumentChunk> contexts);
    }
}
