using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Models;

namespace NhamFast.Api.Data;

public class NhamFastDbContext(DbContextOptions<NhamFastDbContext> options)
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RestaurantStaffMember> RestaurantStaffMembers => Set<RestaurantStaffMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
            entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(320);
            entity.Property(user => user.UserName).HasMaxLength(320);
            entity.Property(user => user.NormalizedUserName).HasMaxLength(320);
            entity.Property(user => user.FullName).HasMaxLength(150).IsRequired();
            entity.Property(user => user.IsActive).HasDefaultValue(true);
            entity.Property(user => user.CreatedAtUtc).IsRequired();
        });

        modelBuilder.Entity<Address>(entity =>
        {
            entity.HasKey(address => address.Id);
            entity.Property(address => address.Label).HasMaxLength(50).IsRequired();
            entity.Property(address => address.RecipientName).HasMaxLength(150).IsRequired();
            entity.Property(address => address.PhoneNumber).HasMaxLength(30).IsRequired();
            entity.Property(address => address.AddressLine).HasMaxLength(300).IsRequired();
            entity.Property(address => address.District).HasMaxLength(100).IsRequired();
            entity.Property(address => address.City).HasMaxLength(100).IsRequired();
            entity.HasOne(address => address.User).WithMany(user => user.Addresses)
                .HasForeignKey(address => address.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Restaurant>(entity =>
        {
            entity.HasKey(restaurant => restaurant.Id);
            entity.Property(restaurant => restaurant.Name).HasMaxLength(200).IsRequired();
            entity.Property(restaurant => restaurant.Description).HasMaxLength(2000).IsRequired();
            entity.Property(restaurant => restaurant.PhoneNumber).HasMaxLength(30).IsRequired();
            entity.Property(restaurant => restaurant.AddressLine).HasMaxLength(300).IsRequired();
            entity.Property(restaurant => restaurant.District).HasMaxLength(100).IsRequired();
            entity.Property(restaurant => restaurant.City).HasMaxLength(100).IsRequired();
            entity.Property(restaurant => restaurant.LogoUrl).HasMaxLength(2048);
            entity.Property(restaurant => restaurant.CoverImageUrl).HasMaxLength(2048);
        });

        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(100).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(1000);
            entity.HasOne(category => category.Restaurant).WithMany(restaurant => restaurant.MenuCategories)
                .HasForeignKey(category => category.RestaurantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(2000);
            entity.Property(item => item.ImageUrl).HasMaxLength(2048);
            entity.Property(item => item.Price).HasPrecision(10, 2);
            entity.HasOne(item => item.Restaurant).WithMany(restaurant => restaurant.MenuItems)
                .HasForeignKey(item => item.RestaurantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.MenuCategory).WithMany(category => category.MenuItems)
                .HasForeignKey(item => item.MenuCategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.Property(order => order.OrderNumber).HasMaxLength(50).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(30).IsRequired();
            entity.Property(order => order.Notes).HasMaxLength(2000);
            entity.Property(order => order.Subtotal).HasPrecision(10, 2);
            entity.Property(order => order.DeliveryFee).HasPrecision(10, 2);
            entity.Property(order => order.TotalAmount).HasPrecision(10, 2);
            entity.HasOne(order => order.User).WithMany(user => user.Orders)
                .HasForeignKey(order => order.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Restaurant).WithMany(restaurant => restaurant.Orders)
                .HasForeignKey(order => order.RestaurantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Address).WithMany()
                .HasForeignKey(order => order.AddressId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(orderItem => orderItem.Id);
            entity.Property(orderItem => orderItem.ItemName).HasMaxLength(200).IsRequired();
            entity.Property(orderItem => orderItem.UnitPrice).HasPrecision(10, 2);
            entity.Property(orderItem => orderItem.Subtotal).HasPrecision(10, 2);
            entity.HasOne(orderItem => orderItem.Order).WithMany(order => order.OrderItems)
                .HasForeignKey(orderItem => orderItem.OrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(orderItem => orderItem.MenuItem).WithMany()
                .HasForeignKey(orderItem => orderItem.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(payment => payment.Id);
            entity.HasIndex(payment => payment.OrderId).IsUnique();
            entity.Property(payment => payment.PaymentMethod).HasMaxLength(50).IsRequired();
            entity.Property(payment => payment.PaymentStatus).HasMaxLength(30).IsRequired();
            entity.Property(payment => payment.Amount).HasPrecision(10, 2);
            entity.HasOne(payment => payment.Order).WithOne(order => order.Payment)
                .HasForeignKey<Payment>(payment => payment.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RestaurantStaffMember>(entity =>
        {
            entity.HasKey(member => new { member.RestaurantId, member.UserId });
            entity.HasOne(member => member.Restaurant).WithMany(restaurant => restaurant.StaffMembers)
                .HasForeignKey(member => member.RestaurantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(member => member.User).WithMany(user => user.RestaurantMemberships)
                .HasForeignKey(member => member.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
