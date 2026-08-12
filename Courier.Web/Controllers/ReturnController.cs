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
    /// Return-to-origin (RTO) management. An agent or admin raises a return for an
    /// undeliverable parcel; an admin approves (optionally assigning an agent) or rejects
    /// it; the assigned agent or an admin completes it once the parcel is back with the sender.
    /// </summary>
    [Authorize(Roles = "Admin,DeliveryAgent")]
    public class ReturnController : Controller
    {
        private const int PageSize = 20;

        private readonly IReturnService _returns;
        private readonly IDeliveryService _delivery;

        public ReturnController(IReturnService returns, IDeliveryService delivery)
        {
            _returns = returns;
            _delivery = delivery;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
        private bool IsAdmin => User.IsInRole("Admin");

        private Guid CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status, int page = 1)
        {
            var agentFilter = IsAdmin ? (Guid?)null : CurrentUserId;
            var returns = await _returns.GetAllAsync(status, agentFilter, page, PageSize);

            return View(new ReturnListViewModel
            {
                Returns = returns,
                Page = page,
                HasNextPage = returns.Count == PageSize,
                Status = status,
                Title = IsAdmin ? "Returns" : "My returns",
                Subtitle = IsAdmin
                    ? "Return-to-origin requests across all parcels."
                    : "Returns assigned to you to carry back."
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var result = await _returns.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return NotFound();
            var ret = result.Data;
            if (!IsAdmin && ret.AssignedAgentId != CurrentUserId) return Forbid();

            var isAssignedAgent = ret.AssignedAgentId == CurrentUserId;
            return View(new ReturnDetailsViewModel
            {
                Return = ret,
                AgentOptions = IsAdmin ? await BuildAgentOptionsAsync() : new List<SelectListItem>(),
                CanReview = IsAdmin && ret.Status == "Requested",
                CanComplete = ret.Status == "Approved" && (IsAdmin || isAssignedAgent)
            });
        }

        // ---- Raise a return (from the delivery details screen) ----

        [HttpGet]
        public async Task<IActionResult> Request(Guid orderId)
        {
            var order = await _delivery.GetByIdAsync(orderId);
            if (!order.Success || order.Data is null) return NotFound();

            return View(new ReturnRequestViewModel
            {
                OrderId = orderId,
                Order = order.Data,
                ReasonOptions = BuildReasonOptions(null)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Request(ReturnRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var order = await _delivery.GetByIdAsync(model.OrderId);
                model.Order = order.Data;
                model.ReasonOptions = BuildReasonOptions(model.Reason);
                return View(model);
            }

            var result = await _returns.RequestAsync(model.OrderId, new CreateReturnRequest
            {
                Reason = model.Reason,
                Notes = model.Notes
            }, CurrentUserId, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not raise the return.");
                var order = await _delivery.GetByIdAsync(model.OrderId);
                model.Order = order.Data;
                model.ReasonOptions = BuildReasonOptions(model.Reason);
                return View(model);
            }

            TempData["Success"] = $"Return {result.Data.ReturnNumber} raised.";
            return RedirectToAction(nameof(Details), new { id = result.Data.ParcelReturnId });
        }

        // ---- Review (admin) ----

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(Guid id, Guid? agentId)
        {
            var result = await _returns.ApproveAsync(id, agentId, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Return approved." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(Guid id, string? notes)
        {
            var result = await _returns.RejectAsync(id, notes, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Return rejected." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- Complete (admin or assigned agent) ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(Guid id, string? notes)
        {
            var existing = await _returns.GetByIdAsync(id);
            if (!existing.Success || existing.Data is null) return NotFound();
            if (!IsAdmin && existing.Data.AssignedAgentId != CurrentUserId) return Forbid();

            var result = await _returns.CompleteAsync(id, notes, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Return completed — parcel back with sender." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- helpers ----

        private async Task<IEnumerable<SelectListItem>> BuildAgentOptionsAsync()
        {
            var agents = await _delivery.GetAgentsAsync();
            return agents.Select(a => new SelectListItem(a.Name, a.UserId.ToString()));
        }

        private IEnumerable<SelectListItem> BuildReasonOptions(string? selected)
            => _returns.GetReasons().Select(r => new SelectListItem
            {
                Text = r.Label, Value = r.Value, Selected = r.Value == selected
            });
    }
}
