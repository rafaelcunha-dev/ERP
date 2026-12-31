using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Pessoas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TextoDeBuscaNoIndiceDaListagem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pessoas_TenantId_Nome_Id",
                schema: "pessoas",
                table: "Pessoas");

            migrationBuilder.CreateIndex(
                name: "IX_Pessoas_TenantId_Nome_Id",
                schema: "pessoas",
                table: "Pessoas",
                columns: new[] { "TenantId", "Nome", "Id" },
                filter: "[Excluida] = 0")
                .Annotation("SqlServer:Include", new[] { "Tipo", "NomeFantasia", "Documento", "Celular", "Telefone", "Email", "Situacao", "Excluida", "TextoDeBusca" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pessoas_TenantId_Nome_Id",
                schema: "pessoas",
                table: "Pessoas");

            migrationBuilder.CreateIndex(
                name: "IX_Pessoas_TenantId_Nome_Id",
                schema: "pessoas",
                table: "Pessoas",
                columns: new[] { "TenantId", "Nome", "Id" },
                filter: "[Excluida] = 0")
                .Annotation("SqlServer:Include", new[] { "Tipo", "NomeFantasia", "Documento", "Celular", "Telefone", "Email", "Situacao", "Excluida" });
        }
    }
}
