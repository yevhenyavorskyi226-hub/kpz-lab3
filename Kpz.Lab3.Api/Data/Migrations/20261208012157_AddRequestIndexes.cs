using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kpz.Lab3.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRequestIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ServiceRequests_TechnicianId",
                table: "ServiceRequests");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRequests_ScheduledDate_SlotStart",
                table: "ServiceRequests",
                columns: new[] { "ScheduledDate", "SlotStart" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRequests_TechnicianId_ScheduledDate",
                table: "ServiceRequests",
                columns: new[] { "TechnicianId", "ScheduledDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ServiceRequests_ScheduledDate_SlotStart",
                table: "ServiceRequests");

            migrationBuilder.DropIndex(
                name: "IX_ServiceRequests_TechnicianId_ScheduledDate",
                table: "ServiceRequests");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRequests_TechnicianId",
                table: "ServiceRequests",
                column: "TechnicianId");
        }
    }
}
