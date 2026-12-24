using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Pessoa física ou jurídica com a qual a empresa se relaciona; raiz do agregado.</summary>
public sealed class Pessoa : Entity
{
    private const string Isento = "ISENTO";
    private static readonly DateOnly _dataMinima = new DateOnly(1800, 1, 1);

    private static readonly Error _enderecoNaoEncontrado =
        new Error("Endereco.NaoEncontrado", "O endereço não foi encontrado.");

    private static readonly Error _contatoNaoEncontrado =
        new Error("Contato.NaoEncontrado", "O contato não foi encontrado.");

    private static readonly Error _pessoaExcluida =
        new Error("Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.");

    private static readonly Error _vendedorComClientesVinculados = new Error(
        "Vendedor.ClientesVinculados",
        "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.");

    private readonly List<Endereco> _enderecos = new List<Endereco>();

    private readonly List<Contato> _contatos = new List<Contato>();

    private Pessoa(TipoPessoa tipo, string nome, string email)
    {
        Tipo = tipo;
        Nome = nome;
        Email = email;
    }

    public TipoPessoa Tipo { get; private set; }

    /// <summary>Nome (pessoa física) ou razão social (pessoa jurídica), normalizado.</summary>
    public string Nome { get; private set; }

    /// <summary>Nome fantasia (pessoa jurídica) ou apelido (pessoa física).</summary>
    public string? NomeFantasia { get; private set; }

    /// <summary>RG (pessoa física) ou inscrição estadual (pessoa jurídica); "ISENTO" quando há isenção.</summary>
    public string? RgInscricaoEstadual { get; private set; }

    public bool IsentoInscricaoEstadual { get; private set; }

    /// <summary>Data de nascimento (pessoa física) ou de fundação (pessoa jurídica).</summary>
    public DateOnly? DataNascimentoFundacao { get; private set; }

    /// <summary>E-mail normalizado, guardado como informado (sem mudar maiúsculas e minúsculas).</summary>
    public string Email { get; private set; }

    /// <summary>Celular sem a máscara (parênteses, hífen, pontos e espaços).</summary>
    public string? Celular { get; private set; }

    /// <summary>Telefone sem a máscara (parênteses, hífen, pontos e espaços).</summary>
    public string? Telefone { get; private set; }

    /// <summary>Texto livre, guardado como digitado (sem normalização).</summary>
    public string? Observacoes { get; private set; }

    public string? Responsavel { get; private set; }

    public IndicadorContribuinte IndicadorContribuinte { get; private set; }

    /// <summary>Verdadeiro para consumidor final; falso para revenda.</summary>
    public bool ConsumidorFinal { get; private set; }

    public string? InscricaoMunicipal { get; private set; }

    public string? InscricaoSuframa { get; private set; }

    /// <summary>E-mail para o XML da nota fiscal, normalizado.</summary>
    public string? EmailNotaFiscal { get; private set; }

    public string? IdEstrangeiro { get; private set; }

    /// <summary>CPF (pessoa física) ou CNPJ (pessoa jurídica).</summary>
    public Documento? Documento { get; private set; }

    /// <summary>Situação da pessoa (RN-25); independente da situação do vendedor.</summary>
    public SituacaoPessoa Situacao { get; private set; }

    /// <summary>Exclusão lógica (RN-26): os dados continuam guardados e a pessoa pode ser restaurada (RN-27).</summary>
    public bool Excluida { get; private set; }

    /// <summary>Papel Cliente; null quando a pessoa não é cliente.</summary>
    public Cliente? Cliente { get; private set; }

    /// <summary>Papel Fornecedor; null quando a pessoa não é fornecedora.</summary>
    public Fornecedor? Fornecedor { get; private set; }

    /// <summary>Papel Vendedor; null quando a pessoa não é vendedora.</summary>
    public Vendedor? Vendedor { get; private set; }

    /// <summary>Papel Transportadora; null quando a pessoa não é transportadora.</summary>
    public Transportadora? Transportadora { get; private set; }

    /// <summary>Papel Colaborador; null quando a pessoa não é colaboradora.</summary>
    public Colaborador? Colaborador { get; private set; }

    /// <summary>Endereços da pessoa, na ordem de inclusão; com endereços, exatamente um é o principal (INV-03).</summary>
    public IReadOnlyList<Endereco> Enderecos
    {
        get
        {
            return _enderecos;
        }
    }

    /// <summary>Contatos da pessoa, na ordem de inclusão; não há contato principal (RN-23).</summary>
    public IReadOnlyList<Contato> Contatos
    {
        get
        {
            return _contatos;
        }
    }

    /// <summary>Cadastra uma pessoa: normaliza e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília (RN-06), calculada por quem chama.</param>
    public static Result<Pessoa> Cadastrar(DadosCadastroPessoa dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Result<Pessoa> comuns = CriarComDadosComuns(ParaDadosComuns(dados), dataAtual);
        Result<Cliente>? cliente = dados.Cliente is null ? null : Cliente.Criar(dados.Cliente);
        Result<Fornecedor>? fornecedor = dados.Fornecedor is null ? null : Fornecedor.Criar(dados.Fornecedor);
        Result<Vendedor>? vendedor = dados.Vendedor is null ? null : Vendedor.Criar(dados.Vendedor, dataAtual);
        Result<Transportadora>? transportadora =
            dados.Transportadora is null ? null : Transportadora.Criar(dados.Transportadora);
        Result<Colaborador>? colaborador =
            dados.Colaborador is null ? null : Colaborador.Criar(dados.Colaborador, dataAtual);

        // Os erros dos papéis e depois os dos endereços e os dos contatos vêm após os dados comuns e o documento, na ordem dos requisitos (seções 5.3 e 5.4).
        var erros = new List<Error>(comuns.Errors);
        AdicionarErrosDe(erros, cliente);
        AdicionarErrosDe(erros, fornecedor);
        AdicionarErrosDe(erros, vendedor);
        AdicionarErrosDe(erros, transportadora);
        AdicionarErrosDe(erros, colaborador);

        var enderecos = new List<Result<Endereco>>();
        if (dados.Enderecos != null)
        {
            foreach (DadosEndereco dadosEndereco in dados.Enderecos)
            {
                Result<Endereco> endereco = Endereco.Criar(dadosEndereco);
                enderecos.Add(endereco);
                erros.AddRange(endereco.Errors);
            }
        }

        var contatos = new List<Result<Contato>>();
        if (dados.Contatos != null)
        {
            foreach (DadosContato dadosContato in dados.Contatos)
            {
                Result<Contato> contato = Contato.Criar(dadosContato);
                contatos.Add(contato);
                erros.AddRange(contato.Errors);
            }
        }

        if (erros.Count > 0)
        {
            return Result<Pessoa>.Failure(erros);
        }

        Pessoa pessoa = comuns.Value;
        pessoa.Cliente = cliente != null ? cliente.Value : null;
        pessoa.Fornecedor = fornecedor != null ? fornecedor.Value : null;
        pessoa.Vendedor = vendedor != null ? vendedor.Value : null;
        pessoa.Transportadora = transportadora != null ? transportadora.Value : null;
        pessoa.Colaborador = colaborador != null ? colaborador.Value : null;

        // Cada endereço criado está na mesma posição dos dados enviados; a marca de principal vem dos dados.
        for (int posicao = 0; posicao < enderecos.Count; posicao++)
        {
            pessoa.AdicionarEndereco(enderecos[posicao].Value, dados.Enderecos![posicao].Principal);
        }

        foreach (Result<Contato> contato in contatos)
        {
            pessoa._contatos.Add(contato.Value);
        }

        return Result<Pessoa>.Success(pessoa);
    }

    /// <summary>Normaliza e valida os dados comuns, com o primeiro erro de cada campo na ordem dos requisitos; o cadastro e a alteração usam a mesma validação (RN-24).</summary>
    private static Result<Pessoa> CriarComDadosComuns(DadosComunsPessoa dados, DateOnly dataAtual)
    {
        string? nome = Normalizacao.Normalizar(dados.Nome);
        string? nomeFantasia = Normalizacao.Normalizar(dados.NomeFantasia);
        string? rgInscricaoEstadual = dados.IsentoInscricaoEstadual
            ? Isento
            : Normalizacao.Normalizar(dados.RgInscricaoEstadual);
        string? email = Normalizacao.Normalizar(dados.Email);
        string? celular = Normalizacao.Normalizar(dados.Celular);
        string? telefone = Normalizacao.Normalizar(dados.Telefone);
        string? responsavel = Normalizacao.Normalizar(dados.Responsavel);
        string? inscricaoMunicipal = Normalizacao.Normalizar(dados.InscricaoMunicipal);
        string? inscricaoSuframa = Normalizacao.Normalizar(dados.InscricaoSuframa);
        string? emailNotaFiscal = Normalizacao.Normalizar(dados.EmailNotaFiscal);
        string? idEstrangeiro = Normalizacao.Normalizar(dados.IdEstrangeiro);

        Documento? documento = null;
        Error? erroDocumento = null;
        Result<Documento>? resultadoDocumento = CriarDocumento(dados.Tipo, dados.Documento);
        if (resultadoDocumento != null)
        {
            if (resultadoDocumento.IsSuccess)
            {
                documento = resultadoDocumento.Value;
            }
            else
            {
                erroDocumento = resultadoDocumento.Errors[0];
            }
        }

        // Não informado (null) vale o padrão, consumidor final.
        bool consumidorFinal = dados.ConsumidorFinal != null ? dados.ConsumidorFinal.Value : true;

        Error?[] verificacoes =
        [
            ValidarTipo(dados.Tipo),
            ValidarNome(nome),
            Verificacao.TamanhoMaximo(
                nomeFantasia, 150,
                "Pessoa.NomeFantasia.TamanhoMaximo", "O nome fantasia ou apelido tem no máximo 150 caracteres."),
            dados.IsentoInscricaoEstadual
                ? null
                : Verificacao.TamanhoMaximo(
                    rgInscricaoEstadual, 25,
                    "Pessoa.RgInscricaoEstadual.TamanhoMaximo", "O RG ou inscrição estadual tem no máximo 25 caracteres."),
            ValidarDataNascimentoFundacao(dados.DataNascimentoFundacao, dataAtual),
            ValidarEmail(email),
            Verificacao.TamanhoMaximo(
                celular, 15,
                "Pessoa.Celular.TamanhoMaximo", "O celular tem no máximo 15 caracteres."),
            Verificacao.TamanhoMaximo(
                telefone, 20,
                "Pessoa.Telefone.TamanhoMaximo", "O telefone tem no máximo 20 caracteres."),
            Verificacao.TamanhoMaximo(
                dados.Observacoes, 2000,
                "Pessoa.Observacoes.TamanhoMaximo", "As observações têm no máximo 2.000 caracteres."),
            Verificacao.TamanhoMaximo(
                responsavel, 80,
                "Pessoa.Responsavel.TamanhoMaximo", "O responsável tem no máximo 80 caracteres."),
            ValidarIndicadorContribuinte(dados.IndicadorContribuinte),
            Verificacao.TamanhoMaximo(
                inscricaoMunicipal, 30,
                "Pessoa.InscricaoMunicipal.TamanhoMaximo", "A inscrição municipal tem no máximo 30 caracteres."),
            Verificacao.TamanhoMaximo(
                inscricaoSuframa, 20,
                "Pessoa.InscricaoSuframa.TamanhoMaximo", "A inscrição SUFRAMA tem no máximo 20 caracteres."),
            ValidarEmailNotaFiscal(emailNotaFiscal),
            Verificacao.TamanhoMaximo(
                idEstrangeiro, 20,
                "Pessoa.IdEstrangeiro.TamanhoMaximo", "O ID estrangeiro tem no máximo 20 caracteres."),
            erroDocumento,
            ValidarSituacao(dados.Situacao),
        ];

        Error[] erros = verificacoes.OfType<Error>().ToArray();
        if (erros.Length > 0)
        {
            return Result<Pessoa>.Failure(erros);
        }

        return Result<Pessoa>.Success(new Pessoa(dados.Tipo, nome!, email!)
        {
            NomeFantasia = nomeFantasia,
            RgInscricaoEstadual = rgInscricaoEstadual,
            IsentoInscricaoEstadual = dados.IsentoInscricaoEstadual,
            DataNascimentoFundacao = dados.DataNascimentoFundacao,
            Celular = Normalizacao.TirarMascaraTelefone(celular),
            Telefone = Normalizacao.TirarMascaraTelefone(telefone),
            Observacoes = dados.Observacoes,
            Responsavel = responsavel,
            IndicadorContribuinte = dados.IndicadorContribuinte == 0
                ? IndicadorContribuinte.NaoContribuinte
                : dados.IndicadorContribuinte,
            ConsumidorFinal = consumidorFinal,
            InscricaoMunicipal = inscricaoMunicipal,
            InscricaoSuframa = inscricaoSuframa,
            EmailNotaFiscal = emailNotaFiscal,
            IdEstrangeiro = idEstrangeiro,
            Documento = documento,
            Situacao = dados.Situacao == 0 ? SituacaoPessoa.Ativa : dados.Situacao,
        });
    }

    private static DadosComunsPessoa ParaDadosComuns(DadosCadastroPessoa dados)
    {
        return new DadosComunsPessoa
        {
            Tipo = dados.Tipo,
            Nome = dados.Nome,
            NomeFantasia = dados.NomeFantasia,
            RgInscricaoEstadual = dados.RgInscricaoEstadual,
            IsentoInscricaoEstadual = dados.IsentoInscricaoEstadual,
            DataNascimentoFundacao = dados.DataNascimentoFundacao,
            Email = dados.Email,
            Celular = dados.Celular,
            Telefone = dados.Telefone,
            Observacoes = dados.Observacoes,
            Responsavel = dados.Responsavel,
            IndicadorContribuinte = dados.IndicadorContribuinte,
            ConsumidorFinal = dados.ConsumidorFinal,
            InscricaoMunicipal = dados.InscricaoMunicipal,
            InscricaoSuframa = dados.InscricaoSuframa,
            EmailNotaFiscal = dados.EmailNotaFiscal,
            IdEstrangeiro = dados.IdEstrangeiro,
            Documento = dados.Documento,
            Situacao = dados.Situacao,
        };
    }

    /// <summary>Altera os dados comuns com as mesmas regras do cadastro (RN-24) e substitui os dados; papéis, endereços e contatos são preservados; uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília (RN-06), calculada por quem chama.</param>
    public Result Alterar(DadosComunsPessoa dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        Result<Pessoa> novosDados = CriarComDadosComuns(dados, dataAtual);
        if (novosDados.IsFailure)
        {
            return Result.Failure(novosDados.Errors);
        }

        CopiarDadosComunsDe(novosDados.Value);
        return Result.Success();
    }

    /// <summary>Exclui a pessoa logicamente (RN-26), preservando todos os dados; recusada para a pessoa já excluída e para o vendedor com clientes vinculados (RN-16).</summary>
    /// <param name="possuiClientesVinculados">Resultado da verificação feita pela Application: há cliente não excluído, com o papel Cliente exercido, que tem a pessoa como vendedor responsável, sem contar a própria pessoa.</param>
    public Result Excluir(bool possuiClientesVinculados)
    {
        if (Excluida)
        {
            return Result.Failure(new Error("Pessoa.Exclusao.JaExcluida", "A pessoa já está excluída."));
        }

        if (possuiClientesVinculados)
        {
            return Result.Failure(_vendedorComClientesVinculados);
        }

        Excluida = true;
        return Result.Success();
    }

    /// <summary>Verifica se a pessoa pode ser excluída definitivamente (RN-28): só a pessoa excluída; a remoção é feita pelo repositório.</summary>
    public Result VerificarExclusaoDefinitiva()
    {
        return Excluida
            ? Result.Success()
            : Result.Failure(new Error("Pessoa.ExclusaoDefinitiva.NaoExcluida", "A pessoa precisa ser excluída antes."));
    }

    /// <summary>Restaura a pessoa excluída (RN-27) como estava; com o papel Cliente, desfaz o vínculo com o vendedor responsável que não exerce mais o papel.</summary>
    /// <param name="vendedorResponsavelExercePapel">Resultado da verificação feita pela Application: o vendedor responsável guardado exerce o papel Vendedor e não está excluído, mesmo inativo ou com a pessoa bloqueada.</param>
    public Result Restaurar(bool vendedorResponsavelExercePapel)
    {
        if (!Excluida)
        {
            return Result.Failure(new Error("Pessoa.Restauracao.NaoExcluida", "A pessoa não está excluída."));
        }

        if (Cliente != null && !Cliente.Retirado && Cliente.VendedorResponsavelId != null && !vendedorResponsavelExercePapel)
        {
            Cliente.DesfazerVinculoComVendedor();
        }

        Excluida = false;
        return Result.Success();
    }

    /// <summary>Inclui o papel Cliente (RN-16) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    public Result IncluirCliente(DadosCliente dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarInclusaoDePapel(Cliente, JaExercido("Cliente", "cliente"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Cliente> novo = Cliente.Criar(dados);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        if (Cliente == null)
        {
            Cliente = novo.Value;
        }
        else
        {
            Cliente.CopiarDadosDe(novo.Value);
            Cliente.Reincluir();
        }

        return Result.Success();
    }

    /// <summary>Altera os dados do papel Cliente exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    public Result AlterarCliente(DadosCliente dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarPapelExercido(Cliente, NaoExercido("Cliente", "cliente"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Cliente> novo = Cliente.Criar(dados);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        Cliente!.CopiarDadosDe(novo.Value);
        return Result.Success();
    }

    /// <summary>Retira o papel Cliente (RN-29): a pessoa deixa de ser cliente e os dados do papel ficam guardados.</summary>
    public Result RetirarCliente()
    {
        return RetirarPapel(Cliente, NaoExercido("Cliente", "cliente"));
    }

    /// <summary>Inclui o papel Fornecedor (RN-17) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    public Result IncluirFornecedor(DadosFornecedor dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarInclusaoDePapel(Fornecedor, JaExercido("Fornecedor", "fornecedora"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Fornecedor> novo = Fornecedor.Criar(dados);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        if (Fornecedor == null)
        {
            Fornecedor = novo.Value;
        }
        else
        {
            Fornecedor.CopiarDadosDe(novo.Value);
            Fornecedor.Reincluir();
        }

        return Result.Success();
    }

    /// <summary>Altera os dados do papel Fornecedor exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    public Result AlterarFornecedor(DadosFornecedor dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarPapelExercido(Fornecedor, NaoExercido("Fornecedor", "fornecedora"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Fornecedor> novo = Fornecedor.Criar(dados);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        Fornecedor!.CopiarDadosDe(novo.Value);
        return Result.Success();
    }

    /// <summary>Retira o papel Fornecedor (RN-29): a pessoa deixa de ser fornecedora e os dados do papel ficam guardados.</summary>
    public Result RetirarFornecedor()
    {
        return RetirarPapel(Fornecedor, NaoExercido("Fornecedor", "fornecedora"));
    }

    /// <summary>Inclui o papel Transportadora (RN-19) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    public Result IncluirTransportadora(DadosTransportadora dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarInclusaoDePapel(Transportadora, JaExercido("Transportadora", "transportadora"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Transportadora> novo = Transportadora.Criar(dados);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        if (Transportadora == null)
        {
            Transportadora = novo.Value;
        }
        else
        {
            Transportadora.CopiarDadosDe(novo.Value);
            Transportadora.Reincluir();
        }

        return Result.Success();
    }

    /// <summary>Altera os dados do papel Transportadora exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    public Result AlterarTransportadora(DadosTransportadora dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarPapelExercido(Transportadora, NaoExercido("Transportadora", "transportadora"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Transportadora> novo = Transportadora.Criar(dados);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        Transportadora!.CopiarDadosDe(novo.Value);
        return Result.Success();
    }

    /// <summary>Retira o papel Transportadora (RN-29): a pessoa deixa de ser transportadora e os dados do papel ficam guardados.</summary>
    public Result RetirarTransportadora()
    {
        return RetirarPapel(Transportadora, NaoExercido("Transportadora", "transportadora"));
    }

    /// <summary>Inclui o papel Colaborador (RN-20) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    public Result IncluirColaborador(DadosColaborador dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarInclusaoDePapel(Colaborador, JaExercido("Colaborador", "colaboradora"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Colaborador> novo = Colaborador.Criar(dados, dataAtual);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        if (Colaborador == null)
        {
            Colaborador = novo.Value;
        }
        else
        {
            Colaborador.CopiarDadosDe(novo.Value);
            Colaborador.Reincluir();
        }

        return Result.Success();
    }

    /// <summary>Altera os dados do papel Colaborador exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    public Result AlterarColaborador(DadosColaborador dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Error? recusa = VerificarPapelExercido(Colaborador, NaoExercido("Colaborador", "colaboradora"));
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        Result<Colaborador> novo = Colaborador.Criar(dados, dataAtual);
        if (novo.IsFailure)
        {
            return Result.Failure(novo.Errors);
        }

        Colaborador!.CopiarDadosDe(novo.Value);
        return Result.Success();
    }

    /// <summary>Retira o papel Colaborador (RN-29): a pessoa deixa de ser colaboradora e os dados do papel ficam guardados.</summary>
    public Result RetirarColaborador()
    {
        return RetirarPapel(Colaborador, NaoExercido("Colaborador", "colaboradora"));
    }

    /// <summary>Inclui um endereço: valida os dados e aplica a marca de principal (RN-22); uma recusa não altera a pessoa.</summary>
    public Result<Endereco> IncluirEndereco(DadosEndereco dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        if (Excluida)
        {
            return Result<Endereco>.Failure(_pessoaExcluida);
        }

        Result<Endereco> endereco = Endereco.Criar(dados);
        if (endereco.IsSuccess)
        {
            AdicionarEndereco(endereco.Value, dados.Principal);
        }

        return endereco;
    }

    /// <summary>Altera um endereço: substitui os dados e aplica a marca de principal (RN-22 · INV-03); uma recusa não altera a pessoa.</summary>
    public Result AlterarEndereco(Guid enderecoId, DadosEndereco dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        Endereco? endereco = BuscarEndereco(enderecoId);
        if (endereco is null)
        {
            return Result.Failure(_enderecoNaoEncontrado);
        }

        // Os erros dos dados vêm antes do erro da marca de principal.
        Result<Endereco> novosDados = Endereco.Criar(dados);
        Error? erroDaMarca = ValidarRetiradaDaMarca(endereco, dados.Principal);
        var erros = new List<Error>(novosDados.Errors);
        if (erroDaMarca != null)
        {
            erros.Add(erroDaMarca);
        }

        if (erros.Count > 0)
        {
            return Result.Failure(erros);
        }

        endereco.CopiarDadosDe(novosDados.Value);
        if (dados.Principal)
        {
            MarcarComoPrincipal(endereco);
        }

        return Result.Success();
    }

    /// <summary>Remove um endereço: o principal só sai quando é o único (RN-22 · INV-03); uma recusa não altera a pessoa.</summary>
    public Result RemoverEndereco(Guid enderecoId)
    {
        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        Endereco? endereco = BuscarEndereco(enderecoId);
        if (endereco is null)
        {
            return Result.Failure(_enderecoNaoEncontrado);
        }

        if (endereco.Principal && _enderecos.Count > 1)
        {
            return Result.Failure(new Error(
                "Endereco.Remocao.Principal", "Defina outro endereço como principal antes de remover este."));
        }

        _enderecos.Remove(endereco);
        return Result.Success();
    }

    /// <summary>Inclui um contato no fim da lista (RN-23); uma recusa não altera a pessoa.</summary>
    public Result<Contato> IncluirContato(DadosContato dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        if (Excluida)
        {
            return Result<Contato>.Failure(_pessoaExcluida);
        }

        Result<Contato> contato = Contato.Criar(dados);
        if (contato.IsSuccess)
        {
            _contatos.Add(contato.Value);
        }

        return contato;
    }

    /// <summary>Altera um contato: substitui os dados sem afetar os demais contatos nem a pessoa (RN-23); uma recusa não altera a pessoa.</summary>
    public Result AlterarContato(Guid contatoId, DadosContato dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        Contato? contato = BuscarContato(contatoId);
        if (contato is null)
        {
            return Result.Failure(_contatoNaoEncontrado);
        }

        Result<Contato> novosDados = Contato.Criar(dados);
        if (novosDados.IsFailure)
        {
            return Result.Failure(novosDados.Errors);
        }

        contato.CopiarDadosDe(novosDados.Value);
        return Result.Success();
    }

    /// <summary>Remove um contato sem afetar os demais nem a pessoa (RN-23); uma recusa não altera a pessoa.</summary>
    public Result RemoverContato(Guid contatoId)
    {
        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        Contato? contato = BuscarContato(contatoId);
        if (contato is null)
        {
            return Result.Failure(_contatoNaoEncontrado);
        }

        _contatos.Remove(contato);
        return Result.Success();
    }

    // Inclusão (RN-22 · INV-03): o primeiro endereço é o principal; um endereço marcado troca o principal; os demais entram como secundários.
    private void AdicionarEndereco(Endereco endereco, bool marcadoComoPrincipal)
    {
        _enderecos.Add(endereco);
        if (_enderecos.Count == 1 || marcadoComoPrincipal)
        {
            MarcarComoPrincipal(endereco);
        }
    }

    // Troca (RN-22 · INV-03): marcar um endereço como principal desmarca os demais na mesma operação.
    private void MarcarComoPrincipal(Endereco endereco)
    {
        foreach (Endereco existente in _enderecos)
        {
            existente.Principal = false;
        }

        endereco.Principal = true;
    }

    // Alteração (RN-24): os dados comuns já validados numa instância temporária são copiados, mantendo o Id, os papéis, os endereços e os contatos.
    private void CopiarDadosComunsDe(Pessoa origem)
    {
        Tipo = origem.Tipo;
        Nome = origem.Nome;
        NomeFantasia = origem.NomeFantasia;
        RgInscricaoEstadual = origem.RgInscricaoEstadual;
        IsentoInscricaoEstadual = origem.IsentoInscricaoEstadual;
        DataNascimentoFundacao = origem.DataNascimentoFundacao;
        Email = origem.Email;
        Celular = origem.Celular;
        Telefone = origem.Telefone;
        Observacoes = origem.Observacoes;
        Responsavel = origem.Responsavel;
        IndicadorContribuinte = origem.IndicadorContribuinte;
        ConsumidorFinal = origem.ConsumidorFinal;
        InscricaoMunicipal = origem.InscricaoMunicipal;
        InscricaoSuframa = origem.InscricaoSuframa;
        EmailNotaFiscal = origem.EmailNotaFiscal;
        IdEstrangeiro = origem.IdEstrangeiro;
        Documento = origem.Documento;
        Situacao = origem.Situacao;
    }

    // Inclusão ou reinclusão (RN-29): recusada para a pessoa excluída e para o papel já exercido; o papel retirado pode ser reincluído.
    private Error? VerificarInclusaoDePapel(Papel? guardado, Error jaExercido)
    {
        if (Excluida)
        {
            return _pessoaExcluida;
        }

        if (guardado != null && !guardado.Retirado)
        {
            return jaExercido;
        }

        return null;
    }

    // Alteração e retirada: recusadas para a pessoa excluída e para o papel que a pessoa não exerce (nunca teve ou retirado).
    private Error? VerificarPapelExercido(Papel? guardado, Error naoExercido)
    {
        if (Excluida)
        {
            return _pessoaExcluida;
        }

        if (guardado == null || guardado.Retirado)
        {
            return naoExercido;
        }

        return null;
    }

    // Retirada (RN-29): o papel exercido passa a retirado e os dados continuam guardados.
    private Result RetirarPapel(Papel? guardado, Error naoExercido)
    {
        Error? recusa = VerificarPapelExercido(guardado, naoExercido);
        if (recusa != null)
        {
            return Result.Failure(recusa);
        }

        guardado!.Retirar();
        return Result.Success();
    }

    private Endereco? BuscarEndereco(Guid enderecoId)
    {
        foreach (Endereco endereco in _enderecos)
        {
            if (endereco.Id == enderecoId)
            {
                return endereco;
            }
        }

        return null;
    }

    private Contato? BuscarContato(Guid contatoId)
    {
        foreach (Contato contato in _contatos)
        {
            if (contato.Id == contatoId)
            {
                return contato;
            }
        }

        return null;
    }

    // Papel não informado (null) não tem erros.
    private static void AdicionarErrosDe(List<Error> erros, Result? resultado)
    {
        if (resultado != null)
        {
            erros.AddRange(resultado.Errors);
        }
    }

    // Desmarcar (RN-22 · INV-03): o principal só deixa de ser principal quando outro é marcado no seu lugar.
    private Error? ValidarRetiradaDaMarca(Endereco endereco, bool marcadoComoPrincipal)
    {
        return !endereco.Principal || marcadoComoPrincipal
            ? null
            : _enderecos.Count == 1
                ? new Error("Endereco.Principal.Obrigatorio", "A pessoa com endereços precisa ter um endereço principal.")
                : new Error(
                    "Endereco.Principal.DefinirOutro",
                    "Para retirar a marca de principal, defina outro endereço como principal.");
    }

    private static Error JaExercido(string papel, string descricao)
    {
        return new Error($"{papel}.JaExercido", $"A pessoa já é {descricao}.");
    }

    private static Error NaoExercido(string papel, string descricao)
    {
        return new Error($"{papel}.NaoExercido", $"A pessoa não é {descricao}.");
    }

    private static Error? ValidarTipo(TipoPessoa tipo)
    {
        if (tipo == 0)
        {
            return new Error("Pessoa.Tipo.Obrigatorio", "O tipo de pessoa é obrigatório.");
        }

        if (!Enum.IsDefined(tipo))
        {
            return new Error("Pessoa.Tipo.Invalido", "O tipo de pessoa é inválido.");
        }

        return null;
    }

    private static Error? ValidarNome(string? nome)
    {
        if (nome is null)
        {
            return new Error("Pessoa.Nome.Obrigatorio", "O nome ou razão social é obrigatório.");
        }

        if (nome.Length < 3)
        {
            return new Error("Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.");
        }

        if (nome.Length > 150)
        {
            return new Error("Pessoa.Nome.TamanhoMaximo", "O nome ou razão social tem no máximo 150 caracteres.");
        }

        return null;
    }

    // Opcional: não informada (null) é aceita.
    private static Error? ValidarDataNascimentoFundacao(DateOnly? data, DateOnly dataAtual)
    {
        if (data is null)
        {
            return null;
        }

        return data < _dataMinima || data > dataAtual
            ? new Error(
                "Pessoa.DataNascimentoFundacao.ForaDoIntervalo",
                "A data de nascimento ou fundação deve estar entre 01/01/1800 e a data atual.")
            : null;
    }

    private static Error? ValidarEmail(string? email)
    {
        if (email is null)
        {
            return new Error("Pessoa.Email.Obrigatorio", "O e-mail é obrigatório.");
        }

        if (email.Length > 80)
        {
            return new Error("Pessoa.Email.TamanhoMaximo", "O e-mail tem no máximo 80 caracteres.");
        }

        if (!FormatoEmail.EhValido(email))
        {
            return new Error("Pessoa.Email.FormatoInvalido", "O e-mail não está num formato válido.");
        }

        return null;
    }

    // Não informado (0) não é erro: vale o padrão, não contribuinte (RN-10).
    private static Error? ValidarIndicadorContribuinte(IndicadorContribuinte indicador)
    {
        return indicador != 0 && !Enum.IsDefined(indicador)
            ? new Error("Pessoa.IndicadorContribuinte.Invalido", "O indicador de contribuinte é inválido.")
            : null;
    }

    // Opcional: não informado (null) é aceito; o formato só é conferido dentro do tamanho.
    private static Error? ValidarEmailNotaFiscal(string? email)
    {
        if (email is null)
        {
            return null;
        }

        if (email.Length > 100)
        {
            return new Error(
                "Pessoa.EmailNotaFiscal.TamanhoMaximo", "O e-mail para o XML da nota fiscal tem no máximo 100 caracteres.");
        }

        if (!FormatoEmail.EhValido(email))
        {
            return new Error(
                "Pessoa.EmailNotaFiscal.FormatoInvalido", "O e-mail para o XML da nota fiscal não está num formato válido.");
        }

        return null;
    }

    // Não informada (0) não é erro: vale o padrão, ativa (RN-25).
    private static Error? ValidarSituacao(SituacaoPessoa situacao)
    {
        return situacao != 0 && !Enum.IsDefined(situacao)
            ? new Error("Pessoa.Situacao.Invalida", "A situação é inválida.")
            : null;
    }

    // Sem tipo válido não se sabe se o documento é CPF ou CNPJ: só o erro do tipo é informado. Devolve null quando o documento não foi informado ou o tipo é inválido.
    private static Result<Documento>? CriarDocumento(TipoPessoa tipo, string? texto)
    {
        if (!Enum.IsDefined(tipo) || Documento.EstaVazio(texto))
        {
            return null;
        }

        return tipo == TipoPessoa.Fisica
            ? Documento.CriarCpf(texto!)
            : Documento.CriarCnpj(texto!);
    }
}
