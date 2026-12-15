using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class OocColorRent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ooc_color_rent_id",
                table: "preference",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ooc_color_rent_remaining",
                table: "preference",
                type: "REAL",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ooc_color_rent_id",
                table: "preference");

            migrationBuilder.DropColumn(
                name: "ooc_color_rent_remaining",
                table: "preference");
        }
    }
}
