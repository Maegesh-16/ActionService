using ActionService.API.Enums;

namespace ActionService.API.DTOs
{
    public class UpdateCorrectiveActionDto
    {
        public string? ActionDescription { get; set; }
        public string? RootCause { get; set; }
        public string? ExpectedOutcome { get; set; }
        public string? DueDate { get; set; } // Changed from DateOnly? to string? for JSON binding
        public ActionStatus? Status { get; set; }
    }
}
