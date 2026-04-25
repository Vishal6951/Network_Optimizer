namespace NetworkOptimizer.Models
{
    public class DnsProvider
    {
        public string Name { get; set; } = string.Empty;
        public string PrimaryDns { get; set; } = string.Empty;
        public string SecondaryDns { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public double ResponseTimeMs { get; set; } = -1;
        public string ResponseStatus { get; set; } = "Not tested";
    }
}
