using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Fornecedor (RN-17): como a empresa compra da pessoa; entidade filha da Pessoa.</summary>
public sealed class Fornecedor : Entity
{
    private Fornecedor()
    {
    }

    public int PrazoEntregaDias { get; private init; }

    /// <summary>Pedido mínimo em reais.</summary>
    public decimal PedidoMinimo { get; private init; }

    public TipoFrete FretePadrao { get; private init; }

    /// <summary>Chave PIX sem os espaços das pontas.</summary>
    public string? ChavePix { get; private init; }

    /// <summary>Cria o papel: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    internal static Result<Fornecedor> Criar(DadosFornecedor dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? chavePix = Normalizacao.TirarEspacosDasPontas(dados.ChavePix);

        Error?[] verificacoes =
        [
            ValidarPrazoEntrega(dados.PrazoEntregaDias),
            Verificacao.Valor(
                dados.PedidoMinimo, Verificacao.ValorMaximoEmReais,
                new Error(
                    "Fornecedor.PedidoMinimo.ForaDoIntervalo",
                    "O pedido mínimo deve estar entre 0,00 e 9.999.999.999.999,99."),
                new Error("Fornecedor.PedidoMinimo.CasasDecimais", "O pedido mínimo tem no máximo 2 casas decimais.")),
            ValidarFretePadrao(dados.FretePadrao),
            Verificacao.TamanhoMaximo(
                chavePix, 150,
                "Fornecedor.ChavePix.TamanhoMaximo", "A chave PIX tem no máximo 150 caracteres."),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Fornecedor>.Failure(erros);
        }

        return Result<Fornecedor>.Success(new Fornecedor
        {
            PrazoEntregaDias = dados.PrazoEntregaDias,
            PedidoMinimo = dados.PedidoMinimo,
            FretePadrao = dados.FretePadrao == 0 ? TipoFrete.Nenhum : dados.FretePadrao,
            ChavePix = chavePix,
        });
    }

    // O máximo (2.147.483.647) é o limite do int: um valor maior não chega ao domínio (CA-102, Etapa 06).
    private static Error? ValidarPrazoEntrega(int prazo) =>
        prazo < 0
            ? new Error("Fornecedor.PrazoEntrega.ForaDoIntervalo", "O prazo de entrega deve estar entre 0 e 2.147.483.647 dias.")
            : null;

    // Não informado (0) não é erro: vale o padrão, nenhum (RN-17).
    private static Error? ValidarFretePadrao(TipoFrete frete) =>
        frete != 0 && !Enum.IsDefined(frete)
            ? new Error("Fornecedor.FretePadrao.Invalido", "O frete padrão é inválido.")
            : null;
}
