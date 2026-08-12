using Courier.BusinessLayer.Security;
using Courier.BusinessLayer.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Courier.BusinessLayer
{
    public static class DependencyInjection
    {
        /// <summary>Registers all business-layer services and security helpers.</summary>
        public static IServiceCollection AddBusinessServices(this IServiceCollection services)
        {
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddSingleton<ITokenService, TokenService>();

            services.AddScoped<IActivityLogService, ActivityLogService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IMerchantService, MerchantService>();
            services.AddScoped<ICustomerService, CustomerService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPickupService, PickupService>();
            services.AddScoped<IDeliveryService, DeliveryService>();
            services.AddScoped<IReturnService, ReturnService>();
            services.AddScoped<ITrackingService, TrackingService>();
            services.AddScoped<IAnalyticsService, AnalyticsService>();
            services.AddScoped<IParcelCategoryService, ParcelCategoryService>();
            services.AddScoped<IParcelDocumentService, ParcelDocumentService>();
            services.AddScoped<IParcelImportService, ParcelImportService>();
            services.AddSingleton<IBarcodeService, BarcodeService>();

            return services;
        }
    }
}
