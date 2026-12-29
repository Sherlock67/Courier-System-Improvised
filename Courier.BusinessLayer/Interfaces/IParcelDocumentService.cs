using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Persists parcel document metadata. The binary itself is written to disk by the
    /// web layer (which owns wwwroot); this service only records the row and hands the
    /// stored path back on delete so the caller can remove the physical file.
    /// </summary>
    public interface IParcelDocumentService
    {
        Task<IReadOnlyList<ParcelDocumentDto>> GetForOrderAsync(Guid orderId);
        Task<ServiceResult<ParcelDocumentDto>> GetByIdAsync(Guid documentId);
        Task<ServiceResult<ParcelDocumentDto>> AddAsync(Guid orderId, string fileName, string contentType, string storedPath, long sizeBytes, bool isImage);
        Task<ServiceResult<ParcelDocumentDto>> DeleteAsync(Guid documentId);
    }
}
