using ActionService.API.DTOs;
using ActionService.API.Enums;
using ActionService.API.HttpClients;
using ActionService.API.Models;
using ActionService.API.Repositories;

namespace ActionService.API.Services
{
    public class CorrectiveActionService : ICorrectiveActionService
    {
        private readonly ICorrectiveActionRepository _repository;
        private readonly ILogger<CorrectiveActionService> _logger;
        private readonly IApprovalServiceClient _approvalServiceClient;
        private readonly INotificationServiceClient _notificationServiceClient;
        private readonly IUserServiceClient _userServiceClient;

        public CorrectiveActionService(
            ICorrectiveActionRepository repository,
            ILogger<CorrectiveActionService> logger,
            IApprovalServiceClient approvalServiceClient,
            INotificationServiceClient notificationServiceClient,
            IUserServiceClient userServiceClient)
        {
            _repository = repository;
            _logger = logger;
            _approvalServiceClient = approvalServiceClient;
            _notificationServiceClient = notificationServiceClient;
            _userServiceClient = userServiceClient;
        }

        public async Task<IEnumerable<CorrectiveActionResponseDto>> GetAllActionsAsync()
        {
            var actions = await _repository.GetAllAsync();
            return actions.Select(MapToResponseDto);
        }

        public async Task<CorrectiveActionResponseDto?> GetActionByIdAsync(int actionId)
        {
            var action = await _repository.GetByIdAsync(actionId);
            return action == null ? null : MapToResponseDto(action);
        }

        public async Task<IEnumerable<CorrectiveActionResponseDto>> GetActionsByObservationIdAsync(int observationId)
        {
            var actions = await _repository.GetByObservationIdAsync(observationId);
            return actions.Select(MapToResponseDto);
        }

        public async Task<IEnumerable<CorrectiveActionResponseDto>> GetActionsByAssignedUserIdAsync(int userId)
        {
            var actions = await _repository.GetByAssignedUserIdAsync(userId);
            return actions.Select(MapToResponseDto);
        }

        public async Task<CorrectiveActionResponseDto> CreateActionAsync(CreateCorrectiveActionDto dto)
        {
            try
            {
                _logger.LogInformation("Creating corrective action. ObservationId: {ObservationId}, AssignedTo: {AssignedTo}, DueDate: {DueDate}",
                    dto.ObservationId, dto.AssignedToUserId, dto.DueDate);
                
                // var observation = await _observationServiceClient.GetObservationAsync(dto.ObservationId);
                // if (observation == null) throw new ArgumentException("Observation not found");
                _logger.LogWarning("[DUMMY] Skipping ObservationId validation for ObservationId: {ObservationId}. " +
                    "Replace with actual ObservationService API call.", dto.ObservationId);
                
                // var user = await _userServiceClient.GetUserAsync(dto.AssignedToUserId);
                // if (user == null) throw new ArgumentException("User not found");
                _logger.LogWarning("[DUMMY] Skipping AssignedToUserId validation for UserId: {UserId}. " +
                    "Replace with actual UserService API call.", dto.AssignedToUserId);
                // =======================================================================

                // Parse the date string to DateOnly - handle multiple formats
                DateOnly dueDate;
                if (!DateOnly.TryParse(dto.DueDate, out dueDate))
                {
                    // Try parsing as DateTime first, then convert to DateOnly
                    if (DateTime.TryParse(dto.DueDate, out var dateTime))
                    {
                        dueDate = DateOnly.FromDateTime(dateTime);
                    }
                    else
                    {
                        _logger.LogError("Failed to parse DueDate: {DueDate}", dto.DueDate);
                        throw new ArgumentException($"Invalid date format for DueDate: {dto.DueDate}. Expected format: YYYY-MM-DD");
                    }
                }

                var action = new CorrectiveAction
            {
                ObservationId = dto.ObservationId,
                AssignedToUserId = dto.AssignedToUserId,
                ActionDescription = dto.ActionDescription,
                RootCause = dto.RootCause, // Store as-is (can be null)
                ExpectedOutcome = dto.ExpectedOutcome, // Store as-is (can be null)
                DueDate = dueDate,
                Status = ActionStatus.Open,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _repository.CreateAsync(action);

                _logger.LogInformation("Corrective action created successfully. ActionId: {ActionId}", created.ActionId);

                // Notify assigned employee with detailed information
                await _notificationServiceClient.SendActionAssignedNotificationAsync(
                    dto.AssignedToUserId, 
                    created.ActionId, 
                    action.ActionDescription,
                    action.DueDate.ToDateTime(TimeOnly.MinValue));

                return MapToResponseDto(created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating corrective action. ObservationId: {ObservationId}, AssignedTo: {AssignedTo}",
                    dto.ObservationId, dto.AssignedToUserId);
                throw;
            }
        }

        public async Task<CorrectiveActionResponseDto?> UpdateActionAsync(int actionId, UpdateCorrectiveActionDto dto)
        {
            var action = await _repository.GetByIdAsync(actionId);
            if (action == null) return null;

            if (action.Status == ActionStatus.Closed)
            {
                throw new InvalidOperationException("Cannot update a closed corrective action.");
            }

            // Track changes for history
            if (dto.ActionDescription != null && dto.ActionDescription != action.ActionDescription)
            {
                await TrackChange(actionId, nameof(action.ActionDescription), action.ActionDescription, dto.ActionDescription);
                action.ActionDescription = dto.ActionDescription;
            }

            if (dto.RootCause != null && dto.RootCause != action.RootCause)
            {
                await TrackChange(actionId, nameof(action.RootCause), action.RootCause ?? string.Empty, dto.RootCause);
                action.RootCause = dto.RootCause;
            }

            if (dto.ExpectedOutcome != null && dto.ExpectedOutcome != action.ExpectedOutcome)
            {
                await TrackChange(actionId, nameof(action.ExpectedOutcome), action.ExpectedOutcome ?? string.Empty, dto.ExpectedOutcome);
                action.ExpectedOutcome = dto.ExpectedOutcome;
            }

            if (dto.DueDate != null)
            {
                if (!DateOnly.TryParse(dto.DueDate, out var newDueDate))
                {
                    throw new ArgumentException($"Invalid date format for DueDate: {dto.DueDate}");
                }
                
                if (newDueDate != action.DueDate)
                {
                    await TrackChange(actionId, nameof(action.DueDate), action.DueDate.ToString(), newDueDate.ToString());
                    action.DueDate = newDueDate;
                }
            }

            if (dto.Status.HasValue && dto.Status.Value != action.Status)
            {
                ValidateStatusTransition(action.Status, dto.Status.Value);
                await TrackChange(actionId, nameof(action.Status), action.Status.ToString(), dto.Status.Value.ToString());
                action.Status = dto.Status.Value;
            }

            await _repository.UpdateAsync(action);
            return MapToResponseDto(action);
        }

        public async Task<bool> RequestClosureAsync(int actionId)
        {
            var action = await _repository.GetByIdAsync(actionId);
            if (action == null) return false;

            if (action.Status != ActionStatus.InProgress)
            {
                throw new InvalidOperationException("Only actions with 'InProgress' status can request closure.");
            }

            // Update action status first (core functionality should not depend on external services)
            await TrackChange(actionId, nameof(action.Status), action.Status.ToString(), ActionStatus.ClosureRequested.ToString());
            action.Status = ActionStatus.ClosureRequested;
            await _repository.UpdateAsync(action);

            // Try to get employee details and create approval/notification (non-blocking)
            try
            {
                var employee = await _userServiceClient.GetUserAsync(action.AssignedToUserId);
                if (employee == null)
                {
                    _logger.LogWarning("Cannot find employee with UserId: {UserId} for ActionId: {ActionId}. Approval and notification skipped.", 
                        action.AssignedToUserId, actionId);
                    return true; // Status updated successfully, but approval/notification failed
                }

                if (!employee.DepartmentId.HasValue)
                {
                    _logger.LogWarning("Employee {UserId} has no department assigned for ActionId: {ActionId}. Approval and notification skipped.", 
                        action.AssignedToUserId, actionId);
                    return true;
                }

                // Find the Department Head
                var deptHead = await _userServiceClient.GetDepartmentHeadAsync(employee.DepartmentId.Value);
                if (deptHead == null)
                {
                    _logger.LogWarning("Cannot find Department Head for DepartmentId: {DepartmentId} for ActionId: {ActionId}. Approval and notification skipped.", 
                        employee.DepartmentId.Value, actionId);
                    return true;
                }

                // Create approval request for Department Head
                await _approvalServiceClient.CreateApprovalRequestAsync(new CreateApprovalRequestPayload
                {
                    EntityType = 2,  // Action
                    EntityId = actionId,
                    ApprovalType = 2, // CorrectiveActionClosure
                    RequestedByUserId = action.AssignedToUserId,
                    ApproverUserId = deptHead.UserId
                });

                // Notify Department Head with detailed information
                await _notificationServiceClient.SendClosureRequestNotificationAsync(
                    deptHead.UserId,
                    actionId,
                    action.ActionDescription,
                    employee.Name);

                _logger.LogInformation("Closure request for ActionId: {ActionId} sent to Department Head {DeptHeadId} by Employee {EmployeeId}",
                    actionId, deptHead.UserId, employee.UserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create approval/notification for ActionId: {ActionId}. Status updated but approval workflow skipped.", actionId);
            }

            return true;
        }

        public async Task<bool> SoftDeleteAsync(int actionId)
        {
            var action = await _repository.GetByIdAsync(actionId);
            if (action == null) return false;

            await _repository.SoftDeleteAsync(actionId);
            return true;
        }

        public async Task<IEnumerable<ActionHistoryResponseDto>> GetActionHistoryAsync(int actionId)
        {
            var histories = await _repository.GetHistoryByActionIdAsync(actionId);
            return histories.Select(h => new ActionHistoryResponseDto
            {
                Id = h.Id,
                ActionId = h.ActionId,
                FieldChanged = h.FieldChanged,
                OldValue = h.OldValue,
                NewValue = h.NewValue,
                ChangedAt = h.ChangedAt
            });
        }

        private async Task TrackChange(int actionId, string field, string oldValue, string newValue)
        {
            var history = new ActionHistory
            {
                ActionId = actionId,
                FieldChanged = field,
                OldValue = oldValue,
                NewValue = newValue,
                ChangedAt = DateTime.UtcNow
            };
            await _repository.AddHistoryAsync(history);
        }

        private static void ValidateStatusTransition(ActionStatus current, ActionStatus next)
        {
            var validTransitions = new Dictionary<ActionStatus, ActionStatus[]>
            {
                { ActionStatus.Open, new[] { ActionStatus.InProgress } },
                { ActionStatus.InProgress, new[] { ActionStatus.ClosureRequested } },
                { ActionStatus.ClosureRequested, new[] { ActionStatus.Closed, ActionStatus.Reopened } },
                { ActionStatus.Reopened, new[] { ActionStatus.InProgress } }
            };

            if (!validTransitions.ContainsKey(current) || !validTransitions[current].Contains(next))
            {
                throw new InvalidOperationException(
                    $"Invalid status transition from '{current}' to '{next}'.");
            }
        }

        private static CorrectiveActionResponseDto MapToResponseDto(CorrectiveAction action)
        {
            return new CorrectiveActionResponseDto
            {
                ActionId = action.ActionId,
                ObservationId = action.ObservationId,
                AssignedToUserId = action.AssignedToUserId,
                ActionDescription = action.ActionDescription,
                RootCause = action.RootCause,
                ExpectedOutcome = action.ExpectedOutcome,
                DueDate = action.DueDate.ToDateTime(TimeOnly.MinValue),
                Status = action.Status,
                CreatedAt = action.CreatedAt,
                UpdatedAt = action.UpdatedAt
            };
        }
    }
}
