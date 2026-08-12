using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceCopilot.Application.Dtos
{
    public class UploadPolicyRequest
    {
        public required IFormFile File { get; set; }
        public required string PolicyId { get; set; }
    }
}
