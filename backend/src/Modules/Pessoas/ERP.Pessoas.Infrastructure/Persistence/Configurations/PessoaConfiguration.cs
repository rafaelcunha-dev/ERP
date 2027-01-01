using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela da pessoa: chaves (D8), busca sem acento (D3), versão de linha (D5) e unicidades sem as pessoas excluídas (D4) da Etapa 04.</summary>
internal sealed class PessoaConfiguration : IEntityTypeConfiguration<Pessoa>
{
    /// <summary>Busca e ordenação sem diferença de caixa e de acento, só no nome e no nome fantasia (D3).</summary>
    public const string CollationSemAcento = "Latin1_General_100_CI_AI";

    /// <summary>Unicidade sem diferença de caixa, com acento, no e-mail e no código de vendedor, sem depender da collation padrão do banco (RN-07, RN-18; D7 da atividade 4.7).</summary>
    public const string CollationSemDiferencaDeCaixa = "Latin1_General_100_CI_AS";

    /// <summary>Comparação pelo código dos caracteres, no texto de busca já normalizado pelo domínio (D41 a D43 da atividade 6.10).</summary>
    public const string CollationBinaria = "Latin1_General_100_BIN2";

    /// <summary>Shadow property da versão da linha, usada como token de concorrência (RNF-03, D5).</summary>
    public const string RowVersionProperty = "RowVersion";

    /// <summary>Shadow property da FK das entidades filhas para a pessoa, junto com o TenantId (D2 da Etapa 04).</summary>
    public const string PessoaIdProperty = "PessoaId";

    /// <summary>Documento guardado, a partir dos dígitos: 11 do CPF ou 14 do CNPJ (RN-14); usado na leitura e nas consultas.</summary>
    public static Documento DocumentoDoNumero(string numero) =>
        numero.Length == 11 ? Documento.CriarCpf(numero).Value : Documento.CriarCnpj(numero).Value;

    public void Configure(EntityTypeBuilder<Pessoa> builder)
    {
        builder.ToTable("Pessoas");

        // D8: Id único e não clusterizado; a tabela é clusterizada na chave alternativa, alvo das FKs compostas.
        builder.HasKey(p => p.Id).IsClustered(false);
        builder.Property(p => p.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).
        builder.Property<Guid>(TenantDbContext.TenantIdProperty);
        builder.HasAlternateKey(TenantDbContext.TenantIdProperty, nameof(Pessoa.Id)).IsClustered();

        builder.Property(p => p.Nome).HasMaxLength(150).UseCollation(CollationSemAcento);
        builder.Property(p => p.NomeFantasia).HasMaxLength(150).UseCollation(CollationSemAcento);

        // D41 a D43 da atividade 6.10: nome e apelido normalizados pelo domínio, separados por "\n" (150 + 1 + 150).
        builder.Property(p => p.TextoDeBusca).HasMaxLength(301).UseCollation(CollationBinaria);
        builder.Property(p => p.RgInscricaoEstadual).HasMaxLength(25);
        builder.Property(p => p.Email).HasMaxLength(80).UseCollation(CollationSemDiferencaDeCaixa);
        builder.Property(p => p.Celular).HasMaxLength(15);
        builder.Property(p => p.Telefone).HasMaxLength(20);
        builder.Property(p => p.Observacoes).HasMaxLength(2000);
        builder.Property(p => p.Responsavel).HasMaxLength(80);
        builder.Property(p => p.InscricaoMunicipal).HasMaxLength(30);
        builder.Property(p => p.InscricaoSuframa).HasMaxLength(20);
        builder.Property(p => p.EmailNotaFiscal).HasMaxLength(100);
        builder.Property(p => p.IdEstrangeiro).HasMaxLength(20);

        // Só os dígitos (RN-14): 11 do CPF ou 14 do CNPJ; a leitura reconstrói pelas fábricas do domínio.
        builder.Property(p => p.Documento)
            .HasConversion(documento => documento!.Numero, numero => DocumentoDoNumero(numero))
            .HasMaxLength(14);

        builder.Property<byte[]>(RowVersionProperty).IsRowVersion();

        // D3: busca e ordenação pelo nome, com desempate pelo Id. Só as não excluídas, com as colunas da listagem e o texto de busca,
        // para a página percorrer só o índice (RNF-04, CA-452 e CA-453; D35 e item 11 da atividade 6.10); a Excluida entra para o
        // índice filtrado cobrir a consulta.
        builder.HasIndex(TenantDbContext.TenantIdProperty, nameof(Pessoa.Nome), nameof(Pessoa.Id))
            .HasFilter("[Excluida] = 0")
            .IncludeProperties(p => new
            {
                p.Tipo,
                p.NomeFantasia,
                p.Documento,
                p.Celular,
                p.Telefone,
                p.Email,
                p.Situacao,
                p.Excluida,
                p.TextoDeBusca,
            });

        // D4: documento e e-mail únicos na empresa, sem as pessoas excluídas (RN-07 e RN-14).
        builder.HasIndex(TenantDbContext.TenantIdProperty, nameof(Pessoa.Documento))
            .IsUnique()
            .HasFilter("[Documento] IS NOT NULL AND [Excluida] = 0");
        builder.HasIndex(TenantDbContext.TenantIdProperty, nameof(Pessoa.Email))
            .IsUnique()
            .HasFilter("[Excluida] = 0");
    }
}
