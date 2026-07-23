using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [Route("api/customer")]
    public class CustomerController : ApiControllerBase
    {
        private readonly ICustomerService _customerService;
        private readonly IOrderService _orderService;

        public CustomerController(ICustomerService customerService, IOrderService orderService)
        {
            _customerService = customerService;
            _orderService = orderService;
        }

        // ---- Registration ----

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] CustomerRegisterRequest request)
        {
            var result = await _customerService.RegisterAsync(request, ClientIp);
            return result.Success
                ? CreatedAtAction(nameof(GetById), new { id = result.Data!.UserId }, result.Data)
                : FromResult(result);
        }

        // ---- Search & lookup (staff) ----

        [Authorize(Roles = "Admin,BranchManager")]
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
            => Ok(await _customerService.SearchAsync(q, page, pageSize));

        [Authorize(Roles = "Admin,BranchManager")]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
            => FromResult(await _customerService.GetByIdAsync(id));

        /// <summary>A specific customer's order history (staff view).</summary>
        [Authorize(Roles = "Admin,BranchManager")]
        [HttpGet("{id:guid}/orders")]
        public async Task<IActionResult> GetCustomerOrders(Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
            => Ok(await _orderService.GetForCustomerAsync(id, page, pageSize));

        // ---- Self-service ordering / history (customer) ----

        [Authorize(Roles = "Customer")]
        [HttpPost("orders")]
        public async Task<IActionResult> BookOrder([FromBody] CreateOrderRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            var result = await _orderService.CreateAsync(request, userId, merchantId: null, ClientIp);
            return FromResult(result);
        }

        [Authorize(Roles = "Customer")]
        [HttpGet("orders")]
        public async Task<IActionResult> MyOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return Ok(await _orderService.GetForCustomerAsync(userId, page, pageSize));
        }
    }
}
