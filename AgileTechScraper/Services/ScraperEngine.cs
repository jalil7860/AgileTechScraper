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

        public event Action<string> OnStatusUpdate;

        public event Action<string> OnCountUpdate;

        public async Task StartScrapingAsync(string mapUrl)
        {
            OnStatusUpdate?.Invoke("Initializing Chrome Driver... 🚀");

            var options = new ChromeOptions();
            options.AddArgument("--start-maximized");
            options.AddArgument("--disable-gpu");
            options.AddArgument("--no-sandbox");

            using (IWebDriver driver = new ChromeDriver(options))
            {
                try
                {

                    OnStatusUpdate?.Invoke("Opening Google Maps...");
                    driver.Navigate().GoToUrl(mapUrl);

                    await Task.Delay(5000);

                    OnStatusUpdate?.Invoke("Scrolling to load reviews... 📜");
                    await ScrollToLoadReviewsAsync(driver);

                    var reviewElements = driver.FindElements(By.CssSelector("div.jftiEf"));
                    OnStatusUpdate?.Invoke($"Found {reviewElements.Count} reviews. Processing...");
                    OnCountUpdate?.Invoke(reviewElements.Count.ToString());

                    int savedCount = 0;

                    foreach (var element in reviewElements)
                    {
                        try
                        {

                            string name = element.GetAttribute("aria-label");

                            string reviewText = "No Text (Rating Only)";
                            try
                            {
                                var textElement = element.FindElement(By.CssSelector(".wiI7pd"));
                                reviewText = textElement.Text;
                            }
                            catch { }

                            string rating = "0";
                            try
                            {
                                var starElement = element.FindElement(By.CssSelector("span.kvMYJc"));
                                string ratingText = starElement.GetAttribute("aria-label");

                                if (!string.IsNullOrEmpty(ratingText))
                                {
                                    rating = ratingText.Split(' ')[0];

                                }
                            }
                            catch { }

                            bool isSaved = await SaveToDatabaseAsync(name, reviewText, rating);

                            if (isSaved) savedCount++;

                            OnStatusUpdate?.Invoke($"Saving: {name} ({savedCount} New)");
                        }
                        catch (Exception ex)
                        {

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

        private async Task ScrollToLoadReviewsAsync(IWebDriver driver)
        {
            try
            {
                IJavaScriptExecutor js = (IJavaScriptExecutor)driver;

                for (int i = 0; i < 7; i++)
                {
                    var reviews = driver.FindElements(By.CssSelector("div.jftiEf"));
                    if (reviews.Count > 0)
                    {

                        var lastReview = reviews[reviews.Count - 1];
                        js.ExecuteScript("arguments[0].scrollIntoView(true);", lastReview);

                        await Task.Delay(2500);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Scroll Error: " + ex.Message);
            }
        }

        private async Task<bool> SaveToDatabaseAsync(string name, string text, string rating)
        {
            using (var context = new AppDbContext())
            {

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
                    return true;

                }
                return false;

            }
        }
    }
}