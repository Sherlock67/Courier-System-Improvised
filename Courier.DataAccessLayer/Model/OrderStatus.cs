namespace Courier.DataAccessLayer.Model
{
    /// <summary>Lifecycle states for a courier order/shipment.</summary>
    public enum OrderStatus
    {
        Pending = 0,
        Confirmed = 1,
        PickedUp = 2,
        InTransit = 3,
        Delivered = 4,
        Cancelled = 5,
        Returned = 6
    }
}
