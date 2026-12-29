using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Creates many parcels at once from an uploaded CSV or Excel (.xlsx) file.
    /// Expected columns (header row, case-insensitive): CustomerEmail, RecipientName,
    /// RecipientPhone, DeliveryAddress, ItemDescription, Category, WeightKg, LengthCm,
    /// WidthCm, HeightCm, Amount, CodAmount, DeliveryInstructions.
    /// </summary>
    public interface IParcelImportService
    {
        Task<BulkImportResult> ImportAsync(Stream fileStream, string fileName, Guid merchantId, string? ip = null);
    }
}
