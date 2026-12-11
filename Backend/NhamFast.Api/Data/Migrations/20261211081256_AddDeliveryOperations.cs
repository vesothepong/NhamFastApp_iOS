using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NhamFast.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MenuItems_MenuCategories_MenuCategoryId",
                table: "MenuItems");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Addresses_AddressId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_RestaurantStaffMembers_UserId",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropIndex(
                name: "IX_Orders_RestaurantId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_MenuItems_MenuCategoryId",
                table: "MenuItems");

            migrationBuilder.DropIndex(
                name: "IX_MenuItems_RestaurantId",
                table: "MenuItems");

            migrationBuilder.DropIndex(
                name: "IX_MenuCategories_RestaurantId",
                table: "MenuCategories");

            migrationBuilder.DropIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses");

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedByUserId",
                table: "RestaurantStaffMembers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeactivatedAtUtc",
                table: "RestaurantStaffMembers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "RestaurantStaffMembers",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "RestaurantStaffMembers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Staff");

            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                table: "Restaurants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CashCollectedAtUtc",
                table: "Payments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CashCollectedByUserId",
                table: "Payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "Payments",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "USD");

            migrationBuilder.AlterColumn<Guid>(
                name: "AddressId",
                table: "Orders",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "Orders",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "USD");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryAddressLabel",
                table: "Orders",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryAddressLine",
                table: "Orders",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryCity",
                table: "Orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryDistrict",
                table: "Orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "DeliveryLatitude",
                table: "Orders",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "DeliveryLongitude",
                table: "Orders",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryPhoneNumber",
                table: "Orders",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DeliveryRecipientName",
                table: "Orders",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "DeliveryZoneId",
                table: "Orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Orders" AS o
                SET "DeliveryAddressLabel" = a."Label",
                    "DeliveryRecipientName" = a."RecipientName",
                    "DeliveryPhoneNumber" = a."PhoneNumber",
                    "DeliveryAddressLine" = a."AddressLine",
                    "DeliveryDistrict" = a."District",
                    "DeliveryCity" = a."City",
                    "DeliveryLatitude" = a."Latitude",
                    "DeliveryLongitude" = a."Longitude"
                FROM "Addresses" AS a
                WHERE a."Id" = o."AddressId";
                """);

            migrationBuilder.Sql("""
                WITH ranked_defaults AS (
                    SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "UserId" ORDER BY "Id") AS position
                    FROM "Addresses"
                    WHERE "IsDefault" = TRUE
                )
                UPDATE "Addresses" AS a
                SET "IsDefault" = FALSE
                FROM ranked_defaults AS r
                WHERE a."Id" = r."Id" AND r.position > 1;
                """);

            migrationBuilder.Sql("""
                UPDATE "Restaurants"
                SET "ApprovalStatus" = CASE WHEN "IsActive" THEN 'Active' ELSE 'Suspended' END;
                """);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_MenuCategories_RestaurantId_Id",
                table: "MenuCategories",
                columns: new[] { "RestaurantId", "Id" });

            migrationBuilder.CreateTable(
                name: "CourierProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    VehiclePlate = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourierProfiles", x => x.UserId);
                    table.CheckConstraint("CK_CourierProfiles_Status", "\"Status\" IN ('PendingApproval', 'Active', 'Suspended')");
                    table.ForeignKey(
                        name: "FK_CourierProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DeliveredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryJobs", x => x.Id);
                    table.CheckConstraint("CK_DeliveryJobs_Status", "\"Status\" IN ('AwaitingAssignment', 'Assigned', 'Accepted', 'PickedUp', 'Delivered', 'DeliveryFailed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_DeliveryJobs_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO "DeliveryJobs" ("Id", "OrderId", "Status", "CreatedAtUtc")
                SELECT gen_random_uuid(), o."Id",
                    CASE o."Status"
                        WHEN 'Delivered' THEN 'Delivered'
                        WHEN 'Cancelled' THEN 'Cancelled'
                        WHEN 'OutForDelivery' THEN 'PickedUp'
                        ELSE 'AwaitingAssignment'
                    END,
                    CURRENT_TIMESTAMP
                FROM "Orders" AS o;
                """);

            migrationBuilder.CreateTable(
                name: "DeliveryZones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "Phnom Penh"),
                    DeliveryFee = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryZones", x => x.Id);
                    table.CheckConstraint("CK_DeliveryZones_DeliveryFee_NonNegative", "\"DeliveryFee\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "OrderStatusHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    FromStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ToStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderStatusHistory_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderStatusHistory_Users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.Sql("""
                INSERT INTO "OrderStatusHistory" ("Id", "OrderId", "FromStatus", "ToStatus", "Reason", "OccurredAtUtc")
                SELECT gen_random_uuid(), o."Id", NULL, o."Status",
                    'Current state captured during delivery migration; prior transitions were not recorded.',
                    CURRENT_TIMESTAMP
                FROM "Orders" AS o;
                """);

            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "USD"),
                    ProviderCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ProviderReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ProviderEventId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.Id);
                    table.CheckConstraint("CK_PaymentTransactions_Amount_Positive", "\"Amount\" > 0");
                    table.CheckConstraint("CK_PaymentTransactions_Status", "\"Status\" IN ('Pending', 'Succeeded', 'Failed')");
                    table.CheckConstraint("CK_PaymentTransactions_Type", "\"TransactionType\" IN ('Charge', 'CashCollection', 'Refund')");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "RestaurantOperatingHours",
                columns: table => new
                {
                    RestaurantId = table.Column<Guid>(type: "uuid", nullable: false),
                    DayOfWeek = table.Column<short>(type: "smallint", nullable: false),
                    OpensAt = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    ClosesAt = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantOperatingHours", x => new { x.RestaurantId, x.DayOfWeek });
                    table.CheckConstraint("CK_RestaurantOperatingHours_DayOfWeek", "\"DayOfWeek\" BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_RestaurantOperatingHours_TimeRange", "\"IsClosed\" = TRUE OR (\"OpensAt\" IS NOT NULL AND \"ClosesAt\" IS NOT NULL AND \"OpensAt\" <> \"ClosesAt\")");
                    table.ForeignKey(
                        name: "FK_RestaurantOperatingHours_Restaurants_RestaurantId",
                        column: x => x.RestaurantId,
                        principalTable: "Restaurants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourierAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveryJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourierUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RespondedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourierAssignments", x => x.Id);
                    table.CheckConstraint("CK_CourierAssignments_Status", "\"Status\" IN ('Offered', 'Accepted', 'Declined', 'Withdrawn', 'Completed')");
                    table.ForeignKey(
                        name: "FK_CourierAssignments_DeliveryJobs_DeliveryJobId",
                        column: x => x.DeliveryJobId,
                        principalTable: "DeliveryJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourierAssignments_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CourierAssignments_Users_CourierUserId",
                        column: x => x.CourierUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveryJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryEvents_DeliveryJobs_DeliveryJobId",
                        column: x => x.DeliveryJobId,
                        principalTable: "DeliveryJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeliveryEvents_Users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryLocations",
                columns: table => new
                {
                    DeliveryJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourierUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    AccuracyMeters = table.Column<double>(type: "double precision", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryLocations", x => x.DeliveryJobId);
                    table.CheckConstraint("CK_DeliveryLocations_Accuracy_NonNegative", "\"AccuracyMeters\" IS NULL OR \"AccuracyMeters\" >= 0");
                    table.CheckConstraint("CK_DeliveryLocations_Latitude", "\"Latitude\" BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_DeliveryLocations_Longitude", "\"Longitude\" BETWEEN -180 AND 180");
                    table.ForeignKey(
                        name: "FK_DeliveryLocations_DeliveryJobs_DeliveryJobId",
                        column: x => x.DeliveryJobId,
                        principalTable: "DeliveryJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryLocations_Users_CourierUserId",
                        column: x => x.CourierUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryZoneDistricts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveryZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    District = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryZoneDistricts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryZoneDistricts_DeliveryZones_DeliveryZoneId",
                        column: x => x.DeliveryZoneId,
                        principalTable: "DeliveryZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantStaffMembers_AssignedByUserId",
                table: "RestaurantStaffMembers",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantStaffMembers_UserId_IsActive",
                table: "RestaurantStaffMembers",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_RestaurantStaffMembers_Role",
                table: "RestaurantStaffMembers",
                sql: "\"Role\" IN ('Manager', 'Staff')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Restaurants_ApprovalStatus",
                table: "Restaurants",
                sql: "\"ApprovalStatus\" IN ('PendingApproval', 'Active', 'Suspended')");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CashCollectedByUserId",
                table: "Payments",
                column: "CashCollectedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Amount_NonNegative",
                table: "Payments",
                sql: "\"Amount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Method",
                table: "Payments",
                sql: "\"PaymentMethod\" IN ('CashOnDelivery', 'KHQR')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Status",
                table: "Payments",
                sql: "\"PaymentStatus\" IN ('Pending', 'AwaitingConfirmation', 'Paid', 'Failed', 'Cancelled', 'RefundPending', 'PartiallyRefunded', 'Refunded')");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_DeliveryZoneId",
                table: "Orders",
                column: "DeliveryZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_RestaurantId_Status_CreatedAtUtc",
                table: "Orders",
                columns: new[] { "RestaurantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreatedAtUtc",
                table: "Orders",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId_CreatedAtUtc",
                table: "Orders",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Amounts_NonNegative",
                table: "Orders",
                sql: "\"Subtotal\" >= 0 AND \"DeliveryFee\" >= 0 AND \"TotalAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders",
                sql: "\"Status\" IN ('AwaitingPayment', 'Pending', 'Accepted', 'Preparing', 'ReadyForPickup', 'CourierAssigned', 'PickedUp', 'OutForDelivery', 'Delivered', 'DeliveryFailed', 'Cancelled')");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId_MenuItemId",
                table: "OrderItems",
                columns: new[] { "OrderId", "MenuItemId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItems_Amounts_NonNegative",
                table: "OrderItems",
                sql: "\"UnitPrice\" >= 0 AND \"Subtotal\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItems_Quantity_Positive",
                table: "OrderItems",
                sql: "\"Quantity\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_RestaurantId_MenuCategoryId",
                table: "MenuItems",
                columns: new[] { "RestaurantId", "MenuCategoryId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_MenuItems_Price_NonNegative",
                table: "MenuItems",
                sql: "\"Price\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses",
                column: "UserId",
                unique: true,
                filter: "\"IsDefault\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_CourierAssignments_AssignedByUserId",
                table: "CourierAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourierAssignments_CourierUserId",
                table: "CourierAssignments",
                column: "CourierUserId",
                unique: true,
                filter: "\"Status\" IN ('Offered', 'Accepted')");

            migrationBuilder.CreateIndex(
                name: "IX_CourierAssignments_DeliveryJobId",
                table: "CourierAssignments",
                column: "DeliveryJobId",
                unique: true,
                filter: "\"Status\" IN ('Offered', 'Accepted')");

            migrationBuilder.CreateIndex(
                name: "IX_CourierProfiles_Status_IsAvailable",
                table: "CourierProfiles",
                columns: new[] { "Status", "IsAvailable" });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryEvents_ActorUserId",
                table: "DeliveryEvents",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryEvents_DeliveryJobId_OccurredAtUtc",
                table: "DeliveryEvents",
                columns: new[] { "DeliveryJobId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryJobs_OrderId",
                table: "DeliveryJobs",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryJobs_Status_CreatedAtUtc",
                table: "DeliveryJobs",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryLocations_CourierUserId",
                table: "DeliveryLocations",
                column: "CourierUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryLocations_UpdatedAtUtc",
                table: "DeliveryLocations",
                column: "UpdatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryZoneDistricts_City_District",
                table: "DeliveryZoneDistricts",
                columns: new[] { "City", "District" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryZoneDistricts_DeliveryZoneId",
                table: "DeliveryZoneDistricts",
                column: "DeliveryZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryZones_City_IsActive",
                table: "DeliveryZones",
                columns: new[] { "City", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistory_ActorUserId",
                table: "OrderStatusHistory",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistory_OrderId_OccurredAtUtc",
                table: "OrderStatusHistory",
                columns: new[] { "OrderId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_IdempotencyKey",
                table: "PaymentTransactions",
                column: "IdempotencyKey",
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PaymentId_CreatedAtUtc",
                table: "PaymentTransactions",
                columns: new[] { "PaymentId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_ProviderEventId",
                table: "PaymentTransactions",
                column: "ProviderEventId",
                unique: true,
                filter: "\"ProviderEventId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_ProviderReference",
                table: "PaymentTransactions",
                column: "ProviderReference",
                unique: true,
                filter: "\"ProviderReference\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_RecordedByUserId",
                table: "PaymentTransactions",
                column: "RecordedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_MenuItems_MenuCategories_RestaurantId_MenuCategoryId",
                table: "MenuItems",
                columns: new[] { "RestaurantId", "MenuCategoryId" },
                principalTable: "MenuCategories",
                principalColumns: new[] { "RestaurantId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Addresses_AddressId",
                table: "Orders",
                column: "AddressId",
                principalTable: "Addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_DeliveryZones_DeliveryZoneId",
                table: "Orders",
                column: "DeliveryZoneId",
                principalTable: "DeliveryZones",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Users_CashCollectedByUserId",
                table: "Payments",
                column: "CashCollectedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_RestaurantStaffMembers_Users_AssignedByUserId",
                table: "RestaurantStaffMembers",
                column: "AssignedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MenuItems_MenuCategories_RestaurantId_MenuCategoryId",
                table: "MenuItems");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Addresses_AddressId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_DeliveryZones_DeliveryZoneId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Users_CashCollectedByUserId",
                table: "Payments");

            migrationBuilder.DropForeignKey(
                name: "FK_RestaurantStaffMembers_Users_AssignedByUserId",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropTable(
                name: "CourierAssignments");

            migrationBuilder.DropTable(
                name: "CourierProfiles");

            migrationBuilder.DropTable(
                name: "DeliveryEvents");

            migrationBuilder.DropTable(
                name: "DeliveryLocations");

            migrationBuilder.DropTable(
                name: "DeliveryZoneDistricts");

            migrationBuilder.DropTable(
                name: "OrderStatusHistory");

            migrationBuilder.DropTable(
                name: "PaymentTransactions");

            migrationBuilder.DropTable(
                name: "RestaurantOperatingHours");

            migrationBuilder.DropTable(
                name: "DeliveryJobs");

            migrationBuilder.DropTable(
                name: "DeliveryZones");

            migrationBuilder.DropIndex(
                name: "IX_RestaurantStaffMembers_AssignedByUserId",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropIndex(
                name: "IX_RestaurantStaffMembers_UserId_IsActive",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RestaurantStaffMembers_Role",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Restaurants_ApprovalStatus",
                table: "Restaurants");

            migrationBuilder.DropIndex(
                name: "IX_Payments_CashCollectedByUserId",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Amount_NonNegative",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Method",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Status",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Orders_DeliveryZoneId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_RestaurantId_Status_CreatedAtUtc",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_CreatedAtUtc",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId_CreatedAtUtc",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Amounts_NonNegative",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_OrderId_MenuItemId",
                table: "OrderItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItems_Amounts_NonNegative",
                table: "OrderItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItems_Quantity_Positive",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_MenuItems_RestaurantId_MenuCategoryId",
                table: "MenuItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MenuItems_Price_NonNegative",
                table: "MenuItems");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_MenuCategories_RestaurantId_Id",
                table: "MenuCategories");

            migrationBuilder.DropIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses");

            migrationBuilder.DropColumn(
                name: "AssignedByUserId",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropColumn(
                name: "DeactivatedAtUtc",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "RestaurantStaffMembers");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "Restaurants");

            migrationBuilder.DropColumn(
                name: "CashCollectedAtUtc",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CashCollectedByUserId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryAddressLabel",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryAddressLine",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryCity",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryDistrict",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryLatitude",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryLongitude",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryPhoneNumber",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryRecipientName",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryZoneId",
                table: "Orders");

            migrationBuilder.AlterColumn<Guid>(
                name: "AddressId",
                table: "Orders",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantStaffMembers_UserId",
                table: "RestaurantStaffMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_RestaurantId",
                table: "Orders",
                column: "RestaurantId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId",
                table: "Orders",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_MenuCategoryId",
                table: "MenuItems",
                column: "MenuCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_RestaurantId",
                table: "MenuItems",
                column: "RestaurantId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategories_RestaurantId",
                table: "MenuCategories",
                column: "RestaurantId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_UserId",
                table: "Addresses",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_MenuItems_MenuCategories_MenuCategoryId",
                table: "MenuItems",
                column: "MenuCategoryId",
                principalTable: "MenuCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Addresses_AddressId",
                table: "Orders",
                column: "AddressId",
                principalTable: "Addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
