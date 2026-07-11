using CrmEarlyBound;
using Microsoft.PowerPlatform.Dataverse.Client;
using Web2Lead.Models;

namespace Web2Lead.Services
{
    public class DataverseLeadService : IDataverseLeadService
    {
        private readonly Lazy<IOrganizationServiceAsync2> _serviceClient;
        private readonly ILogger<DataverseLeadService> _logger;

        public DataverseLeadService(Lazy<IOrganizationServiceAsync2> serviceClient, ILogger<DataverseLeadService> logger)
        {
            _serviceClient = serviceClient;
            _logger = logger;
        }

        public async Task<LeadSubmissionResponse> CreateLeadAsync(LeadSubmissionRequest request, CancellationToken cancellationToken)
        {
            var lead = new Lead
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                EMailAddress1 = request.Email,
                CompanyName = request.CompanyName,
                Description = request.InquiryDetails,
                IndustryCode = request.Sector.HasValue ? (Lead_IndustryCode)(int)request.Sector.Value : null
            };

            try
            {
                var leadId = await _serviceClient.Value.CreateAsync(lead, cancellationToken);
                return new LeadSubmissionResponse
                {
                    Success = true,
                    Message = "Lead created successfully.",
                    LeadId = leadId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reach Dataverse while creating a lead.");
                return new LeadSubmissionResponse
                {
                    Success = false,
                    Message = "Unable to reach the CRM system. Please try again later."
                };
            }
        }
    }
}
