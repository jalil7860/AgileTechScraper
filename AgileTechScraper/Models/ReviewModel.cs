using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgileTechScraper.Models
{
    class ReviewModel
    {
        [Key]
        public int Id { get; set; }

        public string CustomerName { get; set; }
        public string ReviewText { get; set; }
        public string Rating { get; set; }
        //some updates are penfding
        public DateTime ScrapedAt { get; set; } = DateTime.Now;
    }
}
