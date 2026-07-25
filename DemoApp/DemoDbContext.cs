using DemoApp.Models;
using Exchange56.EntityFrameworkCore.EventSource;
using Exchange56.EntityFrameworkCore.EventSource.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DemoApp
{
    public class DemoDbContext : DataEventDatabaseContext
    {
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DemoDbContext(DbContextOptions options, IDataEventPublisher dataEventPublisher) : base(options, dataEventPublisher)
        {
        }
    }
}
