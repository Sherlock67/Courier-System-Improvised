using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Controllers
{
    /// <summary>
    /// Parcel management for merchants: create parcels (with images/documents), bulk
    /// upload from CSV/Excel, and view tracking numbers with barcode/QR labels.
    /// </summary>
    [Authorize(Roles = "Merchant")]
    public class ParcelsController : Controller
    {
        private const long MaxFileBytes = 5 * 1024 * 1024; // 5 MB per file
        private static readonly string[] AllowedExtensions =
            { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf" };

        private readonly IOrderService _orderService;
        private readonly IMerchantService _merchantService;
        private readonly ICustomerService _customerService;
        private readonly IParcelCategoryService _categoryService;
        private readonly IParcelDocumentService _documentService;
        private readonly IParcelImportService _importService;
        private readonly IBarcodeService _barcodeService;
        private readonly IWebHostEnvironment _env;

        public ParcelsController(
            IOrderService orderService,
            IMerchantService merchantService,
            ICustomerService customerService,
            IParcelCategoryService categoryService,
            IParcelDocumentService documentService,
            IParcelImportService importService,
            IBarcodeService barcodeService,
            IWebHostEnvironment env)
        {
            _orderService = orderService;
            _merchantService = merchantService;
            _customerService = customerService;
            _categoryService = categoryService;
            _documentService = documentService;
            _importService = importService;
            _barcodeService = barcodeService;
            _env = env;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        private Guid CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
            }
        }

        private async Task<Guid?> GetMerchantIdAsync()
        {
            var merchant = await _merchantService.GetByUserIdAsync(CurrentUserId);
            return merchant.Success && merchant.Data is not null ? merchant.Data.MerchantId : null;
        }

        // ---- List & search ----

        [HttpGet]
        public async Task<IActionResult> Index(string? q, Guid? categoryId, string? status, int page = 1)
        {
            var merchantId = await GetMerchantIdAsync();
            if (merchantId is null) return NotFound();

            const int pageSize = 20;
            var parcels = await _orderService.SearchForMerchantAsync(merchantId.Value, q, categoryId, status, page, pageSize);

            return View(new ParcelListViewModel
            {
                Parcels = parcels,
                Page = page,
                HasNextPage = parcels.Count == pageSize,
                Query = q,
                CategoryId = categoryId,
                Status = status,
                CategoryOptions = await BuildCategoryOptionsAsync(categoryId, includeAll: true),
                StatusOptions = BuildStatusOptions(status)
            });
        }

        // ---- Create ----

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View(new ParcelCreateViewModel
            {
                CustomerOptions = await BuildCustomerOptionsAsync(),
                CategoryOptions = await BuildCategoryOptionsAsync(null, includeAll: false)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> Create(ParcelCreateViewModel model)
        {
            var merchantId = await GetMerchantIdAsync();
            if (merchantId is null) return NotFound();

            ValidateFiles(model.Files);

            if (!ModelState.IsValid)
            {
                model.CustomerOptions = await BuildCustomerOptionsAsync();
                model.CategoryOptions = await BuildCategoryOptionsAsync(model.ParcelCategoryId, includeAll: false);
                return View(model);
            }

            var result = await _orderService.CreateAsync(new CreateOrderRequest
            {
                CustomerId = model.CustomerId,
                RecipientName = model.RecipientName,
                RecipientPhone = model.RecipientPhone ?? string.Empty,
                DeliveryAddress = model.DeliveryAddress,
                ItemDescription = model.ItemDescription,
                ParcelCategoryId = model.ParcelCategoryId,
                WeightKg = model.WeightKg,
                LengthCm = model.LengthCm,
                WidthCm = model.WidthCm,
                HeightCm = model.HeightCm,
                DeliveryInstructions = model.DeliveryInstructions,
                Amount = model.Amount,
                CodAmount = model.CodAmount
            }, model.CustomerId, merchantId.Value, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create parcel.");
                model.CustomerOptions = await BuildCustomerOptionsAsync();
                model.CategoryOptions = await BuildCategoryOptionsAsync(model.ParcelCategoryId, includeAll: false);
                return View(model);
            }

            // Persist any uploaded images/documents against the new parcel.
            if (model.Files is { Count: > 0 })
            {
                foreach (var file in model.Files.Where(f => f.Length > 0))
                {
                    var (storedPath, isImage) = await SaveFileAsync(result.Data.OrderId, file);
                    await _documentService.AddAsync(result.Data.OrderId, file.FileName, file.ContentType ?? "application/octet-stream",
                        storedPath, file.Length, isImage);
                }
            }

            TempData["Success"] = $"Parcel {result.Data.TrackingNumber} created.";
            return RedirectToAction(nameof(Details), new { id = result.Data.OrderId });
        }

        // ---- Details / label ----

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var parcel = await LoadOwnedParcelAsync(id);
            if (parcel is null) return NotFound();

            return View(new ParcelDetailsViewModel
            {
                Parcel = parcel,
                Documents = await _documentService.GetForOrderAsync(id),
                BarcodeSvg = _barcodeService.Code128Svg(parcel.TrackingNumber),
                QrSvg = _barcodeService.QrSvg(parcel.TrackingNumber),
                AllowedStatuses = Enum.TryParse<Courier.DataAccessLayer.Model.OrderStatus>(parcel.Status, out var current)
                    ? OrderService.GetMerchantTransitions(current).Select(s => s.ToString()).ToList()
                    : new List<string>()
            });
        }

        // ---- Status ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(Guid id, string status, string? location)
        {
            var merchantId = await GetMerchantIdAsync();
            if (merchantId is null) return NotFound();

            var result = await _orderService.MerchantUpdateStatusAsync(
                id, merchantId.Value, status ?? string.Empty, CurrentUserId, location, ClientIp);

            if (result.ErrorType == Courier.BusinessLayer.Common.ErrorType.NotFound) return NotFound();

            if (result.Success)
                TempData["Success"] = status == "Cancelled" ? "Parcel cancelled." : $"Parcel marked {status}.";
            else
                TempData["Error"] = result.Error ?? "Could not update the parcel.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Label(Guid id)
        {
            var parcel = await LoadOwnedParcelAsync(id);
            if (parcel is null) return NotFound();

            return View(new ParcelDetailsViewModel
            {
                Parcel = parcel,
                BarcodeSvg = _barcodeService.Code128Svg(parcel.TrackingNumber, moduleWidth: 2, height: 90),
                QrSvg = _barcodeService.QrSvg(parcel.TrackingNumber, moduleSize: 5)
            });
        }

        [HttpGet]
        public async Task<IActionResult> Barcode(Guid id)
        {
            var parcel = await LoadOwnedParcelAsync(id);
            if (parcel is null) return NotFound();
            return Content(_barcodeService.Code128Svg(parcel.TrackingNumber), "image/svg+xml");
        }

        [HttpGet]
        public async Task<IActionResult> Qr(Guid id)
        {
            var parcel = await LoadOwnedParcelAsync(id);
            if (parcel is null) return NotFound();
            return Content(_barcodeService.QrSvg(parcel.TrackingNumber), "image/svg+xml");
        }

        // ---- Documents ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> UploadDocument(Guid id, List<IFormFile>? files)
        {
            var parcel = await LoadOwnedParcelAsync(id);
            if (parcel is null) return NotFound();

            ValidateFiles(files);
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                                    ?? "Invalid file.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (files is { Count: > 0 })
            {
                foreach (var file in files.Where(f => f.Length > 0))
                {
                    var (storedPath, isImage) = await SaveFileAsync(id, file);
                    await _documentService.AddAsync(id, file.FileName, file.ContentType ?? "application/octet-stream",
                        storedPath, file.Length, isImage);
                }
                TempData["Success"] = "File(s) uploaded.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadDocument(Guid id)
        {
            var doc = await _documentService.GetByIdAsync(id);
            if (!doc.Success || doc.Data is null) return NotFound();

            // Ownership: the parcel the document belongs to must be this merchant's.
            var parcel = await LoadOwnedParcelAsync(doc.Data.OrderId);
            if (parcel is null) return NotFound();

            var absPath = Path.Combine(WebRoot, doc.Data.StoredPath.Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(absPath)) return NotFound();

            var bytes = await System.IO.File.ReadAllBytesAsync(absPath);
            return File(bytes, doc.Data.ContentType, doc.Data.FileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            var doc = await _documentService.GetByIdAsync(id);
            if (!doc.Success || doc.Data is null) return NotFound();

            var parcel = await LoadOwnedParcelAsync(doc.Data.OrderId);
            if (parcel is null) return NotFound();

            var removed = await _documentService.DeleteAsync(id);
            if (removed.Success && removed.Data is not null)
            {
                var absPath = Path.Combine(WebRoot, removed.Data.StoredPath.Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(absPath))
                {
                    try { System.IO.File.Delete(absPath); } catch { /* best-effort */ }
                }
                TempData["Success"] = "Document removed.";
            }

            return RedirectToAction(nameof(Details), new { id = doc.Data.OrderId });
        }

        // ---- Bulk upload ----

        [HttpGet]
        public IActionResult BulkUpload() => View(new ParcelBulkUploadViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(20 * 1024 * 1024)]
        public async Task<IActionResult> BulkUpload(ParcelBulkUploadViewModel model)
        {
            var merchantId = await GetMerchantIdAsync();
            if (merchantId is null) return NotFound();

            if (model.File is null || model.File.Length == 0)
            {
                ModelState.AddModelError(nameof(model.File), "Please choose a CSV or Excel file.");
                return View(model);
            }

            var ext = Path.GetExtension(model.File.FileName).ToLowerInvariant();
            if (ext is not (".csv" or ".xlsx"))
            {
                ModelState.AddModelError(nameof(model.File), "Only .csv and .xlsx files are supported.");
                return View(model);
            }

            await using var stream = model.File.OpenReadStream();
            model.Result = await _importService.ImportAsync(stream, model.File.FileName, merchantId.Value, ClientIp);

            if (model.Result.Created > 0)
                TempData["Success"] = $"{model.Result.Created} parcel(s) imported.";

            return View(model);
        }

        [HttpGet]
        public IActionResult Template()
        {
            const string header = "CustomerEmail,RecipientName,RecipientPhone,DeliveryAddress,ItemDescription,Category,WeightKg,LengthCm,WidthCm,HeightCm,Amount,CodAmount,DeliveryInstructions";
            const string sample = "customer@courier.local,Cathy Customer,01711111111,\"45 Green Road, Dhaka\",Books,Documents,1.5,30,22,8,1200,1200,Leave at reception";
            var csv = header + "\n" + sample + "\n";
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "parcel-bulk-template.csv");
        }

        // ---- helpers ----

        private string WebRoot => _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

        private async Task<OrderDto?> LoadOwnedParcelAsync(Guid orderId)
        {
            var merchantId = await GetMerchantIdAsync();
            if (merchantId is null) return null;

            var result = await _orderService.GetByIdAsync(orderId);
            if (!result.Success || result.Data is null || result.Data.MerchantId != merchantId.Value)
                return null;
            return result.Data;
        }

        private async Task<(string storedPath, bool isImage)> SaveFileAsync(Guid orderId, IFormFile file)
        {
            var relDir = Path.Combine("uploads", "parcels", orderId.ToString());
            var absDir = Path.Combine(WebRoot, relDir);
            Directory.CreateDirectory(absDir);

            var ext = Path.GetExtension(file.FileName);
            var storedName = $"{Guid.NewGuid():N}{ext}";
            var absPath = Path.Combine(absDir, storedName);

            await using (var fs = new FileStream(absPath, FileMode.Create))
                await file.CopyToAsync(fs);

            var relPath = Path.Combine(relDir, storedName).Replace('\\', '/');
            var isImage = file.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false;
            return (relPath, isImage);
        }

        private void ValidateFiles(List<IFormFile>? files)
        {
            if (files is null) return;
            foreach (var file in files.Where(f => f.Length > 0))
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                    ModelState.AddModelError(nameof(ParcelCreateViewModel.Files),
                        $"'{file.FileName}' has an unsupported type. Allowed: images and PDF.");
                else if (file.Length > MaxFileBytes)
                    ModelState.AddModelError(nameof(ParcelCreateViewModel.Files),
                        $"'{file.FileName}' is larger than 5 MB.");
            }
        }

        private async Task<IEnumerable<SelectListItem>> BuildCustomerOptionsAsync()
        {
            var customers = await _customerService.SearchAsync(null, 1, 200);
            return customers.Select(c => new SelectListItem(
                $"{c.FirstName} {c.LastName} ({c.Email})", c.UserId.ToString()));
        }

        private async Task<IEnumerable<SelectListItem>> BuildCategoryOptionsAsync(Guid? selected, bool includeAll)
        {
            var categories = await _categoryService.GetAllAsync(activeOnly: true);
            var items = new List<SelectListItem>();
            if (includeAll) items.Add(new SelectListItem("All categories", ""));
            items.AddRange(categories.Select(c => new SelectListItem
            {
                Text = c.Name,
                Value = c.ParcelCategoryId.ToString(),
                Selected = selected.HasValue && selected.Value == c.ParcelCategoryId
            }));
            return items;
        }

        private static IEnumerable<SelectListItem> BuildStatusOptions(string? selected)
        {
            var items = new List<SelectListItem> { new("All statuses", "") };
            items.AddRange(Enum.GetNames<Courier.DataAccessLayer.Model.OrderStatus>()
                .Select(s => new SelectListItem { Text = s, Value = s, Selected = s == selected }));
            return items;
        }
    }
}
