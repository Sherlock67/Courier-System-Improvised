namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// Canonical roles for the courier system. The integer values are used as the
    /// primary keys of the seeded <see cref="Role"/> rows, so they must remain stable.
    /// </summary>
    public enum RoleType
    {
        Admin = 1,
        BranchManager = 2,
        DeliveryAgent = 3,
        Merchant = 4,
        Customer = 5
    }
}
