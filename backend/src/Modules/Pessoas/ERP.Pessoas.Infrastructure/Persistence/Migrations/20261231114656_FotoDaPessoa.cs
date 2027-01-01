using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Pessoas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FotoDaPessoa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Fotos",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Foto_Conteudo = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Foto_Tipo = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fotos", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Fotos_Pessoas_TenantId_Id",
                        columns: x => new { x.TenantId, x.Id },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Fotos_TenantId_Id",
                schema: "pessoas",
                table: "Fotos",
                columns: new[] { "TenantId", "Id" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Fotos",
                schema: "pessoas");
        }
    }
}
