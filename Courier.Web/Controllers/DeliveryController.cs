using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.DataAccessLayer.Model;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Controllers
{
    /// <summary>
    /// Delivery management. Admins assign agents, plan routes and oversee every delivery;
    /// delivery agents work their route — verify the recipient OTP, capture a signature and
    /// proof-of-delivery photo, confirm full/partial deliveries, or record a failed attempt
    /// and schedule a reattempt.
    /// </summary>
    [Authorize(Roles = "Admin,DeliveryAgent")]
    public class DeliveryController : Controller
    {
        private const int PageSize = 20;
        private const long MaxFileBytes = 5 * 1024 * 1024;
        private static readonly string[] AllowedPhotoExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        private readonly IDeliveryService _delivery;
        private readonly IParcelDocumentService _documents;
        private readonly IReturnService _returns;
        private readonly IWebHostEnvironment _env;

        public DeliveryController(IDeliveryService delivery, IParcelDocumentService documents,
            IReturnService returns, IWebHostEnvironment env)
        {
            _delivery = delivery;
            _documents = documents;
            _returns = returns;
            _env = env;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsAgent => User.IsInRole("DeliveryAgent");

        private Guid CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
            }
        }

        // ---- Landing: board for admins, route for agents ----

        [HttpGet]
        public async Task<IActionResult> Index(string? status, Guid? agentId, DateTime? routeDate, string? assigned, bool late = false, int page = 1)
        {
            if (IsAgent && !IsAdmin) return RedirectToAction(nameof(Route));

            bool? assignedFilter = assigned switch { "yes" => true, "no" => false, _ => null };
            var orders = await _delivery.GetForAdminAsync(status, agentId, routeDate, assignedFilter, late, page, PageSize);

            return View(new DeliveryBoardViewModel
            {
                Orders = orders,
                Page = page,
                HasNextPage = orders.Count == PageSize,
                Status = status,
                AgentId = agentId,
                RouteDate = routeDate,
                Assigned = assigned,
                LateOnly = late,
                AgentOptions = await BuildAgentOptionsAsync(agentId, includeAll: true),
                StatusOptions = BuildStatusOptions(status)
            });
        }

        // ---- Agent's own route ----

        [HttpGet]
        [Authorize(Roles = "DeliveryAgent,Admin")]
        public async Task<IActionResult> Route(DateTime? date)
        {
            var stops = await _delivery.GetForAgentAsync(CurrentUserId, date);
            return View(new AgentRouteViewModel
            {
                Stops = stops,
                RouteDate = date,
                ShowingToday = date is null
            });
        }

        // ---- Bulk assign (admin) ----

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkAssign(List<Guid> orderIds, Guid agentId, string? status, Guid? filterAgentId, string? assigned, bool late = false)
        {
            var result = await _delivery.BulkAssignAsync(orderIds, agentId, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success
                ? $"{result.Data} delivery(ies) assigned."
                : result.Error;
            return RedirectToAction(nameof(Index), new { status, agentId = filterAgentId, assigned, late });
        }

        // ---- Run sheet / manifest ----

        [HttpGet]
        [Authorize(Roles = "Admin,DeliveryAgent")]
        public async Task<IActionResult> Manifest(Guid? agentId, DateTime? date)
        {
            var targetAgent = IsAdmin && agentId.HasValue ? agentId.Value : CurrentUserId;
            var stops = await _delivery.GetForAgentAsync(targetAgent, date);

            var agentName = stops.FirstOrDefault()?.AssignedAgentName;
            if (string.IsNullOrWhiteSpace(agentName))
            {
                var agents = await _delivery.GetAgentsAsync();
                agentName = agents.FirstOrDefault(a => a.UserId == targetAgent)?.Name ?? "Delivery agent";
            }

            return View(new ManifestViewModel
            {
                Stops = stops,
                AgentName = agentName,
                RouteDate = date
            });
        }

        // ---- Details ----

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var result = await _delivery.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return NotFound();
            var order = result.Data;
            if (!CanAccess(order)) return Forbid();

            var active = order.Status is not ("Delivered" or "Cancelled" or "Returned");
            var activeReturn = await _returns.GetActiveForOrderAsync(id);

            return View(new DeliveryDetailsViewModel
            {
                Order = order,
                Attempts = await _delivery.GetAttemptsAsync(id),
                Documents = await _documents.GetForOrderAsync(id),
                AgentOptions = IsAdmin ? await BuildAgentOptionsAsync(order.AssignedAgentId, includeAll: false) : new List<SelectListItem>(),
                CanAssign = IsAdmin && active,
                CanDeliver = active && CanWorkDelivery(order),
                CanReattempt = active && order.Status == "Failed" && IsAdmin,
                ActiveReturn = activeReturn,
                CanReturn = active && order.Status != "ReturnInProgress" && activeReturn is null && CanWorkDelivery(order),
                SentOtp = TempData["SentOtp"] as string
            });
        }

        // ---- Assign delivery agent ----

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(Guid id, Guid agentId)
        {
            var result = await _delivery.AssignAgentAsync(id, agentId, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Delivery agent assigned." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- Route planning ----

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PlanRoute()
        {
            return View(new PlanRouteViewModel
            {
                Candidates = await LoadRouteCandidatesAsync(),
                AgentOptions = await BuildAgentOptionsAsync(null, includeAll: false)
            });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlanRoute(PlanRouteViewModel model)
        {
            if (model.AgentId is null || model.SelectedOrderIds.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Choose an agent and select at least one delivery.");
                model.Candidates = await LoadRouteCandidatesAsync();
                model.AgentOptions = await BuildAgentOptionsAsync(model.AgentId, includeAll: false);
                return View(model);
            }

            // Order the selected ids by the sequence the admin entered (fall back to selection order).
            var paired = model.SelectedOrderIds
                .Select((oid, i) => (oid, seq: i < model.Sequences.Count ? model.Sequences[i] : i + 1))
                .OrderBy(x => x.seq)
                .Select(x => x.oid)
                .ToList();

            var result = await _delivery.PlanRouteAsync(model.AgentId.Value, model.RouteDate, paired, CurrentUserId, ClientIp);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not plan the route.");
                model.Candidates = await LoadRouteCandidatesAsync();
                model.AgentOptions = await BuildAgentOptionsAsync(model.AgentId, includeAll: false);
                return View(model);
            }

            TempData["Success"] = $"Route planned — {result.Data} stop(s) assigned for {model.RouteDate:yyyy-MM-dd}.";
            return RedirectToAction(nameof(Index), new { agentId = model.AgentId, routeDate = model.RouteDate.ToString("yyyy-MM-dd") });
        }

        // ---- OTP ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendOtp(Guid id)
        {
            var order = await GuardOrderAsync(id);
            if (order is null) return Forbid();

            var result = await _delivery.SendOtpAsync(id, CurrentUserId, ClientIp);
            if (result.Success)
            {
                TempData["Success"] = "OTP sent to the recipient.";
                TempData["SentOtp"] = result.Data; // demo: surfaced so it can be entered
            }
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Confirm), new { id });
        }

        // ---- Delivery confirmation (OTP + signature + POD photo + partial) ----

        [HttpGet]
        public async Task<IActionResult> Confirm(Guid id)
        {
            var order = await GuardOrderAsync(id);
            if (order is null) return Forbid();
            if (order.Status is "Delivered" or "Cancelled" or "Returned")
            {
                TempData["Error"] = "This order is already closed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(new ConfirmDeliveryViewModel
            {
                OrderId = id,
                Order = order,
                TotalItemCount = 2,
                DeliveredItemCount = 1
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> VerifyOtp(Guid id, string? otpCode)
        {
            var order = await GuardOrderAsync(id);
            if (order is null) return Forbid();

            var result = await _delivery.VerifyOtpAsync(id, otpCode ?? string.Empty, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "OTP verified." : result.Error;
            return RedirectToAction(nameof(Confirm), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> Confirm(ConfirmDeliveryViewModel model, IFormFile? podPhoto)
        {
            var order = await GuardOrderAsync(model.OrderId);
            if (order is null) return Forbid();

            // Save the captured signature (if any) to disk.
            string? signaturePath = null;
            if (!string.IsNullOrWhiteSpace(model.SignatureDataUrl))
            {
                signaturePath = await SaveSignatureAsync(model.OrderId, model.SignatureDataUrl);
                if (signaturePath is null)
                    ModelState.AddModelError(nameof(model.SignatureDataUrl), "The signature image could not be read.");
            }

            // Validate the proof-of-delivery photo, if supplied.
            if (podPhoto is { Length: > 0 } && !IsValidPhoto(podPhoto))
                ModelState.AddModelError(nameof(podPhoto), "Proof photo must be an image under 5 MB.");

            if (!ModelState.IsValid)
            {
                model.Order = order;
                return View(model);
            }

            var result = await _delivery.ConfirmDeliveryAsync(model.OrderId, new ConfirmDeliveryRequest
            {
                IsPartial = model.IsPartial,
                DeliveredItemCount = model.DeliveredItemCount,
                TotalItemCount = model.TotalItemCount,
                Notes = model.Notes
            }, signaturePath, CurrentUserId, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not confirm delivery.");
                model.Order = order;
                return View(model);
            }

            // Store the proof-of-delivery photo as an order document.
            if (podPhoto is { Length: > 0 })
            {
                var (storedPath, isImage) = await SavePhotoAsync(model.OrderId, podPhoto);
                await _documents.AddAsync(model.OrderId, $"POD-{podPhoto.FileName}",
                    podPhoto.ContentType ?? "image/jpeg", storedPath, podPhoto.Length, isImage);
            }

            TempData["Success"] = model.IsPartial ? "Partial delivery recorded." : "Delivery confirmed.";
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
        }

        // ---- Failed delivery ----

        [HttpGet]
        public async Task<IActionResult> Fail(Guid id)
        {
            var order = await GuardOrderAsync(id);
            if (order is null) return Forbid();
            if (order.Status is "Delivered" or "Cancelled" or "Returned")
            {
                TempData["Error"] = "This order is already closed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(new FailDeliveryViewModel
            {
                OrderId = id,
                Order = order,
                ReasonOptions = BuildReasonOptions(null)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Fail(FailDeliveryViewModel model)
        {
            var order = await GuardOrderAsync(model.OrderId);
            if (order is null) return Forbid();

            if (!ModelState.IsValid)
            {
                model.Order = order;
                model.ReasonOptions = BuildReasonOptions(model.Reason);
                return View(model);
            }

            var result = await _delivery.FailDeliveryAsync(model.OrderId, new FailDeliveryRequest
            {
                Reason = model.Reason,
                Notes = model.Notes,
                ReattemptDate = model.ReattemptDate
            }, CurrentUserId, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not record the failed delivery.");
                model.Order = order;
                model.ReasonOptions = BuildReasonOptions(model.Reason);
                return View(model);
            }

            TempData["Success"] = "Failed delivery recorded" + (model.ReattemptDate.HasValue ? " and reattempt scheduled." : ".");
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
        }

        // ---- Reattempt scheduling (admin) ----

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reattempt(Guid id, DateTime reattemptDate)
        {
            var result = await _delivery.ScheduleReattemptAsync(id, reattemptDate, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Reattempt scheduled." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- access + helpers ----

        private bool CanAccess(OrderDto order)
            => IsAdmin || (IsAgent && order.AssignedAgentId == CurrentUserId);

        private bool CanWorkDelivery(OrderDto order)
            => IsAdmin || (IsAgent && order.AssignedAgentId == CurrentUserId);

        /// <summary>Loads an order and enforces that the caller may act on its delivery.</summary>
        private async Task<OrderDto?> GuardOrderAsync(Guid id)
        {
            var result = await _delivery.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return null;
            return CanWorkDelivery(result.Data) ? result.Data : null;
        }

        private async Task<IReadOnlyList<OrderDto>> LoadRouteCandidatesAsync()
        {
            var all = await _delivery.GetForAdminAsync(null, null, null, null, false, 1, 200);
            return all.Where(o => o.Status is not ("Delivered" or "Cancelled" or "Returned")).ToList();
        }

        private async Task<IEnumerable<SelectListItem>> BuildAgentOptionsAsync(Guid? selected, bool includeAll)
        {
            var agents = await _delivery.GetAgentsAsync();
            var items = new List<SelectListItem>();
            if (includeAll) items.Add(new SelectListItem("All agents", ""));
            items.AddRange(agents.Select(a => new SelectListItem
            {
                Text = a.ActiveDeliveries > 0 ? $"{a.Name} ({a.ActiveDeliveries} active)" : a.Name,
                Value = a.UserId.ToString(),
                Selected = selected.HasValue && selected.Value == a.UserId
            }));
            return items;
        }

        private static IEnumerable<SelectListItem> BuildStatusOptions(string? selected)
        {
            var items = new List<SelectListItem> { new("All statuses", "") };
            items.AddRange(Enum.GetNames<OrderStatus>().Select(s => new SelectListItem
            {
                Text = s, Value = s, Selected = s == selected
            }));
            return items;
        }

        private IEnumerable<SelectListItem> BuildReasonOptions(string? selected)
            => _delivery.GetFailureReasons().Select(r => new SelectListItem
            {
                Text = r.Label, Value = r.Value, Selected = r.Value == selected
            });

        private string WebRoot => _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

        private async Task<string?> SaveSignatureAsync(Guid orderId, string dataUrl)
        {
            // Expect "data:image/png;base64,XXXX".
            var comma = dataUrl.IndexOf(',');
            if (comma < 0 || !dataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return null;

            byte[] bytes;
            try { bytes = Convert.FromBase64String(dataUrl[(comma + 1)..]); }
            catch { return null; }
            if (bytes.Length == 0 || bytes.Length > MaxFileBytes) return null;

            var relDir = Path.Combine("uploads", "deliveries", orderId.ToString());
            Directory.CreateDirectory(Path.Combine(WebRoot, relDir));
            var relPath = Path.Combine(relDir, $"signature-{Guid.NewGuid():N}.png").Replace('\\', '/');
            await System.IO.File.WriteAllBytesAsync(Path.Combine(WebRoot, relPath.Replace('/', Path.DirectorySeparatorChar)), bytes);
            return relPath;
        }

        private async Task<(string storedPath, bool isImage)> SavePhotoAsync(Guid orderId, IFormFile file)
        {
            var relDir = Path.Combine("uploads", "parcels", orderId.ToString());
            Directory.CreateDirectory(Path.Combine(WebRoot, relDir));
            var storedName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
            var relPath = Path.Combine(relDir, storedName).Replace('\\', '/');
            await using (var fs = new FileStream(Path.Combine(WebRoot, relPath.Replace('/', Path.DirectorySeparatorChar)), FileMode.Create))
                await file.CopyToAsync(fs);
            var isImage = file.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? true;
            return (relPath, isImage);
        }

        private static bool IsValidPhoto(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            return AllowedPhotoExtensions.Contains(ext) && file.Length <= MaxFileBytes;
        }
    }
}
