namespace Courier.BusinessLayer.Security
{
    /// <summary>Binds to the "Jwt" section of configuration.</summary>
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        public string Key { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int ExpiresInMinutes { get; set; } = 60;
    }
}
