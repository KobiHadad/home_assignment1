using Microsoft.AspNetCore.Mvc;
using Web2Lead.Models;
using Web2Lead.Services;

namespace Web2Lead.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LeadsController : ControllerBase
    {
        private readonly IDataverseLeadService _leadService;

        public LeadsController(IDataverseLeadService leadService)
        {
            _leadService = leadService;
        }

        /// <summary>
        /// Receives a lead submission from an external form and creates a Lead in Dataverse.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(LeadSubmissionResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(LeadSubmissionResponse), StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> Create([FromBody] LeadSubmissionRequest request, CancellationToken cancellationToken)
        {
            var result = await _leadService.CreateLeadAsync(request, cancellationToken);

            if (!result.Success)
            {
                return StatusCode(StatusCodes.Status502BadGateway, result);
            }

            return CreatedAtAction(nameof(Create), new { id = result.LeadId }, result);
        }
    }
}
