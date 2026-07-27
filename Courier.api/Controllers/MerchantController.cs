using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    /// <summary>
    /// Merchant self-service and integration API. Merchants authenticate with the same JWT
    /// issued at login (Role = Merchant) and use these endpoints to manage their profile and
    /// push/track shipments programmatically.
    /// </summary>
    [Route("api/merchant")]
    public class MerchantController : ApiControllerBase
    {
        private readonly IMerchantService _merchantService;
        private readonly IOrderService _orderService;

        public MerchantController(IMerchantService merchantService, IOrderService orderService)
        {
            _merchantService = merchantService;
            _orderService = orderService;
        }

        // ---- Registration ----

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] MerchantRegisterRequest request)
        {
            var result = await _merchantService.RegisterAsync(request, ClientIp);
            return result.Success
                ? CreatedAtAction(nameof(Me), null, result.Data)
                : FromResult(result);
        }

        // ---- Profile ----

        [Authorize(Roles = "Merchant")]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return FromResult(await _merchantService.GetByUserIdAsync(userId));
        }

        [Authorize(Roles = "Merchant")]
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateMerchantRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return FromResult(await _merchantService.UpdateAsync(userId, request, ClientIp));
        }

        // ---- Orders (integration) ----

        [Authorize(Roles = "Merchant")]
        [HttpPost("orders")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();

            var merchant = await _merchantService.GetByUserIdAsync(userId);
            if (!merchant.Success || merchant.Data is null)
                return FromResult(merchant);

            if (request.CustomerId is not Guid customerId)
                return BadRequest(new { error = "customerId is required for merchant orders." });

            var result = await _orderService.CreateAsync(request, customerId, merchant.Data.MerchantId, ClientIp);
            return result.Success
                ? CreatedAtAction(nameof(GetOrder), new { id = result.Data!.OrderId }, result.Data)
                : FromResult(result);
        }

        [Authorize(Roles = "Merchant")]
        [HttpGet("orders")]
        public async Task<IActionResult> GetOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();

            var merchant = await _merchantService.GetByUserIdAsync(userId);
            if (!merchant.Success || merchant.Data is null)
                return FromResult(merchant);

            return Ok(await _orderService.GetForMerchantAsync(merchant.Data.MerchantId, page, pageSize));
        }

        [Authorize(Roles = "Merchant")]
        [HttpGet("orders/{id:guid}")]
        public async Task<IActionResult> GetOrder(Guid id)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();

            var merchant = await _merchantService.GetByUserIdAsync(userId);
            if (!merchant.Success || merchant.Data is null)
                return FromResult(merchant);

            var result = await _orderService.GetByIdAsync(id);
            if (result.Success && result.Data!.MerchantId != merchant.Data.MerchantId)
                return NotFound(new { error = "Order not found." });

            return FromResult(result);
        }

        [Authorize(Roles = "Merchant")]
        [HttpPut("orders/{id:guid}/status")]
        public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();

            var merchant = await _merchantService.GetByUserIdAsync(userId);
            if (!merchant.Success || merchant.Data is null)
                return FromResult(merchant);

            var existing = await _orderService.GetByIdAsync(id);
            if (!existing.Success) return FromResult(existing);
            if (existing.Data!.MerchantId != merchant.Data.MerchantId)
                return NotFound(new { error = "Order not found." });

            return FromResult(await _orderService.UpdateStatusAsync(id, request.Status, ClientIp, userId, request.Location));
        }

        // ---- Admin listing ----

        [Authorize(Roles = "Admin")]
        [HttpGet("list")]
        public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
            => Ok(await _merchantService.ListAsync(search, page, pageSize));
    }
}
