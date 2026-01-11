using AgileTechScraper.Data;
using AgileTechScraper.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading; // Dispatcher ke liye

namespace AgileTechScraper
{
    public partial class MainWindow : Window
    {
        // Engine ka instance
        private ScraperEngine _engine;

        public MainWindow()
        {
            InitializeComponent();

            // App start hotay hi purana data load karo
            LoadDataFromDatabase();
        }

        // --- BUTTON CLICK ACTION ---
        private async void btnStart_Click(object sender, RoutedEventArgs e)
        {
            // 1. Button disable taake double click na ho
            btnStart.IsEnabled = false;
            txtStatus.Text = "Starting Engine...";

            try
            {
                // 2. Engine Setup
                _engine = new ScraperEngine();

                // 3. Events Subscribe (UI Updates ke liye)
                _engine.OnStatusUpdate += (statusText) =>
                {
                    // Dispatcher zaroori hai kyunke background thread UI ko direct touch nahi kar sakta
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

                // URL (Jo tumhare screenshot wala hai)
                string url = "https://www.google.com/maps/place/AgileTech+Studio/@31.4347846,74.2887279,17z/data=!4m8!3m7!1s0x39190178a5ed6563:0x67fb4e2e4c19d935!8m2!3d31.4347846!4d74.2887279!9m1!1b1!16s%2Fg%2F11gsb6zldv?entry=ttu&g_ep=EgoyMDI2MDEwNC4wIKXMDSoASAFQAw%3D%3D";

                // ---------------------------------------------------------
                // 🔥 MAGIC LINE: Task.Run (Ye UI ko freeze hone se bachayega)
                // ---------------------------------------------------------
                await Task.Run(async () =>
                {
                    await _engine.StartScrapingAsync(url);
                });

                // 5. Jab kaam khatam ho jaye, tab UI update karo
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

        // --- DATABASE LOADER ---
        private void LoadDataFromDatabase()
        {
            try
            {
                using (var context = new AppDbContext())
                {
                    // Database se saara data uthao (Latest pehle)
                    var reviews = context.Reviews.OrderByDescending(r => r.Id).ToList();

                    // 1. Grid ko data do
                    ReviewsGrid.ItemsSource = reviews;

                    // 2. Stats Update karo
                    txtCount.Text = reviews.Count.ToString();

                    if (reviews.Count > 0)
                    {
                        // Average Rating Logic
                        // (Kyunk database mein string hai, isliye safe conversion zaroori hai)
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
                            txtRating.Text = avg.ToString("0.0"); // e.g. "4.8"
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Agar DB abhi khali hai ya connect nahi hui
                txtStatus.Text = "DB Not Connected";
            }
        }
    }
}