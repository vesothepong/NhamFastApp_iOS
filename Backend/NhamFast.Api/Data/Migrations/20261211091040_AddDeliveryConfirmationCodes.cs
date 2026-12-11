using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NhamFast.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryConfirmationCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConfirmationCodeExpiresAtUtc",
                table: "DeliveryJobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConfirmationCodeFailedAttempts",
                table: "DeliveryJobs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ConfirmationCodeProtected",
                table: "DeliveryJobs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_DeliveryJobs_ConfirmationCodeAttempts",
                table: "DeliveryJobs",
                sql: "\"ConfirmationCodeFailedAttempts\" BETWEEN 0 AND 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_DeliveryJobs_ConfirmationCodeAttempts",
                table: "DeliveryJobs");

            migrationBuilder.DropColumn(
                name: "ConfirmationCodeExpiresAtUtc",
                table: "DeliveryJobs");

            migrationBuilder.DropColumn(
                name: "ConfirmationCodeFailedAttempts",
                table: "DeliveryJobs");

            migrationBuilder.DropColumn(
                name: "ConfirmationCodeProtected",
                table: "DeliveryJobs");
        }
    }
}
