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
        Returned = 6,

        // Delivery-management states (appended — existing values must stay stable).
        OutForDelivery = 7,
        PartiallyDelivered = 8,
        Failed = 9,

        /// <summary>A return-to-origin is under way (approved and being sent back).</summary>
        ReturnInProgress = 10
    }
}
