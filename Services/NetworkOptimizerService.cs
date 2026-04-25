using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using NetworkOptimizer.Models;

namespace NetworkOptimizer.Services
{
    public static class NetworkOptimizerService
    {
        private static CancellationTokenSource? _continuousTestCancellation;

        public static List<DnsProvider> GetDnsProviders()
        {
            return new List<DnsProvider>
            {
                new DnsProvider
                {
                    Name = "Cloudflare",
                    PrimaryDns = "1.1.1.1",
                    SecondaryDns = "1.0.0.1",
                    Description = "Fast, privacy-focused DNS"
                },
                new DnsProvider
                {
                    Name = "Google",
                    PrimaryDns = "8.8.8.8",
                    SecondaryDns = "8.8.4.4",
                    Description = "Google's public DNS service"
                },
                new DnsProvider
                {
                    Name = "Quad9",
                    PrimaryDns = "9.9.9.9",
                    SecondaryDns = "149.112.112.112",
                    Description = "Security-focused DNS with malware protection"
                },
                new DnsProvider
                {
                    Name = "OpenDNS",
                    PrimaryDns = "208.67.222.222",
                    SecondaryDns = "208.67.220.220",
                    Description = "Threat protection and content filtering"
                },
                new DnsProvider
                {
                    Name = "Verisign",
                    PrimaryDns = "64.6.64.6",
                    SecondaryDns = "64.6.65.6",
                    Description = "Reliable and secure DNS"
                },
                new DnsProvider
                {
                    Name = "Comodo",
                    PrimaryDns = "8.26.56.26",
                    SecondaryDns = "8.20.247.20",
                    Description = "Malware and phishing protection"
                },
                new DnsProvider
                {
                    Name = "Level3",
                    PrimaryDns = "209.244.0.3",
                    SecondaryDns = "209.244.0.4",
                    Description = "CDN-optimized DNS"
                },
                new DnsProvider
                {
                    Name = "Alternate DNS",
                    PrimaryDns = "76.76.19.19",
                    SecondaryDns = "76.223.1.1",
                    Description = "Ad-blocking and tracking protection"
                }
            };
        }

        public static bool IsInternetAvailable()
        {
            return NetworkInterface.GetIsNetworkAvailable();
        }

        public static async Task<double> TestDnsSpeedAsync(string dnsIp)
        {
            try
            {
                var stopwatch = Stopwatch.StartNew();
                using var client = new Ping();
                var reply = await client.SendPingAsync(IPAddress.Parse(dnsIp), 5000);
                stopwatch.Stop();
                return reply.Status == IPStatus.Success ? stopwatch.Elapsed.TotalMilliseconds : -1;
            }
            catch
            {
                return -1;
            }
        }

        public static async Task<Dictionary<string, double>> TestAllDnsSpeedsAsync()
        {
            var results = new Dictionary<string, double>();
            var providers = GetDnsProviders();

            foreach (var provider in providers)
            {
                var speed = await TestDnsSpeedAsync(provider.PrimaryDns);
                results[provider.Name] = speed;
            }

            return results;
        }

        public static async Task StartContinuousDnsTestAsync(DnsProvider provider, Func<DnsProvider, Task> updateCallback, int intervalSeconds = 2)
        {
            _continuousTestCancellation = new CancellationTokenSource();
            var token = _continuousTestCancellation.Token;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (token.IsCancellationRequested)
                        break;

                    var speed = await TestDnsSpeedAsync(provider.PrimaryDns);
                    provider.ResponseTimeMs = speed;
                    provider.ResponseStatus = speed >= 0 ? $"Active ✓ ({DateTime.Now:HH:mm:ss})" : "Unreachable";

                    // Update UI with current results
                    await updateCallback(provider);

                    // Wait for next test interval
                    if (!token.IsCancellationRequested)
                    {
                        await Task.Delay(intervalSeconds * 1000, token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Task was cancelled, which is expected
            }
        }

        public static void StopContinuousDnsTest()
        {
            _continuousTestCancellation?.Cancel();
        }

        public static bool IsContinuousTestRunning()
        {
            return _continuousTestCancellation != null && !_continuousTestCancellation.Token.IsCancellationRequested;
        }

        public static async Task<double> MeasureDnsResolutionSpeedAsync(string dnsIp, string hostname = "google.com")
        {
            try
            {
                var stopwatch = Stopwatch.StartNew();
                var hostEntry = await System.Net.Dns.GetHostEntryAsync(hostname);
                stopwatch.Stop();
                return stopwatch.Elapsed.TotalMilliseconds;
            }
            catch
            {
                return -1;
            }
        }

        public static async Task<NetworkStats> TestDownloadSpeedAsync()
        {
            const long bytesToDownload = 100_000_000; // 100 MB
            string url = $"https://speed.cloudflare.com/__down?bytes={bytesToDownload}";

            using var client = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(2)
            };

            var buffer = new byte[8192];
            long totalRead = 0;

            var start = DateTime.UtcNow;

            try
            {
                using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                using var stream = await response.Content.ReadAsStreamAsync();

                int read;
                while ((read = await stream.ReadAsync(buffer)) > 0)
                {
                    totalRead += read;
                }

                var end = DateTime.UtcNow;

                double seconds = (end - start).TotalSeconds;
                double megabits = (totalRead * 8) / (1024.0 * 1024.0);
                double speedMbps = Math.Round(megabits / seconds, 2);

                return new NetworkStats
                {
                    DownloadSpeedMbps = speedMbps,
                    BytesDownloaded = totalRead,
                    DurationSeconds = Math.Round(seconds, 2),
                    TestTime = DateTime.Now,
                    Status = "Completed"
                };
            }
            catch (Exception ex)
            {
                return new NetworkStats
                {
                    Status = $"Error: {ex.Message}",
                    TestTime = DateTime.Now
                };
            }
        }

        public static void FlushDns()
        {
            RunCmd("ipconfig", "/flushdns");
        }

        public static void SetDns(string primary, string secondary)
        {
            RunCmd("netsh", $"interface ip set dns name=\"Wi-Fi\" static {primary}");
            RunCmd("netsh", $"interface ip add dns name=\"Wi-Fi\" {secondary} index=2");
        }

        public static void ResetNetwork()
        {
            RunCmd("netsh", "int ip reset");
            RunCmd("netsh", "winsock reset");
        }

        private static void RunCmd(string file, string args)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = file,
                Arguments = args,
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
    }
}
