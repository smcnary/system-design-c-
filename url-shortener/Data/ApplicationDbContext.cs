using Microsoft.EntityFrameworkCore;
using UrlShortener.Models;

namespace UrlShortener.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ShortUrl> ShortUrls { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ShortUrl>(entity =>
        {
            entity.HasIndex(e => e.ShortCode)
                  .IsUnique();

            entity.Property(e => e.OriginalUrl)
                  .IsRequired()
                  .HasMaxLength(2048);

            entity.Property(e => e.ShortCode)
                  .IsRequired()
                  .HasMaxLength(10);
        });
    }
}

