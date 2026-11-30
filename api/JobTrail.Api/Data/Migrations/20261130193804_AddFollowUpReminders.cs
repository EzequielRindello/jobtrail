using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobTrail.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowUpReminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "follow_up_done",
                table: "applications",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "follow_up_on",
                table: "applications",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_applications_user_id_follow_up_on",
                table: "applications",
                columns: new[] { "user_id", "follow_up_on" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_applications_user_id_follow_up_on",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "follow_up_done",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "follow_up_on",
                table: "applications");
        }
    }
}
