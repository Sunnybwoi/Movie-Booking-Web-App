using Movie_Booking_Web_App.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Movie_Booking_Web_App.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // ── Gemini's original DbSets ──────────────────────────────
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Cinema> Cinemas { get; set; }
        public DbSet<Showtime> Showtimes { get; set; }
        public DbSet<Booking> Bookings { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Required for Identity tables

            // ── Movie ─────────────────────────────────────────────
            builder.Entity<Movie>(e =>
            {
                e.HasKey(m => m.Id);
                e.Property(m => m.Title).IsRequired().HasMaxLength(150);
                e.Property(m => m.ImageUrl).HasMaxLength(600);
                e.HasOne(m => m.Cinema)
                 .WithMany()
                 .HasForeignKey(m => m.CinemaId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            // ── Cinema ────────────────────────────────────────────
            builder.Entity<Cinema>(e =>
            {
                e.HasKey(c => c.Id);
                e.Property(c => c.Name).IsRequired().HasMaxLength(100);
                e.Property(c => c.Rating).HasColumnType("decimal(3,1)");
                e.Property(c => c.ImageUrl).HasMaxLength(600);
            });

            // ── Showtime — Gemini's Movie↔Cinema bridge ───────────
            builder.Entity<Showtime>(e =>
            {
                e.HasKey(s => s.Id);
                e.Property(s => s.Price).HasColumnType("decimal(10,2)");

                // Many showtimes → one movie
                e.HasOne(s => s.Movie)
                 .WithMany(m => m.Showtimes)
                 .HasForeignKey(s => s.MovieId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Many showtimes → one cinema
                e.HasOne(s => s.Cinema)
                 .WithMany(c => c.Showtimes)
                 .HasForeignKey(s => s.CinemaId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ── Booking — Gemini's transaction record ─────────────
            builder.Entity<Booking>(e =>
            {
                e.HasKey(b => b.Id);
                e.Property(b => b.CustomerEmail).IsRequired().HasMaxLength(200);
                e.Property(b => b.TotalPrice).HasColumnType("decimal(10,2)");

                // Many bookings → one showtime (Gemini's relationship)
                e.HasOne(b => b.Showtime)
                 .WithMany(s => s.Bookings)
                 .HasForeignKey(b => b.ShowtimeId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Optional link to Identity user (added feature)
                e.HasOne(b => b.User)
                 .WithMany(u => u.Bookings)
                 .HasForeignKey(b => b.UserId)
                 .OnDelete(DeleteBehavior.SetNull)
                 .IsRequired(false);
            });
        }
    }
}
