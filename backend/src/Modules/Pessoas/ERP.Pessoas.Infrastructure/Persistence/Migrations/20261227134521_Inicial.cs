using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Pessoas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "pessoas");

            migrationBuilder.CreateTable(
                name: "Pessoas",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    NomeFantasia = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true, collation: "Latin1_General_100_CI_AI"),
                    RgInscricaoEstadual = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    IsentoInscricaoEstadual = table.Column<bool>(type: "bit", nullable: false),
                    DataNascimentoFundacao = table.Column<DateOnly>(type: "date", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Celular = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    Telefone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Responsavel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IndicadorContribuinte = table.Column<int>(type: "int", nullable: false),
                    ConsumidorFinal = table.Column<bool>(type: "bit", nullable: false),
                    InscricaoMunicipal = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    InscricaoSuframa = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EmailNotaFiscal = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdEstrangeiro = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Documento = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    Situacao = table.Column<int>(type: "int", nullable: false),
                    Excluida = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pessoas", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.UniqueConstraint("AK_Pessoas_TenantId_Id", x => new { x.TenantId, x.Id })
                        .Annotation("SqlServer:Clustered", true);
                });

            migrationBuilder.CreateTable(
                name: "Clientes",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LimiteCredito = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: false),
                    DescontoFixo = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CondicaoPagamentoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BloqueioAutomaticoAtraso = table.Column<bool>(type: "bit", nullable: false),
                    VendedorResponsavelId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Retirado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Clientes_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Clientes_Pessoas_TenantId_VendedorResponsavelId",
                        columns: x => new { x.TenantId, x.VendedorResponsavelId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" });
                });

            migrationBuilder.CreateTable(
                name: "Colaboradores",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cargo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Salario = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: true),
                    DataAdmissao = table.Column<DateOnly>(type: "date", nullable: true),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Retirado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Colaboradores", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Colaboradores_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Contatos",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Departamento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Celular = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    Telefone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contatos", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Contatos_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Enderecos",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NomeLocal = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Cep = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Logradouro = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Complemento = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Bairro = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Cidade = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Uf = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    CodigoIbge = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    Principal = table.Column<bool>(type: "bit", nullable: false),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enderecos", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Enderecos_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Fornecedores",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrazoEntregaDias = table.Column<int>(type: "int", nullable: false),
                    PedidoMinimo = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: false),
                    FretePadrao = table.Column<int>(type: "int", nullable: false),
                    ChavePix = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Retirado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fornecedores", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Fornecedores_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transportadoras",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContatoResponsavel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SiteRastreio = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Retirado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transportadoras", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Transportadoras_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vendedores",
                schema: "pessoas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NomeExibicao = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ComissaoPadrao = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MetaMensal = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataAdmissao = table.Column<DateOnly>(type: "date", nullable: true),
                    DataInativacao = table.Column<DateOnly>(type: "date", nullable: true),
                    PessoaExcluida = table.Column<bool>(type: "bit", nullable: false),
                    PessoaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Retirado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vendedores", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_Vendedores_Pessoas_TenantId_PessoaId",
                        columns: x => new { x.TenantId, x.PessoaId },
                        principalSchema: "pessoas",
                        principalTable: "Pessoas",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TenantId_PessoaId",
                schema: "pessoas",
                table: "Clientes",
                columns: new[] { "TenantId", "PessoaId" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TenantId_VendedorResponsavelId",
                schema: "pessoas",
                table: "Clientes",
                columns: new[] { "TenantId", "VendedorResponsavelId" });

            migrationBuilder.CreateIndex(
                name: "IX_Colaboradores_TenantId_PessoaId",
                schema: "pessoas",
                table: "Colaboradores",
                columns: new[] { "TenantId", "PessoaId" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Contatos_TenantId_PessoaId_Id",
                schema: "pessoas",
                table: "Contatos",
                columns: new[] { "TenantId", "PessoaId", "Id" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Enderecos_TenantId_PessoaId_Id",
                schema: "pessoas",
                table: "Enderecos",
                columns: new[] { "TenantId", "PessoaId", "Id" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Fornecedores_TenantId_PessoaId",
                schema: "pessoas",
                table: "Fornecedores",
                columns: new[] { "TenantId", "PessoaId" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Pessoas_TenantId_Documento",
                schema: "pessoas",
                table: "Pessoas",
                columns: new[] { "TenantId", "Documento" },
                unique: true,
                filter: "[Documento] IS NOT NULL AND [Excluida] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Pessoas_TenantId_Email",
                schema: "pessoas",
                table: "Pessoas",
                columns: new[] { "TenantId", "Email" },
                unique: true,
                filter: "[Excluida] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Pessoas_TenantId_Nome_Id",
                schema: "pessoas",
                table: "Pessoas",
                columns: new[] { "TenantId", "Nome", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Transportadoras_TenantId_PessoaId",
                schema: "pessoas",
                table: "Transportadoras",
                columns: new[] { "TenantId", "PessoaId" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "IX_Vendedores_TenantId_Codigo",
                schema: "pessoas",
                table: "Vendedores",
                columns: new[] { "TenantId", "Codigo" },
                unique: true,
                filter: "[Codigo] IS NOT NULL AND [Retirado] = 0 AND [PessoaExcluida] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Vendedores_TenantId_PessoaId",
                schema: "pessoas",
                table: "Vendedores",
                columns: new[] { "TenantId", "PessoaId" },
                unique: true)
                .Annotation("SqlServer:Clustered", true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Clientes",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Colaboradores",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Contatos",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Enderecos",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Fornecedores",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Transportadoras",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Vendedores",
                schema: "pessoas");

            migrationBuilder.DropTable(
                name: "Pessoas",
                schema: "pessoas");
        }
    }
}
