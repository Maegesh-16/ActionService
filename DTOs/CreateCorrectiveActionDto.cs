using ActionService.API.Enums;

namespace ActionService.API.DTOs
{
    public class CreateCorrectiveActionDto
    {
        public int ObservationId { get; set; }
        public int AssignedToUserId { get; set; }
        public string ActionDescription { get; set; } = string.Empty;
        public string? RootCause { get; set; } // Optional - matches frontend
        public string? ExpectedOutcome { get; set; } // Optional - matches frontend
        public string DueDate { get; set; } = string.Empty; // Changed from DateOnly to string for JSON binding
    }
}
