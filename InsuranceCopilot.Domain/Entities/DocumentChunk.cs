using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Domain.Entities
{
    public record DocumentChunk(
     string ChunkId,
     string PolicyId,
     string Content,
     int PageNumber,
     float[]? Vector = null,
     Dictionary<string, string>? Metadata = null
 );
}
