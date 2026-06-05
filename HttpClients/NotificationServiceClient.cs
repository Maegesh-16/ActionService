using System.Text;
using System.Text.Json;

namespace ActionService.API.HttpClients
{
    public class NotificationServiceClient : INotificationServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<NotificationServiceClient> _logger;

        public NotificationServiceClient(HttpClient httpClient, ILogger<NotificationServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task SendActionAssignedNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription, 
            DateTime dueDate,
            string? auditName = null)
        {
            try
            {
                var dueDateString = dueDate.ToString("MMM dd, yyyy");
                var message = $"You have been assigned a new corrective action: {actionDescription}. Due date: {dueDateString}";
                
                if (!string.IsNullOrEmpty(auditName))
                {
                    message += $" (Audit: {auditName})";
                }

                var payload = new
                {
                    RecipientUserId = recipientUserId,
                    Title = "Corrective Action Assigned",
                    Type = 4, // ActionAssigned
                    EntityType = 2, // Action
                    EntityId = actionId,
                    Message = message
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("api/notification", content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("NotificationService returned {StatusCode} when sending ActionAssigned notification for ActionId: {ActionId}",
                        response.StatusCode, actionId);
                }
                else
                {
                    _logger.LogInformation("ActionAssigned notification sent successfully to UserId: {UserId} for ActionId: {ActionId}",
                        recipientUserId, actionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send ActionAssigned notification for ActionId: {ActionId}", actionId);
            }
        }

        public async Task SendClosureRequestNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription,
            string employeeName)
        {
            try
            {
                var payload = new
                {
                    RecipientUserId = recipientUserId,
                    Title = "Closure Approval Requested",
                    Type = 0, // ApprovalRequested
                    EntityType = 2, // Action
                    EntityId = actionId,
                    Message = $"{employeeName} has requested closure approval for corrective action #{actionId}: {actionDescription}"
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("api/notification", content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("NotificationService returned {StatusCode} when sending closure request notification for ActionId: {ActionId}",
                        response.StatusCode, actionId);
                }
                else
                {
                    _logger.LogInformation("Closure request notification sent successfully to UserId: {UserId} for ActionId: {ActionId}",
                        recipientUserId, actionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send closure request notification for ActionId: {ActionId}", actionId);
            }
        }

        public async Task SendClosureApprovedNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription,
            string approverName)
        {
            try
            {
                var payload = new
                {
                    RecipientUserId = recipientUserId,
                    Title = "Closure Approved",
                    Type = 1, // ApprovalApproved
                    EntityType = 2, // Action
                    EntityId = actionId,
                    Message = $"{approverName} has approved the closure of corrective action #{actionId}: {actionDescription}"
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("api/notification", content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("NotificationService returned {StatusCode} when sending closure approved notification for ActionId: {ActionId}",
                        response.StatusCode, actionId);
                }
                else
                {
                    _logger.LogInformation("Closure approved notification sent successfully to UserId: {UserId} for ActionId: {ActionId}",
                        recipientUserId, actionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send closure approved notification for ActionId: {ActionId}", actionId);
            }
        }

        public async Task SendClosureRejectedNotificationAsync(
            int recipientUserId, 
            int actionId, 
            string actionDescription,
            string rejectorName,
            string? comments = null)
        {
            try
            {
                var message = $"{rejectorName} has rejected the closure of corrective action #{actionId}: {actionDescription}";
                if (!string.IsNullOrEmpty(comments))
                {
                    message += $". Reason: {comments}";
                }

                var payload = new
                {
                    RecipientUserId = recipientUserId,
                    Title = "Closure Rejected",
                    Type = 2, // ApprovalRejected
                    EntityType = 2, // Action
                    EntityId = actionId,
                    Message = message
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("api/notification", content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("NotificationService returned {StatusCode} when sending closure rejected notification for ActionId: {ActionId}",
                        response.StatusCode, actionId);
                }
                else
                {
                    _logger.LogInformation("Closure rejected notification sent successfully to UserId: {UserId} for ActionId: {ActionId}",
                        recipientUserId, actionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send closure rejected notification for ActionId: {ActionId}", actionId);
            }
        }
    }
}
