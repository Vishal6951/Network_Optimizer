namespace NetworkOptimizer.Models
{
    public class NetworkStats
    {
        public double DownloadSpeedMbps { get; set; }
        public long BytesDownloaded { get; set; }
        public double DurationSeconds { get; set; }
        public DateTime TestTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public double DnsResponseTimeMs { get; set; }
    }
}
