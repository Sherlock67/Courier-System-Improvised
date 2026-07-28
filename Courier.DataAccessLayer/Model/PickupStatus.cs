namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// Lifecycle states for a parcel pickup request. A pickup moves
    /// Requested → Scheduled → Assigned → Completed, or is Cancelled along the way.
    /// </summary>
    public enum PickupStatus
    {
        Requested = 0,
        Scheduled = 1,
        Assigned = 2,
        Completed = 3,
        Cancelled = 4
    }
}
