using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InsuranceSys.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyWorkmenCompDetails : Migration
    {
        /// <summary>
        /// Creates PolicyWorkmenCompDetails only. Do not run this in place of 023_PolicyWorkmenCompDetails.sql.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PolicyWorkmenCompDetails",
                columns: table => new
                {
                    PolicyWorkmenCompDetailsId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PolicyId = table.Column<int>(type: "int", nullable: false),
                    BusinessNature = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    WorkSiteAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PolicyBasis = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    SkilledWorkerCount = table.Column<int>(type: "int", nullable: false),
                    SkilledAnnualWages = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UnskilledWorkerCount = table.Column<int>(type: "int", nullable: false),
                    UnskilledAnnualWages = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ClericalStaffCount = table.Column<int>(type: "int", nullable: true),
                    ClericalAnnualWages = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IncludesContractWorkers = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ContractorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MedicalExtensionLimit = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IncludeOccupationalDisease = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IncludeCompressedAirTerrorism = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyWorkmenCompDetails", x => x.PolicyWorkmenCompDetailsId);
                    table.ForeignKey(
                        name: "FK_PolicyWorkmenCompDetails_PolicyDetails_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "PolicyDetails",
                        principalColumn: "PolicyID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_PolicyWorkmenCompDetails_PolicyId",
                table: "PolicyWorkmenCompDetails",
                column: "PolicyId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PolicyWorkmenCompDetails");
        }
    }
}
