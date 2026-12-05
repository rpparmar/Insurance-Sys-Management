using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InsuranceSys.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdToCustomerAndLead : Migration
    {
        /// <summary>
        /// Adds nullable UserId on CustomersInfo and LeadManagement. The value is the creator's AgencyUsers.UserId.
        /// Existing rows stay null. Do not run this in place of 012_CustomerAndLead_UserId.sql.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UserId",
                table: "LeadManagement",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UserId",
                table: "CustomersInfo",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeadManagement_UserId",
                table: "LeadManagement",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomersInfo_UserId",
                table: "CustomersInfo",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LeadManagement_UserId",
                table: "LeadManagement");

            migrationBuilder.DropIndex(
                name: "IX_CustomersInfo_UserId",
                table: "CustomersInfo");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "LeadManagement");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "CustomersInfo");
        }
    }
}
