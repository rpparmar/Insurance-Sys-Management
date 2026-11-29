using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InsuranceSys.Infrastructure.Migrations
{
    /// <summary>
    /// Adds RenewalSmsEnabled and RenewalEmailEnabled on PolicyDetails.
    /// Up adds only those two columns. Do not run this in place of 011_PolicyDetails_RenewalReminderFlags.sql.
    /// </summary>
    public partial class AddPolicyRenewalReminderFlags : Migration
    {
        /// <summary>Adds the two renewal switches. Existing rows default to on.</summary>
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RenewalEmailEnabled",
                table: "PolicyDetails");

            migrationBuilder.DropColumn(
                name: "RenewalSmsEnabled",
                table: "PolicyDetails");
        }
    }
}
