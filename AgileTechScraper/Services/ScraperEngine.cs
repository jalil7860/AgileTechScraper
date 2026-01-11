using AgileTechScraper.Data;
using AgileTechScraper.Models;
using Microsoft.EntityFrameworkCore;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AgileTechScraper.Services
{
    public class ScraperEngine
    {
        // 📡 Events: Ye UI ko update denge (Live Reporting)
        public event Action<string> OnStatusUpdate; // Status Text (e.g., "Scrolling...")
        public event Action<string> OnCountUpdate;  // Total Reviews Count

        // Main Function
        public async Task StartScrapingAsync(string mapUrl)
        {
            OnStatusUpdate?.Invoke("Initializing Chrome Driver... 🚀");

            var options = new ChromeOptions();
            options.AddArgument("--start-maximized");
            options.AddArgument("--disable-gpu");
            options.AddArgument("--no-sandbox");

            // Driver ko 'using' mein rakha taake kaam khatam hotay hi band ho jaye
            using (IWebDriver driver = new ChromeDriver(options))
            {
                try
                {
                    // 1. Navigate
                    OnStatusUpdate?.Invoke("Opening Google Maps...");
                    driver.Navigate().GoToUrl(mapUrl);

                    // Thread.Sleep ki jagah Task.Delay (UI Freeze nahi hoga)
                    await Task.Delay(5000);

                    // 2. Scrolling
                    OnStatusUpdate?.Invoke("Scrolling to load reviews... 📜");
                    await ScrollToLoadReviewsAsync(driver);

                    // 3. Extraction
                    var reviewElements = driver.FindElements(By.CssSelector("div.jftiEf"));
                    OnStatusUpdate?.Invoke($"Found {reviewElements.Count} reviews. Processing...");
                    OnCountUpdate?.Invoke(reviewElements.Count.ToString());

                    int savedCount = 0;

                    foreach (var element in reviewElements)
                    {
                        try
                        {
                            // --- NAME ---
                            string name = element.GetAttribute("aria-label");

                            // --- TEXT ---
                            string reviewText = "No Text (Rating Only)";
                            try
                            {
                                var textElement = element.FindElement(By.CssSelector(".wiI7pd"));
                                reviewText = textElement.Text;
                            }
                            catch { } // Text nahi mila to ignore karo

                            // --- RATING ---
                            string rating = "0";
                            try
                            {
                                var starElement = element.FindElement(By.CssSelector("span.kvMYJc"));
                                string ratingText = starElement.GetAttribute("aria-label"); // "5 stars"
                                if (!string.IsNullOrEmpty(ratingText))
                                {
                                    rating = ratingText.Split(' ')[0]; // Sirf "5" uthaya
                                }
                            }
                            catch { }

                            // --- SAVE TO DB ---
                            bool isSaved = await SaveToDatabaseAsync(name, reviewText, rating);

                            if (isSaved) savedCount++;

                            // UI Update
                            OnStatusUpdate?.Invoke($"Saving: {name} ({savedCount} New)");
                        }
                        catch (Exception ex)
                        {
                            // Agar kisi ek review mein masla aye to loop na rukay
                            System.Diagnostics.Debug.WriteLine("Skip Review: " + ex.Message);
                        }
                    }

                    OnStatusUpdate?.Invoke("✅ Scraping Completed Successfully!");
                }
                catch (Exception ex)
                {
                    OnStatusUpdate?.Invoke($"❌ Error: {ex.Message}");
                }
            }
        }

        // 📜 Scrolling Logic (Async Version)
        private async Task ScrollToLoadReviewsAsync(IWebDriver driver)
        {
            try
            {
                IJavaScriptExecutor js = (IJavaScriptExecutor)driver;
                // 5 baar scroll karenge (Tum chaho to barha sakte ho)
                for (int i = 0; i < 5; i++)
                {
                    var reviews = driver.FindElements(By.CssSelector("div.jftiEf"));
                    if (reviews.Count > 0)
                    {
                        // Wahi logic: Aakhri banday ko pakar kar scroll karo
                        var lastReview = reviews[reviews.Count - 1];
                        js.ExecuteScript("arguments[0].scrollIntoView(true);", lastReview);

                        // Wait for load
                        await Task.Delay(2500);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Scroll Error: " + ex.Message);
            }
        }

        // 💾 Database Logic (EF Core)
        private async Task<bool> SaveToDatabaseAsync(string name, string text, string rating)
        {
            using (var context = new AppDbContext())
            {
                // Duplicate Check: Kya ye banda pehle se hai?
                // Hum check kar rahe hain ke Name aur Text same ho to dubara save na kare
                bool exists = await context.Reviews.AnyAsync(r => r.CustomerName == name && r.ReviewText == text);

                if (!exists)
                {
                    var review = new ReviewModel
                    {
                        CustomerName = name,
                        ReviewText = text,
                        Rating = rating,
                        ScrapedAt = DateTime.Now
                    };

                    context.Reviews.Add(review);
                    await context.SaveChangesAsync();
                    return true; // New record saved
                }
                return false; // Already exists
            }
        }
    }
}