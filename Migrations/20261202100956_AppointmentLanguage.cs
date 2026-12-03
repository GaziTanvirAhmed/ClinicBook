using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicBook.Migrations
{
    /// <inheritdoc />
    public partial class AppointmentLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Language",
                table: "Appointments",
                type: "TEXT",
                maxLength: 2,
                nullable: false,
                defaultValue: "en");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Language",
                table: "Appointments");
        }
    }
}
