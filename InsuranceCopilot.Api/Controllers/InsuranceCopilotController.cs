using InsuranceCopilot.Application.Dtos;
using InsuranceCopilot.Application.UseCases;
using Microsoft.AspNetCore.Mvc;
using static InsuranceCopilot.Application.Dtos.PolicyDtos;

namespace InsuranceCopilot.Api.Controllers
{   

    [ApiController]
    [Route("api/[controller]")]
    public class InsuranceCopilotController : ControllerBase
    {
        private readonly IndexDocumentUseCase _indexUseCase;
        private readonly AnswerQuestionUseCase _answerUseCase;

        public InsuranceCopilotController(
            IndexDocumentUseCase indexUseCase,
            AnswerQuestionUseCase answerUseCase)
        {
            _indexUseCase = indexUseCase;
            _answerUseCase = answerUseCase;
        }

        /// <summary>
        /// Uploads and indexes an insurance policy document (PDF/DOC).
        /// </summary>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(IndexDocumentResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UploadPolicy([FromForm] UploadPolicyRequest request)
        {
            if (request.File == null || request.File.Length == 0)
                return BadRequest(new { error = "Please provide a valid document file." });

            if (string.IsNullOrWhiteSpace(request.PolicyId))
                return BadRequest(new { error = "A valid policyId is required." });

            var result = await _indexUseCase.ExecuteAsync(request.File, request.PolicyId);
            return Ok(result);
        }

        /// <summary>
        /// Answers natural language questions based on indexed policy context.
        /// </summary>
        [HttpPost("ask")]
        [ProducesResponseType(typeof(AskQuestionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AskQuestion([FromBody] AskQuestionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest(new { error = "Question cannot be empty." });

            var response = await _answerUseCase.ExecuteAsync(request);
            return Ok(response);
        }
    }
}
