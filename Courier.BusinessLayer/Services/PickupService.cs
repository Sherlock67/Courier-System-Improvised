using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Pickup management: raising pickup requests, scheduling them, assigning a rider
    /// (delivery agent), confirming collection, and querying pickup history.
    /// </summary>
    public interface IPickupService
    {
        Task<ServiceResult<PickupDto>> CreateAsync(CreatePickupRequest request, Guid requestedByUserId, Guid? merchantId, IReadOnlyList<Guid>? orderIds = null, string? ip = null);

        /// <summary>A merchant's parcels that can still be attached to a pickup (not yet collected or linked).</summary>
        Task<IReadOnlyList<OrderDto>> GetLinkableOrdersForMerchantAsync(Guid merchantId);

        /// <summary>The parcels attached to a pickup.</summary>
        Task<IReadOnlyList<OrderDto>> GetLinkedParcelsAsync(Guid pickupId);

        Task<IReadOnlyList<PickupDto>> GetAllAsync(string? status = null, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<PickupDto>> GetForMerchantAsync(Guid merchantId, string? status = null, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<PickupDto>> GetForRiderAsync(Guid riderId, string? status = null, int page = 1, int pageSize = 20);

        Task<ServiceResult<PickupDto>> GetByIdAsync(Guid pickupId);

        Task<ServiceResult<PickupDto>> ScheduleAsync(Guid pickupId, SchedulePickupRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<PickupDto>> AssignRiderAsync(Guid pickupId, Guid riderId, Guid actorId, string? ip = null);
        Task<ServiceResult<PickupDto>> ConfirmAsync(Guid pickupId, string? notes, Guid actorId, string? ip = null);
        Task<ServiceResult<PickupDto>> CancelAsync(Guid pickupId, Guid actorId, string? ip = null);

        /// <summary>Active delivery agents available to be assigned a pickup.</summary>
        Task<IReadOnlyList<RiderOption>> GetRidersAsync();
    }

    public class PickupService : IPickupService
    {
        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;
        private readonly ITrackingService _tracking;

        private static readonly OrderStatus[] LinkableStatuses = { OrderStatus.Pending, OrderStatus.Confirmed };

        public PickupService(ApplicationDbContext db, IActivityLogService activityLog, ITrackingService tracking)
        {
            _db = db;
            _activityLog = activityLog;
            _tracking = tracking;
        }

        public async Task<ServiceResult<PickupDto>> CreateAsync(
            CreatePickupRequest request, Guid requestedByUserId, Guid? merchantId, IReadOnlyList<Guid>? orderIds = null, string? ip = null)
        {
            if (!await _db.Users.AnyAsync(u => u.UserId == requestedByUserId))
                return ServiceResult<PickupDto>.Fail("Requesting user not found.", ErrorType.Validation);

            if (merchantId.HasValue && !await _db.Merchants.AnyAsync(m => m.MerchantId == merchantId.Value))
                return ServiceResult<PickupDto>.Fail("Merchant not found.", ErrorType.Validation);

            // Resolve any parcels the requester chose to attach to this pickup.
            List<Order> linked = new();
            if (orderIds is { Count: > 0 })
            {
                var ids = orderIds.ToHashSet();
                linked = await _db.Orders.Where(o =>
                    ids.Contains(o.OrderId)
                    && o.PickupId == null
                    && LinkableStatuses.Contains(o.Status)
                    && (merchantId == null || o.MerchantId == merchantId))
                    .ToListAsync();
            }

            var now = DateTime.UtcNow;
            var pickup = new Pickup
            {
                PickupId = Guid.NewGuid(),
                PickupNumber = await GeneratePickupNumberAsync(),
                MerchantId = merchantId,
                RequestedByUserId = requestedByUserId,
                ContactName = request.ContactName.Trim(),
                ContactPhone = request.ContactPhone?.Trim() ?? string.Empty,
                PickupAddress = request.PickupAddress.Trim(),
                ItemCount = linked.Count > 0 ? linked.Count : (request.ItemCount < 1 ? 1 : request.ItemCount),
                Notes = request.Notes?.Trim(),
                Status = PickupStatus.Requested,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Pickups.Add(pickup);
            foreach (var o in linked)
            {
                o.PickupId = pickup.PickupId;
                o.UpdatedAtUtc = now;
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PickupRequested", requestedByUserId,
                $"Pickup {pickup.PickupNumber} requested ({pickup.ItemCount} parcel(s), {linked.Count} linked).", ip);

            return ServiceResult<PickupDto>.Ok((await LoadAsync(pickup.PickupId))!.ToDto());
        }

        public async Task<IReadOnlyList<OrderDto>> GetLinkableOrdersForMerchantAsync(Guid merchantId)
        {
            var orders = await _db.Orders
                .Include(o => o.ParcelCategory)
                .AsNoTracking()
                .Where(o => o.MerchantId == merchantId && o.PickupId == null && LinkableStatuses.Contains(o.Status))
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(200)
                .ToListAsync();
            return orders.Select(o => o.ToDto()).ToList();
        }

        public async Task<IReadOnlyList<OrderDto>> GetLinkedParcelsAsync(Guid pickupId)
        {
            var orders = await _db.Orders
                .Include(o => o.ParcelCategory)
                .AsNoTracking()
                .Where(o => o.PickupId == pickupId)
                .OrderByDescending(o => o.CreatedAtUtc)
                .ToListAsync();
            return orders.Select(o => o.ToDto()).ToList();
        }

        public Task<IReadOnlyList<PickupDto>> GetAllAsync(string? status = null, int page = 1, int pageSize = 20)
            => QueryPagedAsync(null, status, page, pageSize);

        public Task<IReadOnlyList<PickupDto>> GetForMerchantAsync(Guid merchantId, string? status = null, int page = 1, int pageSize = 20)
            => QueryPagedAsync(p => p.MerchantId == merchantId, status, page, pageSize);

        public Task<IReadOnlyList<PickupDto>> GetForRiderAsync(Guid riderId, string? status = null, int page = 1, int pageSize = 20)
            => QueryPagedAsync(p => p.AssignedRiderId == riderId, status, page, pageSize);

        public async Task<ServiceResult<PickupDto>> GetByIdAsync(Guid pickupId)
        {
            var pickup = await LoadAsync(pickupId);
            return pickup is null
                ? ServiceResult<PickupDto>.Fail("Pickup not found.", ErrorType.NotFound)
                : ServiceResult<PickupDto>.Ok(pickup.ToDto());
        }

        public async Task<ServiceResult<PickupDto>> ScheduleAsync(
            Guid pickupId, SchedulePickupRequest request, Guid actorId, string? ip = null)
        {
            var pickup = await _db.Pickups.FirstOrDefaultAsync(p => p.PickupId == pickupId);
            if (pickup is null)
                return ServiceResult<PickupDto>.Fail("Pickup not found.", ErrorType.NotFound);
            if (pickup.Status is PickupStatus.Completed or PickupStatus.Cancelled)
                return ServiceResult<PickupDto>.Fail("This pickup can no longer be scheduled.", ErrorType.Validation);

            pickup.ScheduledDate = request.ScheduledDate.Date;
            pickup.TimeSlot = request.TimeSlot.Trim();
            // Keep an already-assigned pickup at Assigned; otherwise mark it Scheduled.
            if (pickup.Status == PickupStatus.Requested)
                pickup.Status = PickupStatus.Scheduled;
            pickup.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PickupScheduled", actorId,
                $"Pickup {pickup.PickupNumber} scheduled for {pickup.ScheduledDate:yyyy-MM-dd} ({pickup.TimeSlot}).", ip);

            return ServiceResult<PickupDto>.Ok((await LoadAsync(pickupId))!.ToDto());
        }

        public async Task<ServiceResult<PickupDto>> AssignRiderAsync(
            Guid pickupId, Guid riderId, Guid actorId, string? ip = null)
        {
            var pickup = await _db.Pickups.FirstOrDefaultAsync(p => p.PickupId == pickupId);
            if (pickup is null)
                return ServiceResult<PickupDto>.Fail("Pickup not found.", ErrorType.NotFound);
            if (pickup.Status is PickupStatus.Completed or PickupStatus.Cancelled)
                return ServiceResult<PickupDto>.Fail("This pickup can no longer be assigned.", ErrorType.Validation);

            var rider = await _db.Users.FirstOrDefaultAsync(u =>
                u.UserId == riderId && u.RoleId == (int)RoleType.DeliveryAgent && u.IsActive);
            if (rider is null)
                return ServiceResult<PickupDto>.Fail("Selected rider is not a valid delivery agent.", ErrorType.Validation);

            pickup.AssignedRiderId = riderId;
            pickup.Status = PickupStatus.Assigned;
            pickup.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PickupAssigned", actorId,
                $"Pickup {pickup.PickupNumber} assigned to {rider.FirstName} {rider.LastName}.", ip);

            return ServiceResult<PickupDto>.Ok((await LoadAsync(pickupId))!.ToDto());
        }

        public async Task<ServiceResult<PickupDto>> ConfirmAsync(
            Guid pickupId, string? notes, Guid actorId, string? ip = null)
        {
            var pickup = await _db.Pickups.FirstOrDefaultAsync(p => p.PickupId == pickupId);
            if (pickup is null)
                return ServiceResult<PickupDto>.Fail("Pickup not found.", ErrorType.NotFound);
            if (pickup.Status == PickupStatus.Cancelled)
                return ServiceResult<PickupDto>.Fail("A cancelled pickup cannot be confirmed.", ErrorType.Validation);
            if (pickup.Status == PickupStatus.Completed)
                return ServiceResult<PickupDto>.Fail("This pickup is already confirmed.", ErrorType.Validation);
            if (pickup.AssignedRiderId is null)
                return ServiceResult<PickupDto>.Fail("Assign a rider before confirming the pickup.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            pickup.Status = PickupStatus.Completed;
            pickup.ConfirmedAtUtc = now;
            pickup.ConfirmedByUserId = actorId;
            pickup.ConfirmationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            pickup.UpdatedAtUtc = now;

            // Move any parcels attached to this pickup to "Picked up".
            var linked = await _db.Orders
                .Where(o => o.PickupId == pickupId && LinkableStatuses.Contains(o.Status))
                .ToListAsync();
            foreach (var o in linked)
            {
                o.Status = OrderStatus.PickedUp;
                o.UpdatedAtUtc = now;
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PickupConfirmed", actorId,
                $"Pickup {pickup.PickupNumber} confirmed as collected{(linked.Count > 0 ? $" ({linked.Count} parcel(s) picked up)" : "")}.", ip);

            foreach (var o in linked)
                await _tracking.AddEventAsync(o.OrderId, OrderStatus.PickedUp,
                    description: "Parcel picked up by our courier.", actorId: actorId, occurredAtUtc: now);

            return ServiceResult<PickupDto>.Ok((await LoadAsync(pickupId))!.ToDto());
        }

        public async Task<ServiceResult<PickupDto>> CancelAsync(Guid pickupId, Guid actorId, string? ip = null)
        {
            var pickup = await _db.Pickups.FirstOrDefaultAsync(p => p.PickupId == pickupId);
            if (pickup is null)
                return ServiceResult<PickupDto>.Fail("Pickup not found.", ErrorType.NotFound);
            if (pickup.Status == PickupStatus.Completed)
                return ServiceResult<PickupDto>.Fail("A completed pickup cannot be cancelled.", ErrorType.Validation);
            if (pickup.Status == PickupStatus.Cancelled)
                return ServiceResult<PickupDto>.Ok((await LoadAsync(pickupId))!.ToDto());

            pickup.Status = PickupStatus.Cancelled;
            pickup.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PickupCancelled", actorId, $"Pickup {pickup.PickupNumber} cancelled.", ip);

            return ServiceResult<PickupDto>.Ok((await LoadAsync(pickupId))!.ToDto());
        }

        public async Task<IReadOnlyList<RiderOption>> GetRidersAsync()
        {
            var riders = await _db.Users
                .AsNoTracking()
                .Where(u => u.RoleId == (int)RoleType.DeliveryAgent && u.IsActive)
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                .ToListAsync();

            return riders
                .Select(u => new RiderOption(u.UserId, $"{u.FirstName} {u.LastName}".Trim(), u.PhoneNumber))
                .ToList();
        }

        // ---- helpers ----

        private Task<Pickup?> LoadAsync(Guid pickupId) => _db.Pickups
            .Include(p => p.Merchant)
            .Include(p => p.RequestedByUser)
            .Include(p => p.AssignedRider)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PickupId == pickupId);

        private async Task<IReadOnlyList<PickupDto>> QueryPagedAsync(
            System.Linq.Expressions.Expression<Func<Pickup, bool>>? predicate,
            string? status, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var q = _db.Pickups
                .Include(p => p.Merchant)
                .Include(p => p.RequestedByUser)
                .Include(p => p.AssignedRider)
                .AsNoTracking()
                .AsQueryable();

            if (predicate is not null)
                q = q.Where(predicate);

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PickupStatus>(status, ignoreCase: true, out var st))
                q = q.Where(p => p.Status == st);

            var pickups = await q
                .OrderByDescending(p => p.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return pickups.Select(p => p.ToDto()).ToList();
        }

        private async Task<string> GeneratePickupNumberAsync()
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var candidate = $"PU-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
                if (!await _db.Pickups.AnyAsync(p => p.PickupNumber == candidate))
                    return candidate;
            }
            return $"PU-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        }
    }
}
