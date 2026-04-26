using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Movie_Booking_Web_App.Migrations
{
    /// <inheritdoc />
    public partial class AddCinemaImageAndAdminCrud : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Cinemas",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Cinemas");
        }
    }
}
