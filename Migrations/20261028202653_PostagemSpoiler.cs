using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projeto2.Migrations
{
    /// <inheritdoc />
    public partial class PostagemSpoiler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Spoiler",
                table: "Postagens",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Spoiler",
                table: "Postagens");
        }
    }
}
