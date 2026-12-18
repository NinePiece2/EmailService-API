namespace EmailService_API.Services
{
    public sealed class SolaceOptions
    {
        public const string SectionName = "Solace";

        public string Host { get; set; } = "";
        public string VPNName { get; set; } = "";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string Topic { get; set; } = "";
        public string TrustStoreDirectory { get; set; } = "";
    }
}
