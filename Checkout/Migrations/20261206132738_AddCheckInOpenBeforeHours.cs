using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Checkout.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckInOpenBeforeHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CheckInOpenBeforeHours",
                table: "Events",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheckInOpenBeforeHours",
                table: "Events");
        }
    }
}
