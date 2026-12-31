using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Desempenho;

/// <summary>
/// Pessoas da base de referência do RNF-04, criadas pelo domínio, sem banco (D3 e D9 da atividade 6.10). A semente é fixa: chamadas
/// na mesma ordem geram os mesmos dados. Os Id são do domínio (Guid versão 7), na ordem do cadastro real (PENDÊNCIA-17).
/// </summary>
internal sealed class DadosDaBase
{
    public const int PessoasPorEmpresa = 100_000;

    /// <summary>Data atual das regras de datas do domínio, fixa para que a base não mude com o dia da geração.</summary>
    public static readonly DateOnly DataDaBase = new(2026, 12, 31);

    /// <summary>As 10 empresas do volume de referência, com Id fixos: a medição monta um token para cada uma.</summary>
    public static readonly IReadOnlyList<Guid> Empresas =
        [.. Enumerable.Range(1, 10).Select(numero => new Guid($"00000000-0000-0000-0000-{numero:D12}"))];

    private const int Semente = 20261231;

    // Sem nomes que contenham "silva" (como Silveira ou Silvana): a busca do CA-453 encontra só o sobrenome Silva (D3).
    private static readonly string[] _nomes =
        ["Ana", "Bruno", "Carla", "Daniel", "Eduarda", "Felipe", "Gabriela", "Heitor", "Isabela", "João",
         "Larissa", "Marcos", "Natália", "Otávio", "Paula", "Rafael", "Sofia", "Tiago", "Vitória", "Yuri"];

    private static readonly string[] _sobrenomes =
        ["Santos", "Oliveira", "Souza", "Rodrigues", "Ferreira", "Alves", "Pereira", "Lima", "Gomes", "Costa",
         "Ribeiro", "Martins", "Carvalho", "Almeida", "Lopes", "Araújo", "Fernandes", "Barbosa", "Rocha", "Dias"];

    private static readonly string[] _ramos = ["Comércio", "Distribuidora", "Indústria", "Serviços", "Transportes", "Atacado"];

    private static readonly string[] _ufs = ["SP", "RJ", "MG", "PR", "RS", "SC", "BA", "GO", "PE", "CE"];

    // A geração não tem valores repetidos (documento, e-mail e código saem do número da pessoa), e o vínculo com vendedor
    // responsável fica fora da base (D12).
    private static readonly VerificacoesDoCadastro _semValoresEmUso = new(false, false, false);

    private readonly Random _sorteio = new(Semente);

    /// <summary>A pessoa de número 1 a 100.000 da empresa de índice 0 a 9: excluída quando o número termina em 0 (10%, RNF-04).</summary>
    public Pessoa Criar(int empresa, int numero)
    {
        bool fisica = _sorteio.Next(10) < 7;
        string sobrenome = _sorteio.Next(10) == 0 ? "Silva" : Sortear(_sobrenomes);
        string ramo = Sortear(_ramos);
        int[] papeis = [0, 1, 2, 3, 4];
        _sorteio.Shuffle(papeis);
        HashSet<int> exercidos = [.. papeis.Take(_sorteio.Next(1, 4))];

        DadosCadastroPessoa dados = new()
        {
            Tipo = fisica ? TipoPessoa.Fisica : TipoPessoa.Juridica,
            Nome = fisica ? $"{Sortear(_nomes)} {Sortear(_sobrenomes)} {sobrenome}" : $"{sobrenome} {ramo} Ltda",
            NomeFantasia = fisica ? null : $"{ramo} {sobrenome}",
            Documento = fisica ? $"{numero:D11}" : $"{numero:D14}",
            Email = $"pessoa{numero}@empresa{empresa}.com.br",
            Celular = $"119{numero:D8}",
            DataNascimentoFundacao = DataDaBase.AddDays(-_sorteio.Next(18 * 365, 80 * 365)),
            Situacao = numero % 20 == 7 ? SituacaoPessoa.Bloqueada : SituacaoPessoa.Ativa,
            Cliente = exercidos.Contains(0) ? new DadosCliente { LimiteCredito = _sorteio.Next(0, 500) * 100m } : null,
            Fornecedor = exercidos.Contains(1)
                ? new DadosFornecedor { PrazoEntregaDias = _sorteio.Next(1, 60), FretePadrao = TipoFrete.Cif }
                : null,
            Vendedor = exercidos.Contains(2) ? new DadosVendedor { Codigo = $"V{numero}", Ativo = true } : null,
            Transportadora = exercidos.Contains(3)
                ? new DadosTransportadora { SiteRastreio = "https://rastreio.exemplo.com.br" }
                : null,
            Colaborador = exercidos.Contains(4) ? new DadosColaborador { Cargo = "Analista", Salario = 3000m } : null,
            Enderecos = [.. Enumerable.Range(0, _sorteio.Next(1, 4)).Select(indice => Endereco(principal: indice == 0))],
            Contatos = [.. Enumerable.Range(0, _sorteio.Next(1, 4)).Select(_ => Contato())],
        };

        Pessoa pessoa = Validar(Pessoa.Cadastrar(dados, DataDaBase, _semValoresEmUso)).Value;
        if (numero % 10 == 0)
        {
            _ = Validar(pessoa.Excluir(possuiClientesVinculados: false));
        }

        return pessoa;
    }

    private DadosEndereco Endereco(bool principal) => new()
    {
        NomeLocal = principal ? "Sede" : "Entrega",
        Cep = $"{_sorteio.Next(1_000_000, 100_000_000):D8}",
        Logradouro = $"Rua {Sortear(_sobrenomes)}",
        Numero = $"{_sorteio.Next(1, 3000)}",
        Bairro = "Centro",
        Cidade = $"Cidade {_sorteio.Next(1, 500)}",
        Uf = Sortear(_ufs),
        CodigoIbge = $"{_sorteio.Next(1_000_000, 10_000_000)}",
        Principal = principal,
    };

    private DadosContato Contato() => new()
    {
        Nome = $"{Sortear(_nomes)} {Sortear(_sobrenomes)}",
        Departamento = "Compras",
        Celular = $"11{_sorteio.Next(900_000_000, 1_000_000_000)}",
    };

    private string Sortear(string[] valores) => valores[_sorteio.Next(valores.Length)];

    // Um dado recusado pelo domínio é erro do gerador: para a geração com as mensagens, em vez de gravar uma base diferente.
    private static T Validar<T>(T resultado)
        where T : Result =>
        resultado.IsSuccess
            ? resultado
            : throw new InvalidOperationException(
                "Dado da base recusado pelo domínio: " + string.Join("; ", resultado.Errors.Select(erro => erro.Message)));
}
