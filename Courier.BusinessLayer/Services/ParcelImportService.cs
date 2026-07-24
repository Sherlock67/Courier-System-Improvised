using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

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

    public class ParcelImportService : IParcelImportService
    {
        private readonly ApplicationDbContext _db;
        private readonly IOrderService _orderService;

        public ParcelImportService(ApplicationDbContext db, IOrderService orderService)
        {
            _db = db;
            _orderService = orderService;
        }

        public async Task<BulkImportResult> ImportAsync(Stream fileStream, string fileName, Guid merchantId, string? ip = null)
        {
            List<Dictionary<string, string>> rows;
            try
            {
                rows = fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                    ? ReadExcel(fileStream)
                    : ReadCsv(fileStream);
            }
            catch (Exception ex)
            {
                return new BulkImportResult
                {
                    TotalRows = 0,
                    Created = 0,
                    Errors = { new BulkImportError { Row = 0, Message = $"Could not read the file: {ex.Message}" } }
                };
            }

            // Cache the active categories once (name -> id, case-insensitive).
            var categories = await _db.ParcelCategories
                .Where(c => c.IsActive)
                .ToDictionaryAsync(c => c.Name.ToLowerInvariant(), c => c.ParcelCategoryId);

            var errors = new List<BulkImportError>();
            var trackingNumbers = new List<string>();
            var created = 0;

            for (var index = 0; index < rows.Count; index++)
            {
                var rowNo = index + 1; // 1-based, excludes header
                var row = rows[index];

                var email = Get(row, "customeremail");
                var recipientName = Get(row, "recipientname");
                var deliveryAddress = Get(row, "deliveryaddress");

                if (string.IsNullOrWhiteSpace(email) &&
                    string.IsNullOrWhiteSpace(recipientName) &&
                    string.IsNullOrWhiteSpace(deliveryAddress))
                    continue; // skip fully blank rows

                if (string.IsNullOrWhiteSpace(email))
                {
                    errors.Add(new BulkImportError { Row = rowNo, Message = "CustomerEmail is required." });
                    continue;
                }
                if (string.IsNullOrWhiteSpace(recipientName))
                {
                    errors.Add(new BulkImportError { Row = rowNo, Message = "RecipientName is required." });
                    continue;
                }
                if (string.IsNullOrWhiteSpace(deliveryAddress))
                {
                    errors.Add(new BulkImportError { Row = rowNo, Message = "DeliveryAddress is required." });
                    continue;
                }

                var customer = await _db.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Email == email);
                if (customer is null)
                {
                    errors.Add(new BulkImportError { Row = rowNo, Message = $"No customer found with email '{email}'." });
                    continue;
                }

                Guid? categoryId = null;
                var categoryName = Get(row, "category");
                if (!string.IsNullOrWhiteSpace(categoryName))
                {
                    if (categories.TryGetValue(categoryName.ToLowerInvariant(), out var cid))
                        categoryId = cid;
                    else
                    {
                        errors.Add(new BulkImportError { Row = rowNo, Message = $"Unknown category '{categoryName}'." });
                        continue;
                    }
                }

                if (!TryDecimal(Get(row, "weightkg"), out var weight, out var wErr))
                { errors.Add(new BulkImportError { Row = rowNo, Message = $"WeightKg: {wErr}" }); continue; }
                if (!TryDecimal(Get(row, "lengthcm"), out var length, out _)) length = null;
                if (!TryDecimal(Get(row, "widthcm"), out var width, out _)) width = null;
                if (!TryDecimal(Get(row, "heightcm"), out var height, out _)) height = null;
                if (!TryDecimal(Get(row, "amount"), out var amount, out var aErr))
                { errors.Add(new BulkImportError { Row = rowNo, Message = $"Amount: {aErr}" }); continue; }
                if (!TryDecimal(Get(row, "codamount"), out var cod, out var cErr))
                { errors.Add(new BulkImportError { Row = rowNo, Message = $"CodAmount: {cErr}" }); continue; }

                var request = new CreateOrderRequest
                {
                    CustomerId = customer.UserId,
                    RecipientName = recipientName,
                    RecipientPhone = Get(row, "recipientphone"),
                    DeliveryAddress = deliveryAddress,
                    ItemDescription = NullIfBlank(Get(row, "itemdescription")),
                    ParcelCategoryId = categoryId,
                    WeightKg = weight,
                    LengthCm = length,
                    WidthCm = width,
                    HeightCm = height,
                    DeliveryInstructions = NullIfBlank(Get(row, "deliveryinstructions")),
                    Amount = amount ?? 0m,
                    CodAmount = cod ?? 0m
                };

                var result = await _orderService.CreateAsync(request, customer.UserId, merchantId, ip);
                if (result.Success && result.Data is not null)
                {
                    created++;
                    trackingNumbers.Add(result.Data.TrackingNumber);
                }
                else
                {
                    errors.Add(new BulkImportError { Row = rowNo, Message = result.Error ?? "Could not create parcel." });
                }
            }

            return new BulkImportResult
            {
                TotalRows = rows.Count,
                Created = created,
                Errors = errors,
                TrackingNumbers = trackingNumbers
            };
        }

        // ---- parsing helpers ----

        private static string Get(Dictionary<string, string> row, string key)
            => row.TryGetValue(key, out var v) ? v.Trim() : string.Empty;

        private static string? NullIfBlank(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

        private static bool TryDecimal(string raw, out decimal? value, out string error)
        {
            value = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(raw)) return true; // blank is allowed -> null
            if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d >= 0)
            {
                value = d;
                return true;
            }
            error = $"'{raw}' is not a valid non-negative number.";
            return false;
        }

        private static List<Dictionary<string, string>> ReadExcel(Stream stream)
        {
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheets.First();
            var rangeUsed = ws.RangeUsed();
            var result = new List<Dictionary<string, string>>();
            if (rangeUsed is null) return result;

            var rows = rangeUsed.RowsUsed().ToList();
            if (rows.Count == 0) return result;

            var headers = rows[0].Cells().Select(c => c.GetString().Trim().ToLowerInvariant()).ToList();

            for (var r = 1; r < rows.Count; r++)
            {
                var dict = new Dictionary<string, string>();
                var cells = rows[r].Cells(1, headers.Count).ToList();
                for (var c = 0; c < headers.Count; c++)
                {
                    if (string.IsNullOrEmpty(headers[c])) continue;
                    dict[headers[c]] = c < cells.Count ? cells[c].GetString() : string.Empty;
                }
                result.Add(dict);
            }
            return result;
        }

        private static List<Dictionary<string, string>> ReadCsv(Stream stream)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var result = new List<Dictionary<string, string>>();
            string? headerLine = reader.ReadLine();
            if (headerLine is null) return result;

            var headers = SplitCsvLine(headerLine).Select(h => h.Trim().ToLowerInvariant()).ToList();

            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var fields = SplitCsvLine(line);
                var dict = new Dictionary<string, string>();
                for (var c = 0; c < headers.Count; c++)
                {
                    if (string.IsNullOrEmpty(headers[c])) continue;
                    dict[headers[c]] = c < fields.Count ? fields[c] : string.Empty;
                }
                result.Add(dict);
            }
            return result;
        }

        /// <summary>Splits one CSV line, honouring double-quoted fields and "" escapes.</summary>
        private static List<string> SplitCsvLine(string line)
        {
            var fields = new List<string>();
            var sb = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < line.Length; i++)
            {
                var ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(ch);
                }
                else
                {
                    if (ch == '"') inQuotes = true;
                    else if (ch == ',') { fields.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(ch);
                }
            }
            fields.Add(sb.ToString());
            return fields;
        }
    }
}
