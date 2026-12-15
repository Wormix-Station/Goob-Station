using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres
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
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ooc_color_rent_remaining",
                table: "preference",
                type: "double precision",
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
