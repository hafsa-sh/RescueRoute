using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RescueRoute.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmergencyRequestWorkflowFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "VolunteerProfiles",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                table: "VolunteerProfiles",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "VolunteerProfiles",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AssignedAt",
                table: "EmergencyRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedVolunteerId",
                table: "EmergencyRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "EmergencyRequests",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "EmergencyRequests",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProgressNotes",
                table: "EmergencyRequests",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProgressStatus",
                table: "EmergencyRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "RequesterConfirmedAt",
                table: "EmergencyRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedAt",
                table: "EmergencyRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VolunteerAcceptedAt",
                table: "EmergencyRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VolunteerCompletedAt",
                table: "EmergencyRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VolunteerResponseStatus",
                table: "EmergencyRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "VolunteerProfiles");

            migrationBuilder.DropColumn(
                name: "Location",
                table: "VolunteerProfiles");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "VolunteerProfiles");

            migrationBuilder.DropColumn(
                name: "AssignedAt",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "AssignedVolunteerId",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "ProgressNotes",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "ProgressStatus",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "RequesterConfirmedAt",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "VolunteerAcceptedAt",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "VolunteerCompletedAt",
                table: "EmergencyRequests");

            migrationBuilder.DropColumn(
                name: "VolunteerResponseStatus",
                table: "EmergencyRequests");
        }
    }
}
