using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgriConnect.Officer.API.Migrations
{
    /// <inheritdoc />
    public partial class AddOfficerDecisionUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_OfficerVerifications_SupplierQuotationId",
                table: "OfficerVerifications",
                column: "SupplierQuotationId",
                unique: true,
                filter: "[SupplierQuotationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_OfficerVerifications_SupplyRequestId",
                table: "OfficerVerifications",
                column: "SupplyRequestId",
                unique: true,
                filter: "[SupplierQuotationId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_OfficerVerifications_SupplierQuotationId",
                table: "OfficerVerifications");

            migrationBuilder.DropIndex(
                name: "UX_OfficerVerifications_SupplyRequestId",
                table: "OfficerVerifications");
        }
    }
}
