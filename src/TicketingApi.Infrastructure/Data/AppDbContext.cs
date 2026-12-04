using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Domain.Entities;

namespace TicketingApi.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Venue> Venues => Set<Venue>();
        public DbSet<Event> Events => Set<Event>();
        public DbSet<Seat> Seats => Set<Seat>();
        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Payment> Payments => Set<Payment>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Event>()
                .Property(e => e.TicketPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Event>()
                .HasOne(e => e.Organizer)
                .WithMany()
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>(u =>
            {
                u.Property(x => x.Email).HasMaxLength(256);
                u.HasIndex(x => x.Email).IsUnique();
                u.Property(x => x.FullName).HasMaxLength(100);
                u.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            });

            modelBuilder.Entity<RefreshToken>(t =>
            {
                t.Property(x => x.TokenHash).HasMaxLength(100);
                t.HasIndex(x => x.TokenHash).IsUnique();
                t.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            });

            modelBuilder.Entity<Seat>(s =>
            {
                s.Property(x => x.Row).HasMaxLength(5);
                s.HasIndex(x => new { x.VenueId, x.Row, x.Number }).IsUnique();
            });

            modelBuilder.Entity<Reservation>(r =>
            {
                r.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                r.Property(x => x.RowVersion).IsRowVersion();

                r.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
                r.HasOne(x => x.Seat).WithMany().HasForeignKey(x => x.SeatId).OnDelete(DeleteBehavior.Restrict);
                r.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

                // The double-booking guard: one active reservation per seat per event.
                r.HasIndex(x => new { x.EventId, x.SeatId })
                    .IsUnique()
                    .HasFilter("[Status] IN ('Held', 'Confirmed')");

                r.HasIndex(x => x.UserId);
            });

            modelBuilder.Entity<Payment>(p =>
            {
                p.Property(x => x.Amount).HasPrecision(18, 2);
                p.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                p.Property(x => x.Reference).HasMaxLength(100);
                p.HasOne(x => x.Reservation).WithMany().HasForeignKey(x => x.ReservationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
