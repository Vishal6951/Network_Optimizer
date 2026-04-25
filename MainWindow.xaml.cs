using System.Windows;
using System.Windows.Controls;
using NetworkOptimizer.Models;
using NetworkOptimizer.Services;

namespace NetworkOptimizer
{
    public partial class MainWindow : Window
    {
        private List<DnsProvider> _dnsProviders = new();

        public MainWindow()
        {
            InitializeComponent();
            LoadDnsProviders();
        }

        private void LoadDnsProviders()
        {
            _dnsProviders = NetworkOptimizerService.GetDnsProviders();
            DnsProviderComboBox.ItemsSource = _dnsProviders;
            RefreshDnsComparisonList();
            
            if (_dnsProviders.Count > 0)
            {
                DnsProviderComboBox.SelectedIndex = 0;
                UpdateDnsDetails();
            }
        }

        private void RefreshDnsComparisonList()
        {
            DnsComparisonListBox.Items.Clear();
            foreach (var provider in _dnsProviders)
            {
                var item = new DnsComparisonItem { Provider = provider };
                DnsComparisonListBox.Items.Add(item);
            }
        }

        private void DnsProviderComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            UpdateDnsDetails();
        }

        private void UpdateDnsDetails()
        {
            if (DnsProviderComboBox.SelectedItem is DnsProvider provider)
            {
                DnsDescription.Text = provider.Description;
                PrimaryDnsValue.Text = provider.PrimaryDns;
                SecondaryDnsValue.Text = provider.SecondaryDns;
                
                if (provider.ResponseTimeMs >= 0)
                {
                    DnsResponseTime.Text = $"{provider.ResponseTimeMs:F2} ms";
                    DnsStatus.Text = provider.ResponseStatus;
                }
                else
                {
                    DnsResponseTime.Text = "-- ms";
                    DnsStatus.Text = "Not tested";
                }
            }
        }

        private async void TestDnsSpeed_Click(object sender, RoutedEventArgs e)
        {
            if (DnsProviderComboBox.SelectedItem is not DnsProvider provider)
            {
                StatusText.Text = "✗ Please select a DNS provider";
                return;
            }

            try
            {
                DnsResponseTime.Text = "Testing...";
                DnsStatus.Text = "In progress";
                StatusText.Text = $"Testing {provider.Name} DNS speed...";

                var responseTime = await NetworkOptimizerService.TestDnsSpeedAsync(provider.PrimaryDns);

                if (responseTime >= 0)
                {
                    provider.ResponseTimeMs = responseTime;
                    provider.ResponseStatus = "Active ✓";
                    DnsResponseTime.Text = $"{responseTime:F2} ms";
                    DnsStatus.Text = provider.ResponseStatus;
                    StatusText.Text = $"✓ {provider.Name} DNS response time: {responseTime:F2} ms";
                }
                else
                {
                    provider.ResponseStatus = "Unreachable";
                    DnsResponseTime.Text = "-- ms";
                    DnsStatus.Text = provider.ResponseStatus;
                    StatusText.Text = $"✗ {provider.Name} DNS is unreachable";
                }

                RefreshDnsComparisonList();
            }
            catch (Exception ex)
            {
                StatusText.Text = $"✗ Error testing DNS: {ex.Message}";
                DnsResponseTime.Text = "-- ms";
                DnsStatus.Text = "Error";
            }
        }

        private async void TestAllDns_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StatusText.Text = "Testing all DNS providers...";
                var results = await NetworkOptimizerService.TestAllDnsSpeedsAsync();

                foreach (var provider in _dnsProviders)
                {
                    if (results.TryGetValue(provider.Name, out var speed))
                    {
                        provider.ResponseTimeMs = speed;
                        provider.ResponseStatus = speed >= 0 ? "Active ✓" : "Unreachable";
                    }
                }

                RefreshDnsComparisonList();
                StatusText.Text = "✓ DNS speed comparison completed";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"✗ Error testing DNS providers: {ex.Message}";
            }
        }

        private async void Speed_Click(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "Testing speed...";
            SpeedValue.Text = "Testing...";
            DurationValue.Text = "--";
            BytesValue.Text = "--";
            TestTimeValue.Text = "--";

            var stats = await NetworkOptimizerService.TestDownloadSpeedAsync();

            if (stats.Status == "Completed")
            {
                SpeedValue.Text = $"{stats.DownloadSpeedMbps} Mbps";
                DurationValue.Text = $"{stats.DurationSeconds} sec";
                BytesValue.Text = $"{(stats.BytesDownloaded / (1024.0 * 1024.0)):F2} MB";
                TestTimeValue.Text = stats.TestTime.ToString("HH:mm:ss");
                StatusText.Text = "✓ Speed test completed successfully";
            }
            else
            {
                StatusText.Text = $"✗ {stats.Status}";
                SpeedValue.Text = "-- Mbps";
                DurationValue.Text = "-- sec";
                BytesValue.Text = "-- MB";
                TestTimeValue.Text = "-- ";
            }
        }

        private void Dns_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                NetworkOptimizerService.FlushDns();
                StatusText.Text = "✓ DNS cache flushed successfully";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"✗ Error: {ex.Message}";
            }
        }

        private void ApplyDns_Click(object sender, RoutedEventArgs e)
        {
            if (DnsProviderComboBox.SelectedItem is DnsProvider provider)
            {
                try
                {
                    NetworkOptimizerService.SetDns(provider.PrimaryDns, provider.SecondaryDns);
                    StatusText.Text = $"✓ {provider.Name} DNS applied successfully (may require restart)";
                }
                catch (Exception ex)
                {
                    StatusText.Text = $"✗ Error: {ex.Message}";
                }
            }
            else
            {
                StatusText.Text = "✗ Please select a DNS provider";
            }
        }

        private async void StartContinuousMonitoring_Click(object sender, RoutedEventArgs e)
        {
            if (DnsProviderComboBox.SelectedItem is not DnsProvider selectedProvider)
            {
                StatusText.Text = "✗ Please select a DNS provider first";
                return;
            }

            if (!int.TryParse(TestIntervalInput.Text, out var intervalSeconds) || intervalSeconds < 1)
            {
                StatusText.Text = "✗ Invalid interval. Please enter a number >= 1";
                return;
            }

            try
            {
                StartContinuousButton.IsEnabled = false;
                StopContinuousButton.IsEnabled = true;
                TestIntervalInput.IsEnabled = false;
                DnsProviderComboBox.IsEnabled = false;

                ContinuousMonitoringProvider.Text = selectedProvider.Name;
                MonitoringStatusIndicator.Text = "Running";
                MonitoringStatusIndicator.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 165, 0)); // Orange
                StatusText.Text = $"✓ Continuous monitoring started for {selectedProvider.Name} (interval: {intervalSeconds}s)";

                var testCount = 0;
                double minTime = double.MaxValue;
                double maxTime = double.MinValue;
                double totalTime = 0;

                await NetworkOptimizerService.StartContinuousDnsTestAsync(
                    selectedProvider,
                    async provider =>
                    {
                        testCount++;
                        var responseTime = provider.ResponseTimeMs;

                        if (responseTime >= 0)
                        {
                            minTime = Math.Min(minTime, responseTime);
                            maxTime = Math.Max(maxTime, responseTime);
                            totalTime += responseTime;
                        }

                        Dispatcher.Invoke(() =>
                        {
                            MonitoringResponseTime.Text = responseTime >= 0 ? $"{responseTime:F2} ms" : "Unreachable";
                            MonitoringStatusIndicator.Text = responseTime >= 0 ? "✓ Active" : "✗ Unreachable";
                            MonitoringStatusIndicator.Foreground = responseTime >= 0
                                ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 167, 69)) // Green
                                : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 53, 69)); // Red

                            var avgTime = testCount > 0 ? totalTime / testCount : 0;
                            MonitoringStats.Text = $"Tests: {testCount} | Min: {(minTime == double.MaxValue ? "--" : $"{minTime:F2}")} ms | Max: {(maxTime == double.MinValue ? "--" : $"{maxTime:F2}")} ms | Avg: {avgTime:F2} ms";

                            RefreshDnsComparisonList();
                        });

                        await Task.CompletedTask;
                    },
                    intervalSeconds
                );
            }
            catch (Exception ex)
            {
                StatusText.Text = $"✗ Error starting continuous monitoring: {ex.Message}";
                StartContinuousButton.IsEnabled = true;
                StopContinuousButton.IsEnabled = false;
                TestIntervalInput.IsEnabled = true;
                DnsProviderComboBox.IsEnabled = true;
            }
        }

        private void StopContinuousMonitoring_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                NetworkOptimizerService.StopContinuousDnsTest();
                StartContinuousButton.IsEnabled = true;
                StopContinuousButton.IsEnabled = false;
                TestIntervalInput.IsEnabled = true;
                DnsProviderComboBox.IsEnabled = true;

                MonitoringStatusIndicator.Text = "Stopped";
                MonitoringStatusIndicator.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(108, 117, 125)); // Gray
                StatusText.Text = "✓ Continuous monitoring stopped";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"✗ Error stopping monitoring: {ex.Message}";
            }
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show(
                    "This will reset all network settings. Your computer may lose internet temporarily.\n\nContinue?",
                    "Confirm Network Reset",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    NetworkOptimizerService.ResetNetwork();
                    StatusText.Text = "✓ Network reset completed. Please restart your computer.";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"✗ Error: {ex.Message}";
            }
        }
    }

    public class DnsComparisonItem
    {
        public DnsProvider Provider { get; set; } = new();
    }
}
