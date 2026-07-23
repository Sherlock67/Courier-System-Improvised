using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    /// <summary>The authenticated user's own address book.</summary>
    [Authorize]
    [Route("api/addresses")]
    public class AddressesController : ApiControllerBase
    {
        private readonly ICustomerService _customerService;

        public AddressesController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return Ok(await _customerService.GetAddressesAsync(userId));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return FromResult(await _customerService.GetAddressAsync(userId, id));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SaveAddressRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            var result = await _customerService.AddAddressAsync(userId, request, ClientIp);
            return result.Success
                ? CreatedAtAction(nameof(Get), new { id = result.Data!.CustomerAddressId }, result.Data)
                : FromResult(result);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveAddressRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return FromResult(await _customerService.UpdateAddressAsync(userId, id, request, ClientIp));
        }

        [HttpPost("{id:guid}/default")]
        public async Task<IActionResult> SetDefault(Guid id)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            var result = await _customerService.SetDefaultAddressAsync(userId, id, ClientIp);
            return FromResult(result, new { message = "Default address set." });
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            var result = await _customerService.DeleteAddressAsync(userId, id, ClientIp);
            return FromResult(result, new { message = "Address deleted." });
        }
    }
}
