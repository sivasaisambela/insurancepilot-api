using InsuranceCopilot.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Domain.Interfaces
{
    public interface IVectorStoreService
    {
        Task IndexChunksAsync(IEnumerable<DocumentChunk> chunks);
        Task<List<DocumentChunk>> SearchSimilarAsync(float[] queryVector, int topK, string? policyId = null);
    }
}
