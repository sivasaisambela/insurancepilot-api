using InsuranceCopilot.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Domain.Interfaces
{
    public interface IDocumentExtractor
    {
        Task<List<DocumentChunk>> ExtractAndChunkAsync(Stream fileStream, string fileName, string policyId);
    }
}
