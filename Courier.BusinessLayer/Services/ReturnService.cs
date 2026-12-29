using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public class ReturnService : IReturnService
    {
        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;
        private readonly ITrackingService _tracking;

        public ReturnService(ApplicationDbContext db, IActivityLogService activityLog, ITrackingService tracking)
        {
            _db = db;
            _activityLog = activityLog;
            _tracking = tracking;
        }

        public async Task<IReadOnlyList<ParcelReturnDto>> GetAllAsync(string? status = null, Guid? assignedAgentId = null, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var q = BaseQuery();
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReturnStatus>(status, ignoreCase: true, out var st))
                q = q.Where(r => r.Status == st);
            if (assignedAgentId.HasValue)
                q = q.Where(r => r.AssignedAgentId == assignedAgentId.Value);

            var returns = await q
                .OrderByDescending(r => r.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return returns.Select(r => r.ToDto()).ToList();
        }

        public async Task<ServiceResult<ParcelReturnDto>> GetByIdAsync(Guid returnId)
        {
            var r = await LoadAsync(returnId);
            return r is null
                ? ServiceResult<ParcelReturnDto>.Fail("Return not found.", ErrorType.NotFound)
                : ServiceResult<ParcelReturnDto>.Ok(r.ToDto());
        }

        public async Task<ParcelReturnDto?> GetActiveForOrderAsync(Guid orderId)
        {
            var r = await BaseQuery().FirstOrDefaultAsync(x =>
                x.OrderId == orderId && (x.Status == ReturnStatus.Requested || x.Status == ReturnStatus.Approved));
            return r?.ToDto();
        }

        /// <summary>How long after delivery a customer may still ask to return a parcel.</summary>
        public const int CustomerReturnWindowDays = 7;

        private static readonly ReturnReason[] CustomerReasons =
            { ReturnReason.CustomerRequested, ReturnReason.DamagedInTransit, ReturnReason.Other };

        public async Task<ParcelReturnDto?> GetLatestForOrderAsync(Guid orderId)
        {
            var r = await BaseQuery().Where(x => x.OrderId == orderId)
                .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
            return r?.ToDto();
        }

        public async Task<ServiceResult<ParcelReturnDto>> RequestForCustomerAsync(
            Guid orderId, Guid customerId, CreateReturnRequest request, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            // Someone else's parcel reads as "not found", never "forbidden".
            if (order is null || order.CustomerId != customerId)
                return ServiceResult<ParcelReturnDto>.Fail("Order not found.", ErrorType.NotFound);

            if (order.Status is not (OrderStatus.Delivered or OrderStatus.PartiallyDelivered))
                return ServiceResult<ParcelReturnDto>.Fail(
                    "You can only return a parcel once it has been delivered.", ErrorType.Validation);

            var deliveredAt = order.DeliveredAtUtc ?? order.UpdatedAtUtc;
            if (DateTime.UtcNow > deliveredAt.AddDays(CustomerReturnWindowDays))
                return ServiceResult<ParcelReturnDto>.Fail(
                    $"The {CustomerReturnWindowDays}-day return window for this parcel has passed.", ErrorType.Validation);

            if (await _db.ParcelReturns.AnyAsync(r => r.OrderId == orderId &&
                    (r.Status == ReturnStatus.Requested || r.Status == ReturnStatus.Approved)))
                return ServiceResult<ParcelReturnDto>.Fail("A return is already open for this parcel.", ErrorType.Conflict);

            if (!Enum.TryParse<ReturnReason>(request.Reason, ignoreCase: true, out var reason)
                || !CustomerReasons.Contains(reason))
                return ServiceResult<ParcelReturnDto>.Fail("Select a valid return reason.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            var ret = new ParcelReturn
            {
                ParcelReturnId = Guid.NewGuid(),
                ReturnNumber = await GenerateReturnNumberAsync(),
                OrderId = orderId,
                Reason = reason,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                Status = ReturnStatus.Requested,
                RequestedByUserId = customerId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.ParcelReturns.Add(ret);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ReturnRequested", customerId,
                $"Customer return {ret.ReturnNumber} raised for order {order.OrderNumber} ({reason}).", ip);

            return ServiceResult<ParcelReturnDto>.Ok((await LoadAsync(ret.ParcelReturnId))!.ToDto());
        }

        public IReadOnlyList<ReturnReasonOption> GetCustomerReasons()
            => GetReasons().Where(r => CustomerReasons.Any(c => c.ToString() == r.Value)).ToList();

        public async Task<ServiceResult<ParcelReturnDto>> RequestAsync(
            Guid orderId, CreateReturnRequest request, Guid actorId, string? ip = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<ParcelReturnDto>.Fail("Order not found.", ErrorType.NotFound);
            if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Returned)
                return ServiceResult<ParcelReturnDto>.Fail("This parcel is already closed.", ErrorType.Validation);

            if (await _db.ParcelReturns.AnyAsync(r => r.OrderId == orderId &&
                    (r.Status == ReturnStatus.Requested || r.Status == ReturnStatus.Approved)))
                return ServiceResult<ParcelReturnDto>.Fail("A return is already open for this parcel.", ErrorType.Conflict);

            if (!Enum.TryParse<ReturnReason>(request.Reason, ignoreCase: true, out var reason))
                return ServiceResult<ParcelReturnDto>.Fail("Select a valid return reason.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            var ret = new ParcelReturn
            {
                ParcelReturnId = Guid.NewGuid(),
                ReturnNumber = await GenerateReturnNumberAsync(),
                OrderId = orderId,
                Reason = reason,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                Status = ReturnStatus.Requested,
                RequestedByUserId = actorId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.ParcelReturns.Add(ret);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ReturnRequested", actorId,
                $"Return {ret.ReturnNumber} raised for order {order.OrderNumber} ({reason}).", ip);

            return ServiceResult<ParcelReturnDto>.Ok((await LoadAsync(ret.ParcelReturnId))!.ToDto());
        }

        public async Task<ServiceResult<ParcelReturnDto>> ApproveAsync(
            Guid returnId, Guid? agentId, Guid actorId, string? ip = null)
        {
            var ret = await _db.ParcelReturns.Include(r => r.Order).FirstOrDefaultAsync(r => r.ParcelReturnId == returnId);
            if (ret is null)
                return ServiceResult<ParcelReturnDto>.Fail("Return not found.", ErrorType.NotFound);
            if (ret.Status != ReturnStatus.Requested)
                return ServiceResult<ParcelReturnDto>.Fail("Only a requested return can be approved.", ErrorType.Validation);

            if (agentId.HasValue)
            {
                var isAgent = await _db.Users.AnyAsync(u =>
                    u.UserId == agentId.Value && u.RoleId == (int)RoleType.DeliveryAgent && u.IsActive);
                if (!isAgent)
                    return ServiceResult<ParcelReturnDto>.Fail("Selected agent is not a valid delivery agent.", ErrorType.Validation);
            }

            var now = DateTime.UtcNow;
            ret.Status = ReturnStatus.Approved;
            ret.ReviewedByUserId = actorId;
            ret.AssignedAgentId = agentId;
            ret.UpdatedAtUtc = now;

            if (ret.Order is not null)
            {
                ret.Order.Status = OrderStatus.ReturnInProgress;
                ret.Order.UpdatedAtUtc = now;
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ReturnApproved", actorId, $"Return {ret.ReturnNumber} approved.", ip);
            await _tracking.AddEventAsync(ret.OrderId, OrderStatus.ReturnInProgress,
                description: "Return to sender approved — parcel is being sent back.", actorId: actorId, occurredAtUtc: now);

            return ServiceResult<ParcelReturnDto>.Ok((await LoadAsync(returnId))!.ToDto());
        }

        public async Task<ServiceResult<ParcelReturnDto>> RejectAsync(
            Guid returnId, string? notes, Guid actorId, string? ip = null)
        {
            var ret = await _db.ParcelReturns.FirstOrDefaultAsync(r => r.ParcelReturnId == returnId);
            if (ret is null)
                return ServiceResult<ParcelReturnDto>.Fail("Return not found.", ErrorType.NotFound);
            if (ret.Status != ReturnStatus.Requested)
                return ServiceResult<ParcelReturnDto>.Fail("Only a requested return can be rejected.", ErrorType.Validation);

            ret.Status = ReturnStatus.Rejected;
            ret.ReviewedByUserId = actorId;
            ret.ResolutionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            ret.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ReturnRejected", actorId, $"Return {ret.ReturnNumber} rejected.", ip);

            return ServiceResult<ParcelReturnDto>.Ok((await LoadAsync(returnId))!.ToDto());
        }

        public async Task<ServiceResult<ParcelReturnDto>> CompleteAsync(
            Guid returnId, string? notes, Guid actorId, string? ip = null)
        {
            var ret = await _db.ParcelReturns.Include(r => r.Order).FirstOrDefaultAsync(r => r.ParcelReturnId == returnId);
            if (ret is null)
                return ServiceResult<ParcelReturnDto>.Fail("Return not found.", ErrorType.NotFound);
            if (ret.Status != ReturnStatus.Approved)
                return ServiceResult<ParcelReturnDto>.Fail("Only an approved return can be completed.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            ret.Status = ReturnStatus.Completed;
            ret.ResolutionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            ret.CompletedAtUtc = now;
            ret.UpdatedAtUtc = now;

            if (ret.Order is not null)
            {
                ret.Order.Status = OrderStatus.Returned;
                ret.Order.UpdatedAtUtc = now;
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ReturnCompleted", actorId,
                $"Return {ret.ReturnNumber} completed — parcel back with sender.", ip);
            await _tracking.AddEventAsync(ret.OrderId, OrderStatus.Returned,
                description: "Parcel returned to sender.", actorId: actorId, occurredAtUtc: now);

            return ServiceResult<ParcelReturnDto>.Ok((await LoadAsync(returnId))!.ToDto());
        }

        public IReadOnlyList<ReturnReasonOption> GetReasons() => new List<ReturnReasonOption>
        {
            new(nameof(ReturnReason.Undeliverable), "Undeliverable"),
            new(nameof(ReturnReason.CustomerRefused), "Customer refused the parcel"),
            new(nameof(ReturnReason.MaxAttemptsReached), "Maximum delivery attempts reached"),
            new(nameof(ReturnReason.WrongOrIncompleteAddress), "Wrong / incomplete address"),
            new(nameof(ReturnReason.CustomerRequested), "Customer requested return"),
            new(nameof(ReturnReason.DamagedInTransit), "Damaged in transit"),
            new(nameof(ReturnReason.Other), "Other")
        };

        // ---- helpers ----

        private IQueryable<ParcelReturn> BaseQuery() => _db.ParcelReturns
            .Include(r => r.Order).ThenInclude(o => o!.Merchant)
            .Include(r => r.RequestedByUser)
            .Include(r => r.AssignedAgent)
            .AsNoTracking();

        private Task<ParcelReturn?> LoadAsync(Guid id) => BaseQuery().FirstOrDefaultAsync(r => r.ParcelReturnId == id);

        private async Task<string> GenerateReturnNumberAsync()
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var candidate = $"RTN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
                if (!await _db.ParcelReturns.AnyAsync(r => r.ReturnNumber == candidate))
                    return candidate;
            }
            return $"RTN-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        }
    }
}
