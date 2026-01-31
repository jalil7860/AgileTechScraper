using AgileTechScraper.Data;
using AgileTechScraper.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using Microsoft.Win32;

using System.IO;

using System.Text;

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace AgileTechScraper
{
    public partial class MainWindow : Window
    {

        private ScraperEngine _engine;

        public MainWindow()
        {
            InitializeComponent();

            LoadDataFromDatabase();
        }

        private async void btnStart_Click(object sender, RoutedEventArgs e)
        {

            btnStart.IsEnabled = false;
            txtStatus.Text = "Starting Engine...";

            try
            {

                _engine = new ScraperEngine();

                _engine.OnStatusUpdate += (statusText) =>
                {

                    Dispatcher.Invoke(() =>
                    {
                        txtStatus.Text = statusText;
                    });
                };

                _engine.OnCountUpdate += (countText) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        txtCount.Text = countText;
                    });
                };

                string url = "https://www.google.com/maps/place/Digicon+Valley/@31.4934028,74.3088979,17z/data=!4m8!3m7!1s0x39191b07246c3f11:0xcbc3229c64a0a2!8m2!3d31.4933983!4d74.3114728!9m1!1b1!16s%2Fg%2F11gk8w12sr?entry=ttu&g_ep=EgoyMDI2MDEyNy4wIKXMDSoKLDEwMDc5MjA2OUgBUAM%3D";

                await Task.Run(async () =>
                {
                    await _engine.StartScrapingAsync(url);
                });

                LoadDataFromDatabase();
                MessageBox.Show("Mission Complete! Data Saved Successfully. 🦁", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                txtStatus.Text = "Error";
            }
            finally
            {
                btnStart.IsEnabled = true;
            }
        }
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "CSV File (*.csv)|*.csv";
            saveFileDialog.FileName = $"AgileReviews_{DateTime.Now:yyyyMMdd_HHmm}";

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var context = new AppDbContext())
                    {
                        var reviews = context.Reviews.OrderByDescending(r => r.Id).ToList();

                        if (reviews.Count == 0)
                        {
                            MessageBox.Show("Database is empty! Scrape some data first.", "Empty DB");
                            return;
                        }

                        var sb = new StringBuilder();
                        sb.AppendLine("ID,Customer Name,Rating,Date,Review Text");

                        foreach (var r in reviews)
                        {

                            string cleanName = r.CustomerName?.Replace(",", " ").Replace("\n", " ") ?? "Unknown";
                            string cleanReview = r.ReviewText?.Replace(",", " ").Replace("\n", " ") ?? "";
                            string cleanRating = r.Rating?.Replace(" stars", "") ?? "0";

                            sb.AppendLine($"{r.Id},{cleanName},{cleanRating},{r.ScrapedAt},{cleanReview}");
                        }

                        File.WriteAllText(saveFileDialog.FileName, sb.ToString(), Encoding.UTF8);
                        MessageBox.Show($"Successfully exported {reviews.Count} reviews! 📂", "Success");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Export Failed: " + ex.Message, "Error");
                }
            }
        }

        private void LoadDataFromDatabase()
        {
            try
            {
                using (var context = new AppDbContext())
                {

                    var reviews = context.Reviews.OrderByDescending(r => r.Id).ToList();

                    ReviewsGrid.ItemsSource = reviews;

                    txtCount.Text = reviews.Count.ToString();

                    if (reviews.Count > 0)
                    {

                        double totalRating = 0;
                        int validRatings = 0;

                        foreach (var r in reviews)
                        {
                            if (double.TryParse(r.Rating, out double val))
                            {
                                totalRating += val;
                                validRatings++;
                            }
                        }

                        if (validRatings > 0)
                        {
                            double avg = totalRating / validRatings;
                            txtRating.Text = avg.ToString("0.0");

                        }
                    }
                }
            }
            catch (Exception ex)
            {

                txtStatus.Text = "DB Not Connected";
            }
        }
    }
}