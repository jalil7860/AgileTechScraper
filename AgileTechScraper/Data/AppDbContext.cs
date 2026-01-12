using AgileTechScraper.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgileTechScraper.Data
{
    class AppDbContext : DbContext
    {
        //Data table in DB
        public DbSet<ReviewModel> Reviews { get; set; }

        //DB Connetion string
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Server=JALEEL\\SQLEXPRESS;Database=AgileTechScraper;User Id=jaleel;Password=jalil7860;TrustServerCertificate=true;Encrypt=False;");
        }
    }
}
