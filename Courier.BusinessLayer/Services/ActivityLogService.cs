using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IActivityLogService
    {
        Task LogAsync(string action, Guid? userId, string? details = null, string? ipAddress = null);
        Task<IReadOnlyList<ActivityLogDto>> GetAsync(Guid? userId = null, int page = 1, int pageSize = 50);
    }

    public class ActivityLogService : IActivityLogService
    {
        private readonly ApplicationDbContext _db;

        public ActivityLogService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task LogAsync(string action, Guid? userId, string? details = null, string? ipAddress = null)
        {
            // Only attribute the log to a user that actually exists. An empty id, or a
            // stale/orphaned actor id (e.g. an auth cookie whose user was removed), would
            // otherwise violate FK_ActivityLogs_Users_UserId. The column is nullable, so
            // fall back to an unattributed log instead of failing the whole request.
            Guid? actorId = userId;
            if (actorId == Guid.Empty)
                actorId = null;
            else if (actorId.HasValue && !await _db.Users.AnyAsync(u => u.UserId == actorId.Value))
                actorId = null;

            var log = new ActivityLog
            {
                ActivityLogId = Guid.NewGuid(),
                UserId = actorId,
                Action = action,
                Details = details,
                IpAddress = ipAddress,
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.ActivityLogs.Add(log);
            await _db.SaveChangesAsync();
        }

        public async Task<IReadOnlyList<ActivityLogDto>> GetAsync(Guid? userId = null, int page = 1, int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 50;

            var query = _db.ActivityLogs
                .Include(a => a.User)
                .AsNoTracking()
                .AsQueryable();

            if (userId.HasValue)
                query = query.Where(a => a.UserId == userId.Value);

            var logs = await query
                .OrderByDescending(a => a.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return logs.Select(l => l.ToDto()).ToList();
        }
    }
}
