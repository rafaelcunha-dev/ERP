using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Pessoa física ou jurídica com a qual a empresa se relaciona; raiz do agregado.</summary>
public sealed class Pessoa : Entity, ITenantOwned, ISoftDeletable
{
    private const string Isento = "ISENTO";
    private static readonly DateOnly _dataMinima = new(1800, 1, 1);

    private static readonly Error _enderecoNaoEncontrado =
        new("Endereco.NaoEncontrado", "O endereço não foi encontrado.");

    private static readonly Error _contatoNaoEncontrado =
        new("Contato.NaoEncontrado", "O contato não foi encontrado.");

    private static readonly Error _pessoaExcluida =
        new("Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.");

    private static readonly Error _vendedorComClientesVinculados = new(
        "Vendedor.ClientesVinculados",
        "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.");

    private static readonly Error _emailJaCadastrado = new(
        "Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: nameof(DadosComunsPessoa.Email));

    private readonly List<Endereco> _enderecos = [];

    private readonly List<Contato> _contatos = [];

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

    /// <summary>Nome e apelido normalizados para a busca (RF-06; D41 a D43 da atividade 6.10), gravados com eles.</summary>
    public string TextoDeBusca { get; private set; } = string.Empty;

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
    public IReadOnlyList<Endereco> Enderecos => _enderecos.AsReadOnly();

    /// <summary>Contatos da pessoa, na ordem de inclusão; não há contato principal (RN-23).</summary>
    public IReadOnlyList<Contato> Contatos => _contatos.AsReadOnly();

    /// <summary>Primeira fase da unicidade (RN-07, RN-14 e RN-18): os valores que a Application consulta antes do <see cref="Cadastrar"/>.</summary>
    public static ValoresUnicos ValoresParaVerificar(DadosCadastroPessoa dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return ValoresParaVerificar(ParaDadosComuns(dados), dados.Vendedor);
    }

    /// <summary>Primeira fase da unicidade na alteração (RN-24): os valores que a Application consulta antes do <see cref="Alterar"/> e das operações do papel Vendedor.</summary>
    /// <param name="vendedor">Dados do papel Vendedor enviados; null quando a pessoa não será vendedora.</param>
    public static ValoresUnicos ValoresParaVerificar(DadosComunsPessoa dados, DadosVendedor? vendedor)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? email = Normalizacao.Normalizar(dados.Email);
        (Documento? documento, _) = CriarDocumento(dados.Tipo, dados.Documento);

        return new ValoresUnicos(
            ValidarEmail(email) is null ? email : null,
            documento?.Numero,
            vendedor is null ? null : Vendedor.CodigoParaVerificar(vendedor));
    }

    /// <summary>Cadastra uma pessoa: normaliza e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília (RN-06), calculada por quem chama.</param>
    /// <param name="verificacoes">Segunda fase da unicidade: as respostas da Application para os valores de <see cref="ValoresParaVerificar"/>.</param>
    public static Result<Pessoa> Cadastrar(DadosCadastroPessoa dados, DateOnly dataAtual, VerificacoesDoCadastro verificacoes)
    {
        ArgumentNullException.ThrowIfNull(dados);
        ArgumentNullException.ThrowIfNull(verificacoes);

        Result<Pessoa> comuns = CriarComDadosComuns(ParaDadosComuns(dados), dataAtual, verificacoes);
        Result<Cliente>? cliente = dados.Cliente is null ? null : Cliente.Criar(dados.Cliente);
        Result<Fornecedor>? fornecedor = dados.Fornecedor is null ? null : Fornecedor.Criar(dados.Fornecedor);
        Result<Vendedor>? vendedor =
            dados.Vendedor is null ? null : Vendedor.Criar(dados.Vendedor, dataAtual, verificacoes.CodigoVendedorEmUso);
        Result<Transportadora>? transportadora =
            dados.Transportadora is null ? null : Transportadora.Criar(dados.Transportadora);
        Result<Colaborador>? colaborador =
            dados.Colaborador is null ? null : Colaborador.Criar(dados.Colaborador, dataAtual);
        Result<Endereco>[] enderecos = [.. (dados.Enderecos ?? []).Select(Endereco.Criar)];
        Result<Contato>[] contatos = [.. (dados.Contatos ?? []).Select(Contato.Criar)];

        // Os erros dos papéis e depois os dos endereços e os dos contatos vêm após os dados comuns e o documento, na ordem dos requisitos (seções 5.3 e 5.4).
        // O campo de cada erro passa a ser o caminho nos dados do cadastro: o papel (Cliente.LimiteCredito) ou a posição na lista (Enderecos[1].Cep).
        Error[] erros =
        [
            .. comuns.Errors,
            .. cliente?.Errors.Select(erro => erro.ForProperty(nameof(DadosCadastroPessoa.Cliente))) ?? [],
            .. fornecedor?.Errors.Select(erro => erro.ForProperty(nameof(DadosCadastroPessoa.Fornecedor))) ?? [],
            .. vendedor?.Errors.Select(erro => erro.ForProperty(nameof(DadosCadastroPessoa.Vendedor))) ?? [],
            .. transportadora?.Errors.Select(erro => erro.ForProperty(nameof(DadosCadastroPessoa.Transportadora))) ?? [],
            .. colaborador?.Errors.Select(erro => erro.ForProperty(nameof(DadosCadastroPessoa.Colaborador))) ?? [],
            .. enderecos.SelectMany((endereco, i) =>
                endereco.Errors.Select(erro => erro.ForItem(nameof(DadosCadastroPessoa.Enderecos), i))),
            .. contatos.SelectMany((contato, i) =>
                contato.Errors.Select(erro => erro.ForItem(nameof(DadosCadastroPessoa.Contatos), i))),
        ];
        if (erros.Length > 0)
        {
            return Result<Pessoa>.Failure(erros);
        }

        Pessoa pessoa = comuns.Value;
        pessoa.Cliente = cliente?.Value;
        pessoa.Fornecedor = fornecedor?.Value;
        pessoa.Vendedor = vendedor?.Value;
        pessoa.Transportadora = transportadora?.Value;
        pessoa.Colaborador = colaborador?.Value;

        foreach ((Result<Endereco> endereco, DadosEndereco dadosEndereco) in enderecos.Zip(dados.Enderecos ?? []))
        {
            pessoa.AdicionarEndereco(endereco.Value, dadosEndereco.Principal);
        }

        pessoa._contatos.AddRange(contatos.Select(contato => contato.Value));

        return Result<Pessoa>.Success(pessoa);
    }

    /// <summary>Normaliza e valida os dados comuns, com o primeiro erro de cada campo na ordem dos requisitos; o cadastro e a alteração usam a mesma validação (RN-24).</summary>
    private static Result<Pessoa> CriarComDadosComuns(
        DadosComunsPessoa dados, DateOnly dataAtual, VerificacoesDoCadastro unicidade)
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
        (Documento? documento, Error? erroDocumento) = CriarDocumento(dados.Tipo, dados.Documento);

        Error?[] verificacoes =
        [
            ValidarTipo(dados.Tipo),
            ValidarNome(nome),
            Verificacao.TamanhoMaximo(
                nomeFantasia, 150, nameof(DadosComunsPessoa.NomeFantasia),
                "Pessoa.NomeFantasia.TamanhoMaximo", "O nome fantasia ou apelido tem no máximo 150 caracteres."),
            dados.IsentoInscricaoEstadual ? null : ValidarRgInscricaoEstadual(rgInscricaoEstadual),
            ValidarDataNascimentoFundacao(dados.DataNascimentoFundacao, dataAtual),
            // A unicidade é a última regra do campo, só para o valor informado e válido (RN-14 e CA-279).
            ValidarEmail(email) ?? (unicidade.EmailEmUso ? _emailJaCadastrado : null),
            Verificacao.TamanhoMaximo(
                celular, 15, nameof(DadosComunsPessoa.Celular),
                "Pessoa.Celular.TamanhoMaximo", "O celular tem no máximo 15 caracteres."),
            Verificacao.TamanhoMaximo(
                telefone, 20, nameof(DadosComunsPessoa.Telefone),
                "Pessoa.Telefone.TamanhoMaximo", "O telefone tem no máximo 20 caracteres."),
            Verificacao.TamanhoMaximo(
                dados.Observacoes, 2000, nameof(DadosComunsPessoa.Observacoes),
                "Pessoa.Observacoes.TamanhoMaximo", "As observações têm no máximo 2.000 caracteres."),
            Verificacao.TamanhoMaximo(
                responsavel, 80, nameof(DadosComunsPessoa.Responsavel),
                "Pessoa.Responsavel.TamanhoMaximo", "O responsável tem no máximo 80 caracteres."),
            ValidarIndicadorContribuinte(dados.IndicadorContribuinte),
            Verificacao.TamanhoMaximo(
                inscricaoMunicipal, 30, nameof(DadosComunsPessoa.InscricaoMunicipal),
                "Pessoa.InscricaoMunicipal.TamanhoMaximo", "A inscrição municipal tem no máximo 30 caracteres."),
            Verificacao.TamanhoMaximo(
                inscricaoSuframa, 20, nameof(DadosComunsPessoa.InscricaoSuframa),
                "Pessoa.InscricaoSuframa.TamanhoMaximo", "A inscrição SUFRAMA tem no máximo 20 caracteres."),
            ValidarEmailNotaFiscal(emailNotaFiscal),
            Verificacao.TamanhoMaximo(
                idEstrangeiro, 20, nameof(DadosComunsPessoa.IdEstrangeiro),
                "Pessoa.IdEstrangeiro.TamanhoMaximo", "O ID estrangeiro tem no máximo 20 caracteres."),
            erroDocumento ?? (documento is not null && unicidade.DocumentoEmUso
                ? DocumentoJaCadastrado(dados.Tipo)
                : null),
            ValidarSituacao(dados.Situacao),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Pessoa>.Failure(erros);
        }

        return Result<Pessoa>.Success(new Pessoa(dados.Tipo, nome!, email!)
        {
            NomeFantasia = nomeFantasia,
            TextoDeBusca = Normalizacao.TextoDeBusca(nome!, nomeFantasia),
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
            ConsumidorFinal = dados.ConsumidorFinal ?? true,
            InscricaoMunicipal = inscricaoMunicipal,
            InscricaoSuframa = inscricaoSuframa,
            EmailNotaFiscal = emailNotaFiscal,
            IdEstrangeiro = idEstrangeiro,
            Documento = documento,
            Situacao = dados.Situacao == 0 ? SituacaoPessoa.Ativa : dados.Situacao,
        });
    }

    private static DadosComunsPessoa ParaDadosComuns(DadosCadastroPessoa dados) => new()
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

    /// <summary>Altera os dados comuns com as mesmas regras do cadastro (RN-24) e substitui os dados; papéis, endereços e contatos são preservados; uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília (RN-06), calculada por quem chama.</param>
    /// <param name="verificacoes">Segunda fase da unicidade: as respostas da Application, sem a própria pessoa, para os valores de <see cref="ValoresParaVerificar(DadosComunsPessoa, DadosVendedor?)"/>; a resposta do código de vendedor é ignorada aqui e vale nas operações do papel Vendedor.</param>
    public Result Alterar(DadosComunsPessoa dados, DateOnly dataAtual, VerificacoesDoCadastro verificacoes)
    {
        ArgumentNullException.ThrowIfNull(dados);
        ArgumentNullException.ThrowIfNull(verificacoes);

        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        Result<Pessoa> novosDados = CriarComDadosComuns(dados, dataAtual, verificacoes);
        if (novosDados.IsFailure)
        {
            return Result.Failure([.. novosDados.Errors]);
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
    public Result VerificarExclusaoDefinitiva() =>
        Excluida
            ? Result.Success()
            : Result.Failure(new Error("Pessoa.ExclusaoDefinitiva.NaoExcluida", "A pessoa precisa ser excluída antes."));

    /// <summary>Verifica se a foto da pessoa pode ser enviada, trocada ou removida (ADR 0007): recusada para a pessoa excluída, que precisa ser restaurada antes; a mudança é feita pelo repositório da foto.</summary>
    public Result VerificarMudancaDeFoto() =>
        Excluida ? Result.Failure(_pessoaExcluida) : Result.Success();

    /// <summary>Na exclusão definitiva da pessoa vendedora (RN-28), desfaz o vínculo guardado deste cliente com ela: só para a pessoa excluída ou com o papel Cliente retirado; o vínculo em uso impede a exclusão da vendedora (RN-16); uma recusa não altera a pessoa.</summary>
    /// <param name="vendedorId">Id da pessoa vendedora que será excluída definitivamente.</param>
    public Result DesfazerVinculoGuardadoComVendedor(Guid vendedorId)
    {
        if (Cliente?.VendedorResponsavelId != vendedorId)
        {
            return Result.Failure(new Error(
                "Cliente.VinculoGuardado.NaoEncontrado", "O cliente não tem vínculo guardado com o vendedor."));
        }

        if (!Excluida && !Cliente.Retirado)
        {
            return Result.Failure(new Error(
                "Cliente.VinculoGuardado.EmUso",
                "O vínculo com o vendedor só é desfeito com o cliente excluído ou com o papel Cliente retirado."));
        }

        Cliente.DesfazerVinculoComVendedor();
        return Result.Success();
    }

    /// <summary>Primeira fase da unicidade na restauração (RN-27): os valores guardados que a Application consulta antes do <see cref="Restaurar"/>; o código do papel Vendedor retirado não entra (CA-325).</summary>
    public ValoresUnicos ValoresParaRestaurar() =>
        new(Email, Documento?.Numero, Vendedor?.CodigoParaRestaurar);

    /// <summary>Restaura a pessoa excluída (RN-27) como estava; com o papel Cliente, desfaz o vínculo com o vendedor responsável que não exerce mais o papel; com um valor único em uso, recusa com todos os motivos, sem alterar a pessoa.</summary>
    /// <param name="verificacoes">Segunda fase da unicidade: as respostas da Application para os valores de <see cref="ValoresParaRestaurar"/>.</param>
    /// <param name="vendedorResponsavelExercePapel">Resultado da verificação feita pela Application: o vendedor responsável guardado exerce o papel Vendedor e não está excluído, mesmo inativo ou com a pessoa bloqueada.</param>
    public Result Restaurar(VerificacoesDoCadastro verificacoes, bool vendedorResponsavelExercePapel)
    {
        ArgumentNullException.ThrowIfNull(verificacoes);

        if (!Excluida)
        {
            return Result.Failure(new Error("Pessoa.Restauracao.NaoExcluida", "A pessoa não está excluída."));
        }

        // Os motivos na ordem dos campos do contrato (CA-508), antes de qualquer mudança: a recusa mantém o vínculo guardado.
        Error?[] conflitos =
        [
            verificacoes.EmailEmUso ? _emailJaCadastrado : null,
            Documento is not null && verificacoes.DocumentoEmUso ? DocumentoJaCadastrado(Tipo) : null,
            Vendedor?.VerificarCodigoNaRestauracao(verificacoes.CodigoVendedorEmUso)
                ?.ForProperty(nameof(DadosCadastroPessoa.Vendedor)),
        ];
        Error[] erros = [.. conflitos.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result.Failure(erros);
        }

        // O vínculo consigo mesma é mantido (CA-364): enquanto excluída, a pessoa não passaria na verificação da Application.
        if (Cliente is { Retirado: false, VendedorResponsavelId: not null }
            && Cliente.VendedorResponsavelId != Id
            && !vendedorResponsavelExercePapel)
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

        // Na reinclusão, o vendedor guardado é verificado de novo: não vale "manter" (CA-340, CA-348 e CA-349).
        DadosCliente verificados = ComAptidaoDoVendedor(dados, vendedorGuardado: null);

        return IncluirPapel(
            Cliente, () => Cliente.Criar(verificados), novo => Cliente = novo,
            (guardado, novo) => guardado.CopiarDadosDe(novo), JaExercido("Cliente", "cliente"));
    }

    /// <summary>Altera os dados do papel Cliente exercido, mantendo o mesmo papel; manter o vendedor responsável não é substituí-lo; uma recusa não altera a pessoa.</summary>
    public Result AlterarCliente(DadosCliente dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        DadosCliente verificados = ComAptidaoDoVendedor(dados, Cliente?.VendedorResponsavelId);

        return AlterarPapel(
            Cliente, () => Cliente.Criar(verificados), (guardado, novo) => guardado.CopiarDadosDe(novo),
            NaoExercido("Cliente", "cliente"));
    }

    /// <summary>Retira o papel Cliente (RN-29): a pessoa deixa de ser cliente e os dados do papel ficam guardados.</summary>
    public Result RetirarCliente() => RetirarPapel(Cliente, NaoExercido("Cliente", "cliente"));

    /// <summary>Inclui o papel Fornecedor (RN-17) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    public Result IncluirFornecedor(DadosFornecedor dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return IncluirPapel(
            Fornecedor, () => Fornecedor.Criar(dados), novo => Fornecedor = novo,
            (guardado, novo) => guardado.CopiarDadosDe(novo), JaExercido("Fornecedor", "fornecedora"));
    }

    /// <summary>Altera os dados do papel Fornecedor exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    public Result AlterarFornecedor(DadosFornecedor dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return AlterarPapel(
            Fornecedor, () => Fornecedor.Criar(dados), (guardado, novo) => guardado.CopiarDadosDe(novo),
            NaoExercido("Fornecedor", "fornecedora"));
    }

    /// <summary>Retira o papel Fornecedor (RN-29): a pessoa deixa de ser fornecedora e os dados do papel ficam guardados.</summary>
    public Result RetirarFornecedor() => RetirarPapel(Fornecedor, NaoExercido("Fornecedor", "fornecedora"));

    /// <summary>Inclui o papel Transportadora (RN-19) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    public Result IncluirTransportadora(DadosTransportadora dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return IncluirPapel(
            Transportadora, () => Transportadora.Criar(dados), novo => Transportadora = novo,
            (guardado, novo) => guardado.CopiarDadosDe(novo), JaExercido("Transportadora", "transportadora"));
    }

    /// <summary>Altera os dados do papel Transportadora exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    public Result AlterarTransportadora(DadosTransportadora dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return AlterarPapel(
            Transportadora, () => Transportadora.Criar(dados), (guardado, novo) => guardado.CopiarDadosDe(novo),
            NaoExercido("Transportadora", "transportadora"));
    }

    /// <summary>Retira o papel Transportadora (RN-29): a pessoa deixa de ser transportadora e os dados do papel ficam guardados.</summary>
    public Result RetirarTransportadora() =>
        RetirarPapel(Transportadora, NaoExercido("Transportadora", "transportadora"));

    /// <summary>Inclui o papel Colaborador (RN-20) ou o reinclui com os dados enviados (RN-29); uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    public Result IncluirColaborador(DadosColaborador dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return IncluirPapel(
            Colaborador, () => Colaborador.Criar(dados, dataAtual), novo => Colaborador = novo,
            (guardado, novo) => guardado.CopiarDadosDe(novo), JaExercido("Colaborador", "colaboradora"));
    }

    /// <summary>Altera os dados do papel Colaborador exercido, mantendo o mesmo papel; uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    public Result AlterarColaborador(DadosColaborador dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return AlterarPapel(
            Colaborador, () => Colaborador.Criar(dados, dataAtual), (guardado, novo) => guardado.CopiarDadosDe(novo),
            NaoExercido("Colaborador", "colaboradora"));
    }

    /// <summary>Retira o papel Colaborador (RN-29): a pessoa deixa de ser colaboradora e os dados do papel ficam guardados.</summary>
    public Result RetirarColaborador() => RetirarPapel(Colaborador, NaoExercido("Colaborador", "colaboradora"));

    /// <summary>Inclui o papel Vendedor (RN-18) ou o reinclui com os dados enviados (RN-29), com a unicidade do código; uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    /// <param name="codigoEmUso">Resultado da consulta de unicidade da Application (RN-18), sem a própria pessoa; ignorado sem código.</param>
    public Result IncluirVendedor(DadosVendedor dados, DateOnly dataAtual, bool codigoEmUso)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return IncluirPapel(
            Vendedor, () => Vendedor.Criar(dados, dataAtual, codigoEmUso), novo => Vendedor = novo,
            (guardado, novo) => guardado.CopiarDadosDe(novo), JaExercido("Vendedor", "vendedora"));
    }

    /// <summary>Altera os dados do papel Vendedor exercido, mantendo o mesmo papel, com a unicidade do código; a situação do vendedor é independente da situação da pessoa (RN-25); uma recusa não altera a pessoa.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    /// <param name="codigoEmUso">Resultado da consulta de unicidade da Application (RN-18), sem a própria pessoa; ignorado sem código.</param>
    public Result AlterarVendedor(DadosVendedor dados, DateOnly dataAtual, bool codigoEmUso)
    {
        ArgumentNullException.ThrowIfNull(dados);

        return AlterarPapel(
            Vendedor, () => Vendedor.Criar(dados, dataAtual, codigoEmUso),
            (guardado, novo) => guardado.CopiarDadosDe(novo),
            NaoExercido("Vendedor", "vendedora"));
    }

    /// <summary>Retira o papel Vendedor (RN-29), recusada para o vendedor com clientes vinculados (RN-16); os dados do papel ficam guardados.</summary>
    /// <param name="possuiOutrosClientesVinculados">Resultado da verificação feita pela Application: há outro cliente não excluído, com o papel Cliente exercido, que tem a pessoa como vendedor responsável.</param>
    public Result RetirarVendedor(bool possuiOutrosClientesVinculados)
    {
        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        if (Vendedor is null or { Retirado: true })
        {
            return Result.Failure(NaoExercido("Vendedor", "vendedora"));
        }

        // A própria pessoa, cliente com o vínculo consigo mesma, também conta como cliente vinculado (CA-355).
        if (possuiOutrosClientesVinculados || (Cliente is { Retirado: false } && Cliente.VendedorResponsavelId == Id))
        {
            return Result.Failure(_vendedorComClientesVinculados);
        }

        Vendedor.Retirar();
        return Result.Success();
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

        Endereco? endereco = _enderecos.Find(e => e.Id == enderecoId);
        if (endereco is null)
        {
            return Result.Failure(_enderecoNaoEncontrado);
        }

        // Os erros dos dados vêm antes do erro da marca de principal.
        Result<Endereco> novosDados = Endereco.Criar(dados);
        Error? erroDaMarca = ValidarRetiradaDaMarca(endereco, dados.Principal);
        Error[] erros = erroDaMarca is null ? [.. novosDados.Errors] : [.. novosDados.Errors, erroDaMarca];
        if (erros.Length > 0)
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

        Endereco? endereco = _enderecos.Find(e => e.Id == enderecoId);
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

        Contato? contato = _contatos.Find(c => c.Id == contatoId);
        if (contato is null)
        {
            return Result.Failure(_contatoNaoEncontrado);
        }

        Result<Contato> novosDados = Contato.Criar(dados);
        if (novosDados.IsFailure)
        {
            return Result.Failure([.. novosDados.Errors]);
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

        Contato? contato = _contatos.Find(c => c.Id == contatoId);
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
        TextoDeBusca = origem.TextoDeBusca;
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

    // Inclusão ou reinclusão (RN-29): sem papel guardado, cria; com o papel retirado, copia os dados enviados e tira a marca; uma recusa não altera a pessoa.
    private Result IncluirPapel<TPapel>(
        TPapel? guardado, Func<Result<TPapel>> criar, Action<TPapel> definir, Action<TPapel, TPapel> copiar, Error jaExercido)
        where TPapel : Papel
    {
        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        if (guardado is { Retirado: false })
        {
            return Result.Failure(jaExercido);
        }

        Result<TPapel> novo = criar();
        if (novo.IsFailure)
        {
            return Result.Failure([.. novo.Errors]);
        }

        if (guardado is null)
        {
            definir(novo.Value);
        }
        else
        {
            copiar(guardado, novo.Value);
            guardado.Reincluir();
        }

        return Result.Success();
    }

    // Alteração (RN-24): substitui os dados do papel exercido, mantendo o Id; uma recusa não altera a pessoa.
    private Result AlterarPapel<TPapel>(
        TPapel? guardado, Func<Result<TPapel>> criar, Action<TPapel, TPapel> copiar, Error naoExercido)
        where TPapel : Papel
    {
        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        if (guardado is null or { Retirado: true })
        {
            return Result.Failure(naoExercido);
        }

        Result<TPapel> novo = criar();
        if (novo.IsFailure)
        {
            return Result.Failure([.. novo.Errors]);
        }

        copiar(guardado, novo.Value);
        return Result.Success();
    }

    // Retirada (RN-29): o papel exercido passa a retirado e os dados continuam guardados.
    private Result RetirarPapel(Papel? guardado, Error naoExercido)
    {
        if (Excluida)
        {
            return Result.Failure(_pessoaExcluida);
        }

        if (guardado is null or { Retirado: true })
        {
            return Result.Failure(naoExercido);
        }

        guardado.Retirar();
        return Result.Success();
    }

    // Manter o vendedor guardado não é substituí-lo (CA-344 e CA-345); a autoindicação é verificada pelo domínio, que conhece a pessoa (CA-95).
    private DadosCliente ComAptidaoDoVendedor(DadosCliente dados, Guid? vendedorGuardado)
    {
        if (dados.VendedorResponsavelId is not null && dados.VendedorResponsavelId == vendedorGuardado)
        {
            return dados with { VendedorResponsavelApto = true };
        }

        if (dados.VendedorResponsavelId == Id)
        {
            return dados with { VendedorResponsavelApto = PodeSerOProprioVendedor() };
        }

        return dados;
    }

    // A própria pessoa é vendedora apta quando está ativa, não excluída e exerce o papel Vendedor com a situação ativo.
    private bool PodeSerOProprioVendedor() =>
        Situacao == SituacaoPessoa.Ativa && !Excluida && Vendedor is { Retirado: false, Ativo: true };

    // Desmarcar (RN-22 · INV-03): o principal só deixa de ser principal quando outro é marcado no seu lugar.
    private Error? ValidarRetiradaDaMarca(Endereco endereco, bool marcadoComoPrincipal) =>
        !endereco.Principal || marcadoComoPrincipal
            ? null
            : _enderecos.Count == 1
                ? new Error(
                    "Endereco.Principal.Obrigatorio", "A pessoa com endereços precisa ter um endereço principal.",
                    field: nameof(DadosEndereco.Principal))
                : new Error(
                    "Endereco.Principal.DefinirOutro",
                    "Para retirar a marca de principal, defina outro endereço como principal.",
                    field: nameof(DadosEndereco.Principal));

    private static Error JaExercido(string papel, string descricao) =>
        new($"{papel}.JaExercido", $"A pessoa já é {descricao}.");

    private static Error NaoExercido(string papel, string descricao) =>
        new($"{papel}.NaoExercido", $"A pessoa não é {descricao}.");

    private static Error? ValidarTipo(TipoPessoa tipo) => tipo switch
    {
        _ when tipo == 0 => new Error(
            "Pessoa.Tipo.Obrigatorio", "O tipo de pessoa é obrigatório.",
            field: nameof(DadosComunsPessoa.Tipo)),
        _ when !Enum.IsDefined(tipo) => new Error(
            "Pessoa.Tipo.Invalido", "O tipo de pessoa é inválido.",
            field: nameof(DadosComunsPessoa.Tipo)),
        _ => null,
    };

    private static Error? ValidarNome(string? nome) => nome switch
    {
        null => new Error(
            "Pessoa.Nome.Obrigatorio", "O nome ou razão social é obrigatório.",
            field: nameof(DadosComunsPessoa.Nome)),
        { Length: < 3 } => new Error(
            "Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.",
            field: nameof(DadosComunsPessoa.Nome)),
        { Length: > 150 } => new Error(
            "Pessoa.Nome.TamanhoMaximo", "O nome ou razão social tem no máximo 150 caracteres.",
            field: nameof(DadosComunsPessoa.Nome)),
        _ => null,
    };

    // "ISENTO" só vale pela marca de isenção (RN-05; QUESTÃO-15); o texto já vem normalizado pela RN-02.
    private static Error? ValidarRgInscricaoEstadual(string? rgInscricaoEstadual) =>
        string.Equals(rgInscricaoEstadual, Isento, StringComparison.OrdinalIgnoreCase)
            ? new Error(
                "Pessoa.RgInscricaoEstadual.IsentoSemIndicacao",
                "A isenção deve ser indicada pela caixa de isenção.",
                field: nameof(DadosComunsPessoa.RgInscricaoEstadual))
            : Verificacao.TamanhoMaximo(
                rgInscricaoEstadual, 25, nameof(DadosComunsPessoa.RgInscricaoEstadual),
                "Pessoa.RgInscricaoEstadual.TamanhoMaximo", "O RG ou inscrição estadual tem no máximo 25 caracteres.");

    // Data não informada (null) não entra nas comparações: ambas resultam em false.
    private static Error? ValidarDataNascimentoFundacao(DateOnly? data, DateOnly dataAtual) =>
        data < _dataMinima || data > dataAtual
            ? new Error(
                "Pessoa.DataNascimentoFundacao.ForaDoIntervalo",
                "A data de nascimento ou fundação deve estar entre 01/01/1800 e a data atual.",
                field: nameof(DadosComunsPessoa.DataNascimentoFundacao))
            : null;

    private static Error? ValidarEmail(string? email) => email switch
    {
        null => new Error(
            "Pessoa.Email.Obrigatorio", "O e-mail é obrigatório.",
            field: nameof(DadosComunsPessoa.Email)),
        { Length: > 80 } => new Error(
            "Pessoa.Email.TamanhoMaximo", "O e-mail tem no máximo 80 caracteres.",
            field: nameof(DadosComunsPessoa.Email)),
        { } texto when !FormatoEmail.EhValido(texto) =>
            new Error(
                "Pessoa.Email.FormatoInvalido", "O e-mail não está num formato válido.",
                field: nameof(DadosComunsPessoa.Email)),
        _ => null,
    };

    // Não informado (0) não é erro: vale o padrão, não contribuinte (RN-10).
    private static Error? ValidarIndicadorContribuinte(IndicadorContribuinte indicador) =>
        indicador != 0 && !Enum.IsDefined(indicador)
            ? new Error(
                "Pessoa.IndicadorContribuinte.Invalido", "O indicador de contribuinte é inválido.",
                field: nameof(DadosComunsPessoa.IndicadorContribuinte))
            : null;

    private static Error? ValidarEmailNotaFiscal(string? email) => email switch
    {
        null => null,
        { Length: > 100 } => new Error(
            "Pessoa.EmailNotaFiscal.TamanhoMaximo", "O e-mail para o XML da nota fiscal tem no máximo 100 caracteres.",
            field: nameof(DadosComunsPessoa.EmailNotaFiscal)),
        { } texto when !FormatoEmail.EhValido(texto) => new Error(
            "Pessoa.EmailNotaFiscal.FormatoInvalido", "O e-mail para o XML da nota fiscal não está num formato válido.",
            field: nameof(DadosComunsPessoa.EmailNotaFiscal)),
        _ => null,
    };

    // Não informada (0) não é erro: vale o padrão, ativa (RN-25).
    private static Error? ValidarSituacao(SituacaoPessoa situacao) =>
        situacao != 0 && !Enum.IsDefined(situacao)
            ? new Error("Pessoa.Situacao.Invalida", "A situação é inválida.", field: nameof(DadosComunsPessoa.Situacao))
            : null;

    private static Error DocumentoJaCadastrado(TipoPessoa tipo) => new(
        "Pessoa.Documento.JaCadastrado",
        $"O {(tipo == TipoPessoa.Fisica ? "CPF" : "CNPJ")} já pertence a outra pessoa.",
        field: nameof(DadosComunsPessoa.Documento));

    // Sem tipo válido não se sabe se o documento é CPF ou CNPJ: só o erro do tipo é informado.
    private static (Documento? Documento, Error? Erro) CriarDocumento(TipoPessoa tipo, string? texto)
    {
        if (!Enum.IsDefined(tipo) || Documento.EstaVazio(texto))
        {
            return (null, null);
        }

        Result<Documento> resultado = tipo == TipoPessoa.Fisica
            ? Documento.CriarCpf(texto!)
            : Documento.CriarCnpj(texto!);

        // O documento não sabe em que dado chegou: o campo é acrescentado aqui.
        return resultado.IsSuccess
            ? (resultado.Value, null)
            : (null, resultado.Errors[0].ForProperty(nameof(DadosComunsPessoa.Documento)));
    }
}
