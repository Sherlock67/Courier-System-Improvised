using Courier.api.Security;
using Courier.BusinessLayer.Common;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected Guid? CurrentUserId => User.GetUserId();

        protected string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        /// <summary>Maps a data-bearing service result to the appropriate HTTP response.</summary>
        protected IActionResult FromResult<T>(ServiceResult<T> result)
        {
            if (result.Success)
                return Ok(result.Data);
            return Error(result);
        }

        /// <summary>Maps a non-data service result to the appropriate HTTP response.</summary>
        protected IActionResult FromResult(ServiceResult result, object? okBody = null)
        {
            if (result.Success)
                return okBody is null ? NoContent() : Ok(okBody);
            return Error(result);
        }

        private IActionResult Error(ServiceResult result)
        {
            var message = result.Error ?? "Request failed.";
            return result.ErrorType switch
            {
                ErrorType.Validation => BadRequest(new { error = message }),
                ErrorType.Unauthorized => Unauthorized(new { error = message }),
                ErrorType.NotFound => NotFound(new { error = message }),
                ErrorType.Conflict => Conflict(new { error = message }),
                _ => BadRequest(new { error = message })
            };
        }
    }
}
