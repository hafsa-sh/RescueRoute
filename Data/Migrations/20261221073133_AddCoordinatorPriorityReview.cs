using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RescueRoute.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCoordinatorPriorityReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CoordinatorPriority",
                table: "EmergencyRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PriorityReviewedAt",
                table: "EmergencyRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriorityReviewedById",
                table: "EmergencyRequests",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CoordinatorPriority",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "PriorityReviewedAt",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "PriorityReviewedById",
                table: "EmergencyRequests");
        }
    }
}
