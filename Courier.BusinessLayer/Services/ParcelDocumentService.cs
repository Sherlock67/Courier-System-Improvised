using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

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

    public class ParcelDocumentService : IParcelDocumentService
    {
        private readonly ApplicationDbContext _db;

        public ParcelDocumentService(ApplicationDbContext db) => _db = db;

        public async Task<IReadOnlyList<ParcelDocumentDto>> GetForOrderAsync(Guid orderId)
        {
            var docs = await _db.ParcelDocuments.AsNoTracking()
                .Where(d => d.OrderId == orderId)
                .OrderByDescending(d => d.UploadedAtUtc)
                .ToListAsync();
            return docs.Select(d => d.ToDto()).ToList();
        }

        public async Task<ServiceResult<ParcelDocumentDto>> GetByIdAsync(Guid documentId)
        {
            var doc = await _db.ParcelDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.ParcelDocumentId == documentId);
            return doc is null
                ? ServiceResult<ParcelDocumentDto>.Fail("Document not found.", ErrorType.NotFound)
                : ServiceResult<ParcelDocumentDto>.Ok(doc.ToDto());
        }

        public async Task<ServiceResult<ParcelDocumentDto>> AddAsync(Guid orderId, string fileName, string contentType, string storedPath, long sizeBytes, bool isImage)
        {
            if (!await _db.Orders.AnyAsync(o => o.OrderId == orderId))
                return ServiceResult<ParcelDocumentDto>.Fail("Parcel not found.", ErrorType.NotFound);

            var doc = new ParcelDocument
            {
                ParcelDocumentId = Guid.NewGuid(),
                OrderId = orderId,
                FileName = fileName,
                ContentType = contentType,
                StoredPath = storedPath,
                SizeBytes = sizeBytes,
                IsImage = isImage,
                UploadedAtUtc = DateTime.UtcNow
            };

            _db.ParcelDocuments.Add(doc);
            await _db.SaveChangesAsync();
            return ServiceResult<ParcelDocumentDto>.Ok(doc.ToDto());
        }

        public async Task<ServiceResult<ParcelDocumentDto>> DeleteAsync(Guid documentId)
        {
            var doc = await _db.ParcelDocuments.FirstOrDefaultAsync(d => d.ParcelDocumentId == documentId);
            if (doc is null)
                return ServiceResult<ParcelDocumentDto>.Fail("Document not found.", ErrorType.NotFound);

            var dto = doc.ToDto();
            _db.ParcelDocuments.Remove(doc);
            await _db.SaveChangesAsync();
            return ServiceResult<ParcelDocumentDto>.Ok(dto);
        }
    }
}
