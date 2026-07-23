using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    [Authorize(Roles = "Admin,BranchManager")]
    public class CustomersController : Controller
    {
        private readonly ICustomerService _customerService;
        private readonly IOrderService _orderService;

        public CustomersController(ICustomerService customerService, IOrderService orderService)
        {
            _customerService = customerService;
            _orderService = orderService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, int page = 1)
        {
            const int pageSize = 20;
            var results = await _customerService.SearchAsync(q, page, pageSize);
            return View(new CustomerSearchViewModel
            {
                Query = q,
                Results = results,
                Page = page,
                HasNextPage = results.Count == pageSize
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (!customer.Success || customer.Data is null)
                return NotFound();

            var orders = await _orderService.GetForCustomerAsync(id, 1, 50);
            var addresses = await _customerService.GetAddressesAsync(id);

            return View(new CustomerDetailViewModel
            {
                Customer = customer.Data,
                Orders = orders,
                Addresses = addresses
            });
        }
    }
}
