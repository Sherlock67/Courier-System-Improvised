using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    public class UsersController : ApiControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>Lists the roles available for assignment.</summary>
        [Authorize(Roles = "Admin,BranchManager")]
        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
            => Ok(await _userService.GetRolesAsync());

        /// <summary>Lists users, optionally filtered by role, with paging.</summary>
        [Authorize(Roles = "Admin,BranchManager")]
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? roleId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _userService.GetAllAsync(roleId, page, pageSize));

        [Authorize(Roles = "Admin,BranchManager")]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
            => FromResult(await _userService.GetByIdAsync(id));

        /// <summary>Creates a user with an explicit role (admin only).</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
        {
            if (CurrentUserId is not Guid actorId) return Unauthorized();
            var result = await _userService.CreateAsync(request, actorId, ClientIp);
            return result.Success
                ? CreatedAtAction(nameof(GetById), new { id = result.Data!.UserId }, result.Data)
                : FromResult(result);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request)
        {
            if (CurrentUserId is not Guid actorId) return Unauthorized();
            return FromResult(await _userService.UpdateAsync(id, request, actorId, ClientIp));
        }

        /// <summary>Changes a user's role.</summary>
        [HttpPut("{id:guid}/role")]
        public async Task<IActionResult> ChangeRole(Guid id, [FromBody] ChangeRoleRequest request)
        {
            if (CurrentUserId is not Guid actorId) return Unauthorized();
            return FromResult(await _userService.ChangeRoleAsync(id, request.RoleId, actorId, ClientIp));
        }

        /// <summary>Activates a user account.</summary>
        [HttpPost("{id:guid}/activate")]
        public async Task<IActionResult> Activate(Guid id)
        {
            if (CurrentUserId is not Guid actorId) return Unauthorized();
            return FromResult(await _userService.SetActiveAsync(id, true, actorId, ClientIp));
        }

        /// <summary>Deactivates a user account and revokes their sessions.</summary>
        [HttpPost("{id:guid}/deactivate")]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            if (CurrentUserId is not Guid actorId) return Unauthorized();
            return FromResult(await _userService.SetActiveAsync(id, false, actorId, ClientIp));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (CurrentUserId is not Guid actorId) return Unauthorized();
            var result = await _userService.DeleteAsync(id, actorId, ClientIp);
            return FromResult(result, new { message = "User deleted." });
        }
    }
}
