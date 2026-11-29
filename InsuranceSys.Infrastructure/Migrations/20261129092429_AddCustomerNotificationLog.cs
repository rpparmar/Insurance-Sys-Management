using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InsuranceSys.Infrastructure.Migrations
{
    /// <summary>
    /// Adds the reminder log and the two policy renewal switches.
    /// Up does not recreate tables that already exist on a restored tenant. Do not run this in place of 011_CustomerNotificationLog.sql.
    /// </summary>
    public partial class AddCustomerNotificationLog : Migration
    {
        /// <summary>Adds RenewalSmsEnabled, RenewalEmailEnabled, and CustomerNotificationLog.</summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RenewalEmailEnabled",
                table: "PolicyDetails",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "RenewalSmsEnabled",
                table: "PolicyDetails",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "CustomerNotificationLog",
                columns: table => new
                {
                    CustomerNotificationLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    PolicyId = table.Column<int>(type: "int", nullable: true),
                    Channel = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Occasion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OccasionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SentOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    FailureReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerNotificationLog", x => x.CustomerNotificationLogId);
                });

            migrationBuilder.CreateIndex(
                name: "UX_CustomerNotificationLog_Customer_Policy_Channel_Occasion_Date",
                table: "CustomerNotificationLog",
                columns: new[] { "CustomerId", "PolicyId", "Channel", "Occasion", "OccasionDate" },
                unique: true,
                filter: "[PolicyId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerNotificationLog");

            migrationBuilder.DropColumn(
                name: "RenewalEmailEnabled",
                table: "PolicyDetails");

            migrationBuilder.DropColumn(
                name: "RenewalSmsEnabled",
                table: "PolicyDetails");
        }
    }
}
