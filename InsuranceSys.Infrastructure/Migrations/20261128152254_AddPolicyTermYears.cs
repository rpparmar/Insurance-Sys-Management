using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InsuranceSys.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyTermYears : Migration
    {
        /// <summary>
        /// Adds the two nullable policy-term columns only.
        /// The model snapshot records the full tenant model, but Up does not recreate tables that already exist on a restored tenant.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PolicyTermYears",
                table: "PolicyDetails",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PremiumPaymentTermYears",
                table: "PolicyDetails",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PolicyTermYears",
                table: "PolicyDetails");

            migrationBuilder.DropColumn(
                name: "PremiumPaymentTermYears",
                table: "PolicyDetails");
        }
    }
}
