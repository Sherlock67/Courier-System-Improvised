using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Delivery management: assigning a delivery agent, planning an agent's route,
    /// OTP verification, capturing signature / proof-of-delivery, confirming full or
    /// partial deliveries, recording failed attempts, and scheduling reattempts.
    /// </summary>
    public interface IDeliveryService
    {
        Task<IReadOnlyList<OrderDto>> GetForAdminAsync(string? status, Guid? agentId, DateTime? routeDate, bool? assigned, bool lateOnly = false, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<OrderDto>> GetForAgentAsync(Guid agentId, DateTime? routeDate = null);
        Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId);
        Task<IReadOnlyList<DeliveryAttemptDto>> GetAttemptsAsync(Guid orderId);
        Task<IReadOnlyList<AgentOption>> GetAgentsAsync();

        Task<ServiceResult<OrderDto>> AssignAgentAsync(Guid orderId, Guid agentId, Guid actorId, string? ip = null);
        Task<ServiceResult<int>> BulkAssignAsync(IReadOnlyList<Guid> orderIds, Guid agentId, Guid actorId, string? ip = null);
        Task<ServiceResult<int>> PlanRouteAsync(Guid agentId, DateTime routeDate, IReadOnlyList<Guid> orderedOrderIds, Guid actorId, string? ip = null);

        /// <summary>Generates and "sends" a delivery OTP; returns the code (shown in demo mode).</summary>
        Task<ServiceResult<string>> SendOtpAsync(Guid orderId, Guid actorId, string? ip = null);
        Task<ServiceResult<OrderDto>> VerifyOtpAsync(Guid orderId, string code, Guid actorId, string? ip = null);

        Task<ServiceResult<OrderDto>> ConfirmDeliveryAsync(Guid orderId, ConfirmDeliveryRequest request, string? signaturePath, Guid actorId, string? ip = null);
        Task<ServiceResult<OrderDto>> FailDeliveryAsync(Guid orderId, FailDeliveryRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<OrderDto>> ScheduleReattemptAsync(Guid orderId, DateTime reattemptDate, Guid actorId, string? ip = null);

        IReadOnlyList<FailureReasonOption> GetFailureReasons();
    }

    public class DeliveryService : IDeliveryService
    {
        private static readonly OrderStatus[] TerminalStatuses =
            { OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Returned };

        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;
        private readonly ITrackingService _tracking;

        public DeliveryService(ApplicationDbContext db, IActivityLogService activityLog, ITrackingService tracking)
        {
            _db = db;
            _activityLog = activityLog;
            _tracking = tracking;
        }

        // ---- Queries ----

        public async Task<IReadOnlyList<OrderDto>> GetForAdminAsync(
            string? status, Guid? agentId, DateTime? routeDate, bool? assigned, bool lateOnly = false, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var q = BaseQuery();

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var st))
                q = q.Where(o => o.Status == st);

            if (agentId.HasValue)
                q = q.Where(o => o.AssignedAgentId == agentId.Value);

            if (routeDate.HasValue)
            {
                var d = routeDate.Value.Date;
                q = q.Where(o => o.RouteDate != null && o.RouteDate.Value.Date == d);
            }

            if (assigned == true) q = q.Where(o => o.AssignedAgentId != null);
            else if (assigned == false) q = q.Where(o => o.AssignedAgentId == null);

            if (lateOnly)
            {
                var now = DateTime.UtcNow;
                q = q.Where(o => o.DeliveredAtUtc == null
                              && o.EstimatedDeliveryUtc != null && o.EstimatedDeliveryUtc < now
                              && !TerminalStatuses.Contains(o.Status));
            }

            var orders = await q
                .OrderByDescending(o => o.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return orders.Select(o => o.ToDto()).ToList();
        }

        public async Task<IReadOnlyList<OrderDto>> GetForAgentAsync(Guid agentId, DateTime? routeDate = null)
        {
            var q = BaseQuery().Where(o => o.AssignedAgentId == agentId);

            if (routeDate.HasValue)
            {
                var d = routeDate.Value.Date;
                q = q.Where(o => o.RouteDate != null && o.RouteDate.Value.Date == d);
            }

            var orders = await q
                .OrderBy(o => o.RouteSequence ?? int.MaxValue)
                .ThenByDescending(o => o.CreatedAtUtc)
                .ToListAsync();

            return orders.Select(o => o.ToDto()).ToList();
        }

        public async Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId)
        {
            var order = await BaseQuery().FirstOrDefaultAsync(o => o.OrderId == orderId);
            return order is null
                ? ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound)
                : ServiceResult<OrderDto>.Ok(order.ToDto());
        }

        public async Task<IReadOnlyList<DeliveryAttemptDto>> GetAttemptsAsync(Guid orderId)
        {
            var attempts = await _db.DeliveryAttempts
                .Include(a => a.Agent)
                .AsNoTracking()
                .Where(a => a.OrderId == orderId)
                .OrderByDescending(a => a.AttemptNumber)
                .ToListAsync();
            return attempts.Select(a => a.ToDto()).ToList();
        }

        public async Task<IReadOnlyList<AgentOption>> GetAgentsAsync()
        {
            var agents = await _db.Users
                .AsNoTracking()
                .Where(u => u.RoleId == (int)RoleType.DeliveryAgent && u.IsActive)
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                .ToListAsync();

            var options = new List<AgentOption>();
            foreach (var a in agents)
            {
                var active = await _db.Orders.CountAsync(o =>
                    o.AssignedAgentId == a.UserId && !TerminalStatuses.Contains(o.Status));
                options.Add(new AgentOption(a.UserId, $"{a.FirstName} {a.LastName}".Trim(), a.PhoneNumber, active));
            }
            return options;
        }

        // ---- Assignment & routing ----

        public async Task<ServiceResult<OrderDto>> AssignAgentAsync(Guid orderId, Guid agentId, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);
            if (TerminalStatuses.Contains(order.Status))
                return ServiceResult<OrderDto>.Fail("This order can no longer be assigned.", ErrorType.Validation);

            var agent = await FindAgentAsync(agentId);
            if (agent is null)
                return ServiceResult<OrderDto>.Fail("Selected agent is not a valid delivery agent.", ErrorType.Validation);

            order.AssignedAgentId = agentId;
            if (order.Status == OrderStatus.Pending)
                order.Status = OrderStatus.Confirmed;
            order.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryAgentAssigned", actorId,
                $"Order {order.OrderNumber} assigned to {agent.FirstName} {agent.LastName}.", ip);

            return await GetByIdAsync(orderId);
        }

        public async Task<ServiceResult<int>> BulkAssignAsync(
            IReadOnlyList<Guid> orderIds, Guid agentId, Guid actorId, string? ip = null)
        {
            if (orderIds.Count == 0)
                return ServiceResult<int>.Fail("Select at least one delivery to assign.", ErrorType.Validation);

            var agent = await FindAgentAsync(agentId);
            if (agent is null)
                return ServiceResult<int>.Fail("Selected agent is not a valid delivery agent.", ErrorType.Validation);

            var ids = orderIds.ToHashSet();
            var orders = await _db.Orders.Where(o => ids.Contains(o.OrderId)).ToListAsync();
            var now = DateTime.UtcNow;
            var assigned = 0;

            foreach (var order in orders)
            {
                if (TerminalStatuses.Contains(order.Status)) continue;
                order.AssignedAgentId = agentId;
                if (order.Status == OrderStatus.Pending)
                    order.Status = OrderStatus.Confirmed;
                order.UpdatedAtUtc = now;
                assigned++;
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryBulkAssigned", actorId,
                $"{assigned} delivery(ies) assigned to {agent.FirstName} {agent.LastName}.", ip);

            return ServiceResult<int>.Ok(assigned);
        }

        public async Task<ServiceResult<int>> PlanRouteAsync(
            Guid agentId, DateTime routeDate, IReadOnlyList<Guid> orderedOrderIds, Guid actorId, string? ip = null)
        {
            var agent = await FindAgentAsync(agentId);
            if (agent is null)
                return ServiceResult<int>.Fail("Selected agent is not a valid delivery agent.", ErrorType.Validation);
            if (orderedOrderIds.Count == 0)
                return ServiceResult<int>.Fail("Select at least one delivery for the route.", ErrorType.Validation);

            var ids = orderedOrderIds.ToHashSet();
            var orders = await _db.Orders.Where(o => ids.Contains(o.OrderId)).ToListAsync();
            var now = DateTime.UtcNow;
            var plannedIds = new List<Guid>();

            for (var i = 0; i < orderedOrderIds.Count; i++)
            {
                var order = orders.FirstOrDefault(o => o.OrderId == orderedOrderIds[i]);
                if (order is null || TerminalStatuses.Contains(order.Status)) continue;

                order.AssignedAgentId = agentId;
                order.RouteDate = routeDate.Date;
                order.RouteSequence = i + 1;
                order.Status = OrderStatus.OutForDelivery;
                if (string.IsNullOrEmpty(order.DeliveryOtp))
                    order.DeliveryOtp = GenerateOtp();
                order.OtpVerified = false;
                order.UpdatedAtUtc = now;
                plannedIds.Add(order.OrderId);
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryRoutePlanned", actorId,
                $"Route planned for {agent.FirstName} {agent.LastName} on {routeDate:yyyy-MM-dd}: {plannedIds.Count} stop(s).", ip);

            foreach (var id in plannedIds)
                await _tracking.AddEventAsync(id, OrderStatus.OutForDelivery,
                    description: "Out for delivery with our courier.", actorId: actorId, occurredAtUtc: now);

            return ServiceResult<int>.Ok(plannedIds.Count);
        }

        // ---- OTP ----

        public async Task<ServiceResult<string>> SendOtpAsync(Guid orderId, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<string>.Fail("Order not found.", ErrorType.NotFound);
            if (TerminalStatuses.Contains(order.Status))
                return ServiceResult<string>.Fail("This order is already closed.", ErrorType.Validation);

            order.DeliveryOtp = GenerateOtp();
            order.OtpVerified = false;
            order.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryOtpSent", actorId,
                $"Delivery OTP sent to {order.RecipientPhone} for order {order.OrderNumber}.", ip);

            // In a real system the code is sent by SMS; here we return it so the demo UI can show it.
            return ServiceResult<string>.Ok(order.DeliveryOtp);
        }

        public async Task<ServiceResult<OrderDto>> VerifyOtpAsync(Guid orderId, string code, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);
            if (string.IsNullOrEmpty(order.DeliveryOtp))
                return ServiceResult<OrderDto>.Fail("No OTP has been issued for this delivery.", ErrorType.Validation);

            if (!string.Equals(order.DeliveryOtp, (code ?? string.Empty).Trim(), StringComparison.Ordinal))
                return ServiceResult<OrderDto>.Fail("The OTP does not match. Please try again.", ErrorType.Validation);

            order.OtpVerified = true;
            order.UpdatedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryOtpVerified", actorId, $"OTP verified for order {order.OrderNumber}.", ip);

            return await GetByIdAsync(orderId);
        }

        // ---- Confirmation / failure / reattempt ----

        public async Task<ServiceResult<OrderDto>> ConfirmDeliveryAsync(
            Guid orderId, ConfirmDeliveryRequest request, string? signaturePath, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);
            if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Returned)
                return ServiceResult<OrderDto>.Fail("This order is already closed.", ErrorType.Validation);

            // If an OTP was issued for this delivery, it must be verified first.
            if (!string.IsNullOrEmpty(order.DeliveryOtp) && !order.OtpVerified)
                return ServiceResult<OrderDto>.Fail("Verify the recipient's OTP before confirming delivery.", ErrorType.Validation);

            int? delivered = null, total = null;
            if (request.IsPartial)
            {
                delivered = request.DeliveredItemCount ?? 0;
                total = request.TotalItemCount ?? 0;
                if (total < 1)
                    return ServiceResult<OrderDto>.Fail("Enter the total number of parcels for a partial delivery.", ErrorType.Validation);
                if (delivered < 1 || delivered >= total)
                    return ServiceResult<OrderDto>.Fail("Delivered count must be at least 1 and fewer than the total for a partial delivery.", ErrorType.Validation);
            }

            var now = DateTime.UtcNow;
            order.DeliveryAttemptCount += 1;

            _db.DeliveryAttempts.Add(new DeliveryAttempt
            {
                DeliveryAttemptId = Guid.NewGuid(),
                OrderId = order.OrderId,
                AttemptNumber = order.DeliveryAttemptCount,
                AgentId = order.AssignedAgentId,
                Outcome = request.IsPartial ? DeliveryOutcome.Partial : DeliveryOutcome.Delivered,
                DeliveredItemCount = delivered,
                TotalItemCount = total,
                OtpVerified = order.OtpVerified,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedAtUtc = now
            });

            if (!string.IsNullOrEmpty(signaturePath))
                order.SignaturePath = signaturePath;

            order.Status = request.IsPartial ? OrderStatus.PartiallyDelivered : OrderStatus.Delivered;
            order.ReattemptScheduledDate = null;
            if (!request.IsPartial)
                order.DeliveredAtUtc = now; // stamps SLA / on-time metrics
            order.UpdatedAtUtc = now;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryConfirmed", actorId,
                $"Order {order.OrderNumber} {(request.IsPartial ? $"partially delivered ({delivered}/{total})" : "delivered")}.", ip);

            // Record the checkpoint on the customer's tracking timeline.
            await _tracking.AddEventAsync(order.OrderId, order.Status,
                description: request.IsPartial
                    ? $"Partial delivery — {delivered} of {total} parcels handed to the recipient."
                    : "Parcel delivered to the recipient.",
                actorId: actorId, occurredAtUtc: now);

            return await GetByIdAsync(orderId);
        }

        public async Task<ServiceResult<OrderDto>> FailDeliveryAsync(
            Guid orderId, FailDeliveryRequest request, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);
            if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Returned)
                return ServiceResult<OrderDto>.Fail("This order is already closed.", ErrorType.Validation);

            if (!Enum.TryParse<DeliveryFailureReason>(request.Reason, ignoreCase: true, out var reason) ||
                reason == DeliveryFailureReason.None)
                return ServiceResult<OrderDto>.Fail("Select a valid failure reason.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            order.DeliveryAttemptCount += 1;

            _db.DeliveryAttempts.Add(new DeliveryAttempt
            {
                DeliveryAttemptId = Guid.NewGuid(),
                OrderId = order.OrderId,
                AttemptNumber = order.DeliveryAttemptCount,
                AgentId = order.AssignedAgentId,
                Outcome = DeliveryOutcome.Failed,
                FailureReason = reason,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                ReattemptScheduledDate = request.ReattemptDate?.Date,
                CreatedAtUtc = now
            });

            order.Status = OrderStatus.Failed;
            order.OtpVerified = false;
            order.ReattemptScheduledDate = request.ReattemptDate?.Date;
            order.UpdatedAtUtc = now;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryFailed", actorId,
                $"Order {order.OrderNumber} delivery failed ({reason}){(request.ReattemptDate.HasValue ? $", reattempt {request.ReattemptDate:yyyy-MM-dd}" : "")}.", ip);

            await _tracking.AddEventAsync(order.OrderId, OrderStatus.Failed,
                description: "Delivery attempt was unsuccessful.", actorId: actorId, occurredAtUtc: now);

            return await GetByIdAsync(orderId);
        }

        public async Task<ServiceResult<OrderDto>> ScheduleReattemptAsync(Guid orderId, DateTime reattemptDate, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);
            if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Returned)
                return ServiceResult<OrderDto>.Fail("This order is already closed.", ErrorType.Validation);

            order.ReattemptScheduledDate = reattemptDate.Date;
            order.RouteDate = reattemptDate.Date;
            order.RouteSequence = null;
            order.OtpVerified = false;
            order.Status = OrderStatus.OutForDelivery;
            var now = DateTime.UtcNow;
            order.UpdatedAtUtc = now;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("DeliveryReattemptScheduled", actorId,
                $"Order {order.OrderNumber} reattempt scheduled for {reattemptDate:yyyy-MM-dd}.", ip);

            await _tracking.AddEventAsync(order.OrderId, OrderStatus.OutForDelivery,
                description: $"Delivery reattempt scheduled for {reattemptDate:dd MMM yyyy}.", actorId: actorId, occurredAtUtc: now);

            return await GetByIdAsync(orderId);
        }

        public IReadOnlyList<FailureReasonOption> GetFailureReasons() => new List<FailureReasonOption>
        {
            new(nameof(DeliveryFailureReason.CustomerUnavailable), "Customer unavailable"),
            new(nameof(DeliveryFailureReason.WrongOrIncompleteAddress), "Wrong / incomplete address"),
            new(nameof(DeliveryFailureReason.CustomerRefused), "Customer refused delivery"),
            new(nameof(DeliveryFailureReason.PhoneUnreachable), "Phone unreachable"),
            new(nameof(DeliveryFailureReason.RescheduleRequested), "Customer requested reschedule"),
            new(nameof(DeliveryFailureReason.DamagedInTransit), "Parcel damaged in transit"),
            new(nameof(DeliveryFailureReason.Other), "Other")
        };

        // ---- helpers ----

        private IQueryable<Order> BaseQuery() => _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Merchant)
            .Include(o => o.AssignedAgent)
            .Include(o => o.Documents)
            .Include(o => o.Pickup)
            .AsNoTracking();

        private Task<User?> FindAgentAsync(Guid agentId) => _db.Users.FirstOrDefaultAsync(u =>
            u.UserId == agentId && u.RoleId == (int)RoleType.DeliveryAgent && u.IsActive);

        private static string GenerateOtp() => Random.Shared.Next(0, 1_000_000).ToString("D6");
    }
}
