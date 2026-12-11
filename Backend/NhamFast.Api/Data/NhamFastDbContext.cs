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
    public DbSet<RestaurantOperatingHour> RestaurantOperatingHours => Set<RestaurantOperatingHour>();
    public DbSet<DeliveryZone> DeliveryZones => Set<DeliveryZone>();
    public DbSet<DeliveryZoneDistrict> DeliveryZoneDistricts => Set<DeliveryZoneDistrict>();
    public DbSet<CourierProfile> CourierProfiles => Set<CourierProfile>();
    public DbSet<DeliveryJob> DeliveryJobs => Set<DeliveryJob>();
    public DbSet<CourierAssignment> CourierAssignments => Set<CourierAssignment>();
    public DbSet<DeliveryEvent> DeliveryEvents => Set<DeliveryEvent>();
    public DbSet<DeliveryLocation> DeliveryLocations => Set<DeliveryLocation>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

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
            entity.HasIndex(address => address.UserId)
                .IsUnique()
                .HasFilter("\"IsDefault\" = TRUE");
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
            entity.Property(restaurant => restaurant.ApprovalStatus).HasMaxLength(30)
                .HasDefaultValue("Active").IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Restaurants_ApprovalStatus",
                "\"ApprovalStatus\" IN ('PendingApproval', 'Active', 'Suspended')"));
        });

        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.HasAlternateKey(category => new { category.RestaurantId, category.Id });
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
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_MenuItems_Price_NonNegative", "\"Price\" >= 0"));
            entity.HasOne(item => item.Restaurant).WithMany(restaurant => restaurant.MenuItems)
                .HasForeignKey(item => item.RestaurantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.MenuCategory).WithMany(category => category.MenuItems)
                .HasForeignKey(item => new { item.RestaurantId, item.MenuCategoryId })
                .HasPrincipalKey(category => new { category.RestaurantId, category.Id })
                .OnDelete(DeleteBehavior.Restrict);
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
            entity.Property(order => order.CurrencyCode).HasMaxLength(3)
                .HasDefaultValue("USD").IsRequired();
            entity.Property(order => order.DeliveryAddressLabel).HasMaxLength(50).IsRequired();
            entity.Property(order => order.DeliveryRecipientName).HasMaxLength(150).IsRequired();
            entity.Property(order => order.DeliveryPhoneNumber).HasMaxLength(30).IsRequired();
            entity.Property(order => order.DeliveryAddressLine).HasMaxLength(300).IsRequired();
            entity.Property(order => order.DeliveryDistrict).HasMaxLength(100).IsRequired();
            entity.Property(order => order.DeliveryCity).HasMaxLength(100).IsRequired();
            entity.HasIndex(order => new { order.UserId, order.CreatedAtUtc });
            entity.HasIndex(order => new { order.RestaurantId, order.Status, order.CreatedAtUtc });
            entity.HasIndex(order => new { order.Status, order.CreatedAtUtc });
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Orders_Amounts_NonNegative",
                    "\"Subtotal\" >= 0 AND \"DeliveryFee\" >= 0 AND \"TotalAmount\" >= 0");
                table.HasCheckConstraint("CK_Orders_Status",
                    "\"Status\" IN ('AwaitingPayment', 'Pending', 'Accepted', 'Preparing', 'ReadyForPickup', 'CourierAssigned', 'PickedUp', 'OutForDelivery', 'Delivered', 'DeliveryFailed', 'Cancelled')");
            });
            entity.HasOne(order => order.User).WithMany(user => user.Orders)
                .HasForeignKey(order => order.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Restaurant).WithMany(restaurant => restaurant.Orders)
                .HasForeignKey(order => order.RestaurantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Address).WithMany()
                .HasForeignKey(order => order.AddressId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(order => order.DeliveryZone).WithMany(zone => zone.Orders)
                .HasForeignKey(order => order.DeliveryZoneId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(orderItem => orderItem.Id);
            entity.Property(orderItem => orderItem.ItemName).HasMaxLength(200).IsRequired();
            entity.Property(orderItem => orderItem.UnitPrice).HasPrecision(10, 2);
            entity.Property(orderItem => orderItem.Subtotal).HasPrecision(10, 2);
            entity.HasIndex(orderItem => new { orderItem.OrderId, orderItem.MenuItemId }).IsUnique();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "\"Quantity\" > 0");
                table.HasCheckConstraint("CK_OrderItems_Amounts_NonNegative",
                    "\"UnitPrice\" >= 0 AND \"Subtotal\" >= 0");
            });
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
            entity.Property(payment => payment.CurrencyCode).HasMaxLength(3)
                .HasDefaultValue("USD").IsRequired();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Payments_Method",
                    "\"PaymentMethod\" IN ('CashOnDelivery', 'KHQR')");
                table.HasCheckConstraint("CK_Payments_Status",
                    "\"PaymentStatus\" IN ('Pending', 'AwaitingConfirmation', 'Paid', 'Failed', 'Cancelled', 'RefundPending', 'PartiallyRefunded', 'Refunded')");
                table.HasCheckConstraint("CK_Payments_Amount_NonNegative", "\"Amount\" >= 0");
            });
            entity.HasOne(payment => payment.Order).WithOne(order => order.Payment)
                .HasForeignKey<Payment>(payment => payment.OrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(payment => payment.CashCollectedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RestaurantStaffMember>(entity =>
        {
            entity.HasKey(member => new { member.RestaurantId, member.UserId });
            entity.Property(member => member.Role).HasMaxLength(20).HasDefaultValue("Staff").IsRequired();
            entity.Property(member => member.IsActive).HasDefaultValue(true);
            entity.HasIndex(member => new { member.UserId, member.IsActive });
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_RestaurantStaffMembers_Role", "\"Role\" IN ('Manager', 'Staff')"));
            entity.HasOne(member => member.Restaurant).WithMany(restaurant => restaurant.StaffMembers)
                .HasForeignKey(member => member.RestaurantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(member => member.User).WithMany(user => user.RestaurantMemberships)
                .HasForeignKey(member => member.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(member => member.AssignedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RestaurantOperatingHour>(entity =>
        {
            entity.HasKey(hour => new { hour.RestaurantId, hour.DayOfWeek });
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_RestaurantOperatingHours_DayOfWeek",
                    "\"DayOfWeek\" BETWEEN 0 AND 6");
                table.HasCheckConstraint("CK_RestaurantOperatingHours_TimeRange",
                    "\"IsClosed\" = TRUE OR (\"OpensAt\" IS NOT NULL AND \"ClosesAt\" IS NOT NULL AND \"OpensAt\" <> \"ClosesAt\")");
            });
            entity.HasOne(hour => hour.Restaurant).WithMany(restaurant => restaurant.OperatingHours)
                .HasForeignKey(hour => hour.RestaurantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DeliveryZone>(entity =>
        {
            entity.HasKey(zone => zone.Id);
            entity.Property(zone => zone.Name).HasMaxLength(100).IsRequired();
            entity.Property(zone => zone.City).HasMaxLength(100).HasDefaultValue("Phnom Penh").IsRequired();
            entity.Property(zone => zone.DeliveryFee).HasPrecision(10, 2);
            entity.HasIndex(zone => new { zone.City, zone.IsActive });
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_DeliveryZones_DeliveryFee_NonNegative", "\"DeliveryFee\" >= 0"));
        });

        modelBuilder.Entity<DeliveryZoneDistrict>(entity =>
        {
            entity.HasKey(area => area.Id);
            entity.Property(area => area.City).HasMaxLength(100).IsRequired();
            entity.Property(area => area.District).HasMaxLength(100).IsRequired();
            entity.HasIndex(area => new { area.City, area.District }).IsUnique();
            entity.HasOne(area => area.DeliveryZone).WithMany(zone => zone.Districts)
                .HasForeignKey(area => area.DeliveryZoneId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CourierProfile>(entity =>
        {
            entity.HasKey(profile => profile.UserId);
            entity.Property(profile => profile.VehicleType).HasMaxLength(50).IsRequired();
            entity.Property(profile => profile.VehiclePlate).HasMaxLength(30);
            entity.Property(profile => profile.Status).HasMaxLength(30).IsRequired();
            entity.HasIndex(profile => new { profile.Status, profile.IsAvailable });
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_CourierProfiles_Status",
                "\"Status\" IN ('PendingApproval', 'Active', 'Suspended')"));
            entity.HasOne(profile => profile.User).WithOne()
                .HasForeignKey<CourierProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DeliveryJob>(entity =>
        {
            entity.HasKey(job => job.Id);
            entity.HasIndex(job => job.OrderId).IsUnique();
            entity.Property(job => job.Status).HasMaxLength(30).IsRequired();
            entity.Property(job => job.FailureReason).HasMaxLength(500);
            entity.Property(job => job.ConfirmationCodeProtected).HasMaxLength(1000);
            entity.HasIndex(job => new { job.Status, job.CreatedAtUtc });
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_DeliveryJobs_Status",
                    "\"Status\" IN ('AwaitingAssignment', 'Assigned', 'Accepted', 'PickedUp', 'Delivered', 'DeliveryFailed', 'Cancelled')");
                table.HasCheckConstraint("CK_DeliveryJobs_ConfirmationCodeAttempts",
                    "\"ConfirmationCodeFailedAttempts\" BETWEEN 0 AND 5");
            });
            entity.HasOne(job => job.Order).WithOne(order => order.DeliveryJob)
                .HasForeignKey<DeliveryJob>(job => job.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CourierAssignment>(entity =>
        {
            entity.HasKey(assignment => assignment.Id);
            entity.Property(assignment => assignment.Status).HasMaxLength(20).IsRequired();
            entity.Property(assignment => assignment.Notes).HasMaxLength(500);
            entity.HasIndex(assignment => assignment.DeliveryJobId)
                .IsUnique().HasFilter("\"Status\" IN ('Offered', 'Accepted')");
            entity.HasIndex(assignment => assignment.CourierUserId)
                .IsUnique().HasFilter("\"Status\" IN ('Offered', 'Accepted')");
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_CourierAssignments_Status",
                "\"Status\" IN ('Offered', 'Accepted', 'Declined', 'Withdrawn', 'Completed')"));
            entity.HasOne(assignment => assignment.DeliveryJob).WithMany(job => job.Assignments)
                .HasForeignKey(assignment => assignment.DeliveryJobId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(assignment => assignment.Courier).WithMany()
                .HasForeignKey(assignment => assignment.CourierUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(assignment => assignment.AssignedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DeliveryEvent>(entity =>
        {
            entity.HasKey(deliveryEvent => deliveryEvent.Id);
            entity.Property(deliveryEvent => deliveryEvent.EventType).HasMaxLength(40).IsRequired();
            entity.Property(deliveryEvent => deliveryEvent.Notes).HasMaxLength(500);
            entity.HasIndex(deliveryEvent => new { deliveryEvent.DeliveryJobId, deliveryEvent.OccurredAtUtc });
            entity.HasOne(deliveryEvent => deliveryEvent.DeliveryJob).WithMany(job => job.Events)
                .HasForeignKey(deliveryEvent => deliveryEvent.DeliveryJobId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(deliveryEvent => deliveryEvent.ActorUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<DeliveryLocation>(entity =>
        {
            entity.HasKey(location => location.DeliveryJobId);
            entity.HasIndex(location => location.UpdatedAtUtc);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_DeliveryLocations_Latitude",
                    "\"Latitude\" BETWEEN -90 AND 90");
                table.HasCheckConstraint("CK_DeliveryLocations_Longitude",
                    "\"Longitude\" BETWEEN -180 AND 180");
                table.HasCheckConstraint("CK_DeliveryLocations_Accuracy_NonNegative",
                    "\"AccuracyMeters\" IS NULL OR \"AccuracyMeters\" >= 0");
            });
            entity.HasOne(location => location.DeliveryJob).WithOne(job => job.CurrentLocation)
                .HasForeignKey<DeliveryLocation>(location => location.DeliveryJobId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(location => location.CourierUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.FromStatus).HasMaxLength(30);
            entity.Property(history => history.ToStatus).HasMaxLength(30).IsRequired();
            entity.Property(history => history.Reason).HasMaxLength(500);
            entity.HasIndex(history => new { history.OrderId, history.OccurredAtUtc });
            entity.HasOne(history => history.Order).WithMany(order => order.StatusHistory)
                .HasForeignKey(history => history.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(history => history.ActorUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.TransactionType).HasMaxLength(30).IsRequired();
            entity.Property(transaction => transaction.Status).HasMaxLength(20).IsRequired();
            entity.Property(transaction => transaction.Amount).HasPrecision(10, 2);
            entity.Property(transaction => transaction.CurrencyCode).HasMaxLength(3)
                .HasDefaultValue("USD").IsRequired();
            entity.Property(transaction => transaction.ProviderCode).HasMaxLength(50);
            entity.Property(transaction => transaction.ProviderReference).HasMaxLength(200);
            entity.Property(transaction => transaction.ProviderEventId).HasMaxLength(200);
            entity.Property(transaction => transaction.IdempotencyKey).HasMaxLength(100);
            entity.Property(transaction => transaction.FailureCode).HasMaxLength(100);
            entity.HasIndex(transaction => new { transaction.PaymentId, transaction.CreatedAtUtc });
            entity.HasIndex(transaction => transaction.ProviderReference).IsUnique()
                .HasFilter("\"ProviderReference\" IS NOT NULL");
            entity.HasIndex(transaction => transaction.ProviderEventId).IsUnique()
                .HasFilter("\"ProviderEventId\" IS NOT NULL");
            entity.HasIndex(transaction => transaction.IdempotencyKey).IsUnique()
                .HasFilter("\"IdempotencyKey\" IS NOT NULL");
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_PaymentTransactions_Type",
                    "\"TransactionType\" IN ('Charge', 'CashCollection', 'Refund')");
                table.HasCheckConstraint("CK_PaymentTransactions_Status",
                    "\"Status\" IN ('Pending', 'Succeeded', 'Failed')");
                table.HasCheckConstraint("CK_PaymentTransactions_Amount_Positive", "\"Amount\" > 0");
            });
            entity.HasOne(transaction => transaction.Payment).WithMany(payment => payment.Transactions)
                .HasForeignKey(transaction => transaction.PaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(transaction => transaction.RecordedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
