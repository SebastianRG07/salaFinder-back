using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salafinder.Migrations
{
    /// <inheritdoc />
    public partial class AuditLogDropUserForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_AspNetUsers_userId",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_userId",
                table: "AuditLogs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_userId",
                table: "AuditLogs",
                column: "userId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_AspNetUsers_userId",
                table: "AuditLogs",
                column: "userId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
