using Microsoft.EntityFrameworkCore;
using abc.Models;
using abc.Models; // Sửa namespace nếu khác

namespace abc.Data
{
    public class DatmonQRDbContext : DbContext
    {
        public DatmonQRDbContext(DbContextOptions<DatmonQRDbContext> options)
            : base(options)
        {
        }

        public DbSet<Table> Tables { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Evaluate> Evaluate { get; set; }
        public DbSet<Payment> Payments { get; set; }
    }
}
