using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Cliente (RN-16): relacionamento comercial de venda com a pessoa; entidade filha da Pessoa.</summary>
public sealed class Cliente : Papel
{
    private Cliente()
    {
    }

    /// <summary>Limite de crédito em reais.</summary>
    public decimal LimiteCredito { get; private set; }

    /// <summary>Desconto fixo em porcentagem.</summary>
    public decimal DescontoFixo { get; private set; }

    /// <summary>Condição de pagamento do módulo de Vendas; null significa livre, escolhida na venda.</summary>
    public Guid? CondicaoPagamentoId { get; private set; }

    public bool BloqueioAutomaticoAtraso { get; private set; }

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
                    "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.",
                    field: nameof(DadosCliente.LimiteCredito)),
                new Error(
                    "Cliente.LimiteCredito.CasasDecimais", "O limite de crédito tem no máximo 2 casas decimais.",
                    field: nameof(DadosCliente.LimiteCredito))),
            Verificacao.Valor(
                dados.DescontoFixo, 100m,
                new Error(
                    "Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00.",
                    field: nameof(DadosCliente.DescontoFixo)),
                new Error(
                    "Cliente.DescontoFixo.CasasDecimais", "O desconto fixo tem no máximo 2 casas decimais.",
                    field: nameof(DadosCliente.DescontoFixo))),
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

    /// <summary>Substitui os dados deste papel pelos de outro, já validado, mantendo o Id e a marca de retirado.</summary>
    /// <remarks>Manter o mesmo objeto preserva o rastreamento do EF Core (Etapa 04).</remarks>
    internal void CopiarDadosDe(Cliente origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        LimiteCredito = origem.LimiteCredito;
        DescontoFixo = origem.DescontoFixo;
        CondicaoPagamentoId = origem.CondicaoPagamentoId;
        BloqueioAutomaticoAtraso = origem.BloqueioAutomaticoAtraso;
        VendedorResponsavelId = origem.VendedorResponsavelId;
    }

    // Restauração (RN-27) e exclusão definitiva do vendedor (RN-28): o vínculo com um vendedor que não exerce mais o papel é desfeito.
    internal void DesfazerVinculoComVendedor() => VendedorResponsavelId = null;

    // Sem indicação, o resultado da verificação é ignorado (CA-94); com indicação, só o vendedor apto é aceito.
    private static Error? ValidarVendedorResponsavel(Guid? vendedorResponsavelId, bool apto) =>
        vendedorResponsavelId is not null && !apto
            ? new Error(
                "Cliente.VendedorResponsavel.Inapto",
                "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.",
                field: nameof(DadosCliente.VendedorResponsavelId))
            : null;
}
