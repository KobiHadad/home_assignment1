using System.ComponentModel.DataAnnotations;

namespace Web2Lead.Models
{
    public class LeadSubmissionRequest
    {
        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public string? CompanyName { get; set; }

        public LeadSector? Sector { get; set; }

        public string? InquiryDetails { get; set; }
    }
}
