namespace Web2Lead.Models
{
    public class LeadSubmissionResponse
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public Guid? LeadId { get; set; }
    }
}
