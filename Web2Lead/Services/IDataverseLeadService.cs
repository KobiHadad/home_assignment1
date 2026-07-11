using Web2Lead.Models;

namespace Web2Lead.Services
{
    public interface IDataverseLeadService
    {
        Task<LeadSubmissionResponse> CreateLeadAsync(LeadSubmissionRequest request, CancellationToken cancellationToken);
    }
}
