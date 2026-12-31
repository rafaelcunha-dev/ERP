using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Pessoas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TextoDeBusca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TextoDeBusca",
                schema: "pessoas",
                table: "Pessoas",
                type: "nvarchar(301)",
                maxLength: 301,
                nullable: false,
                defaultValue: "",
                collation: "Latin1_General_100_BIN2");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TextoDeBusca",
                schema: "pessoas",
                table: "Pessoas");
        }
    }
}
