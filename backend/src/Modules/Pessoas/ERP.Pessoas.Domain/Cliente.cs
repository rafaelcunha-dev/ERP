using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Cliente (RN-16): relacionamento comercial de venda com a pessoa; entidade filha da Pessoa.</summary>
public sealed class Cliente : Entity
{
    private Cliente()
    {
    }

    /// <summary>Limite de crédito em reais.</summary>
    public decimal LimiteCredito { get; private init; }

    /// <summary>Desconto fixo em porcentagem.</summary>
    public decimal DescontoFixo { get; private init; }

    /// <summary>Condição de pagamento do módulo de Vendas; null significa livre, escolhida na venda.</summary>
    public Guid? CondicaoPagamentoId { get; private init; }

    public bool BloqueioAutomaticoAtraso { get; private init; }

    /// <summary>Id da pessoa que é o vendedor responsável; outras pessoas são referenciadas só pelo Id.</summary>
    public Guid? VendedorResponsavelId { get; private set; }

    /// <summary>Cria o papel: valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    internal static Result<Cliente> Criar(DadosCliente dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error?[] verificacoes =
        [
            Verificacao.Valor(
                dados.LimiteCredito, Verificacao.ValorMaximoEmReais,
                new Error(
                    "Cliente.LimiteCredito.ForaDoIntervalo",
                    "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99."),
                new Error("Cliente.LimiteCredito.CasasDecimais", "O limite de crédito tem no máximo 2 casas decimais.")),
            Verificacao.Valor(
                dados.DescontoFixo, 100m,
                new Error("Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00."),
                new Error("Cliente.DescontoFixo.CasasDecimais", "O desconto fixo tem no máximo 2 casas decimais.")),
            ValidarVendedorResponsavel(dados.VendedorResponsavelId, dados.VendedorResponsavelApto),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Cliente>.Failure(erros);
        }

        return Result<Cliente>.Success(new Cliente
        {
            LimiteCredito = dados.LimiteCredito,
            DescontoFixo = dados.DescontoFixo,
            CondicaoPagamentoId = dados.CondicaoPagamentoId,
            BloqueioAutomaticoAtraso = dados.BloqueioAutomaticoAtraso,
            VendedorResponsavelId = dados.VendedorResponsavelId,
        });
    }

    // Restauração (RN-27): o vínculo com um vendedor que não exerce mais o papel é desfeito.
    internal void DesfazerVinculoComVendedor() => VendedorResponsavelId = null;

    // Sem indicação, o resultado da verificação é ignorado (CA-94); com indicação, só o vendedor apto é aceito.
    private static Error? ValidarVendedorResponsavel(Guid? vendedorResponsavelId, bool apto) =>
        vendedorResponsavelId is not null && !apto
            ? new Error(
                "Cliente.VendedorResponsavel.Inapto",
                "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.")
            : null;
}
