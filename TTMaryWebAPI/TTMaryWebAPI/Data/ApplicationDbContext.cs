using System.Collections.Generic;
using System.Reflection.Emit;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TTMaryWebAPI.Model;

namespace TTMaryWebAPI.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
       : base(options) { }

        public DbSet<User> Users { get; set; }

        public DbSet<AppUser> AppUsers { get; set; }
        public DbSet<TableName> TableNames { get; set; }
        public DbSet<Payment> Payment { get; set; }

        public DbSet<PromoCode> PromoCodes { get; set; }

        public DbSet<Purchase> Purchases { get; set; }

        public DbSet<PaymentType> Payments { get; set; }

        public DbSet<Item> Items { get; set; }

        public DbSet<SubItem> SubItems { get; set; }

        public DbSet<Topup> Topups { get; set; }

        public DbSet<PsychoQuestion> PsychoQuestions { get; set; }

        public DbSet<PsychoAnswer> PsychoAnswers { get; set; }

        public DbSet<AppVersion> AppVersions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Tell EF Core that this is a keyless entity
            modelBuilder.Entity<TableName>().HasNoKey();
           // modelBuilder.Entity<AppUser>().ToTable("APP_USERS");
            modelBuilder.Entity<AppUser>().HasKey(u => u.UserId);
            modelBuilder.Entity<Payment>().HasKey(u => u.User);
            modelBuilder.Entity<PromoCode>().HasKey(u => u.Id);
            modelBuilder.Entity<PaymentType>().HasKey(u => u.Id);
            modelBuilder.Entity<Item>().HasKey(u => u.Id);
        }
    }


    public class TableName
    {
        public string Name { get; set; }
    }

}
