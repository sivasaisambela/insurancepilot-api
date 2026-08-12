using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Application.Dtos
{
    public class PolicyDtos
    {
        public record IndexDocumentRequest(IFormFile File, string PolicyId);
        public record IndexDocumentResponse(string PolicyId, int ChunksIndexed, string Message);

        public record AskQuestionRequest(string PolicyId, string Question);
        public record CitationDto(string ContentSnippet, int PageNumber);
        public record AskQuestionResponse(string Answer, List<CitationDto> Citations);
    }
}
