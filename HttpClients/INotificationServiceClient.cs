namespace ActionService.API.HttpClients
{
    public interface INotificationServiceClient
    {
        Task SendActionAssignedNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription, 
            DateTime dueDate,
            string? auditName = null);
        Task SendClosureRequestNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription,
            string employeeName);
        Task SendClosureApprovedNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription,
            string approverName);
        Task SendClosureRejectedNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription,
            string rejectorName,
            string? comments = null);
    }
}
