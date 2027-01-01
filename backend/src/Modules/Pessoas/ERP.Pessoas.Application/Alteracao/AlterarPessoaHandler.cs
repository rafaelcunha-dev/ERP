using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Alteracao;

/// <summary>Altera a pessoa com o estado enviado (D5 da atividade 6.1) e a devolve no modelo de resposta, com a versão nova (D16).</summary>
/// <remarks>Compara o enviado com a pessoa carregada e chama as operações do domínio na ordem dos campos do contrato, com as recusas reunidas; só grava sem nenhuma recusa.</remarks>
public sealed class AlterarPessoaHandler(
    IPessoaRepository pessoaRepository,
    IUnitOfWork unitOfWork,
    IPessoaConsultas pessoaConsultas,
    TimeProvider relogio)
{
    public async Task<Result<PessoaDto>> ExecutarAsync(AlterarPessoaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Dados);

        // Antes das regras, nesta ordem: versão mal formada, pessoa não encontrada e versão que não confere.
        if (VersaoEnviada(command.Versao) is not { } versao)
        {
            return Result<PessoaDto>.Failure(ErrosDaPessoa.VersaoInvalida);
        }

        DateOnly dataAtual = HorarioDeBrasilia.DataAtual(relogio);

        // A nova tentativa só acontece quando a pessoa vendedora protegida foi gravada por outra operação (D24).
        for (int tentativa = 1; ; tentativa++)
        {
            Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(command.Id, cancellationToken);
            if (pessoa is null)
            {
                return Result<PessoaDto>.Failure(ErrosDaPessoa.NaoEncontrada);
            }

            if (!pessoaRepository.VersaoConfere(pessoa, versao))
            {
                return Result<PessoaDto>.Failure(ErrosDaPessoa.ConflitoDeEdicao);
            }

            List<Error> recusas = await AplicarAsync(pessoa, command.Dados, dataAtual, valorEmUso: null, cancellationToken);
            if (recusas.Count > 0)
            {
                return Result<PessoaDto>.Failure(recusas);
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConflitoDeEdicaoException conflito) when (tentativa == 1 && !conflito.PessoaIds.Contains(command.Id))
            {
                // A pessoa vendedora mudou depois da proteção (D23): de novo, com o estado gravado e as consultas refeitas.
                continue;
            }
            catch (ConflitoDeEdicaoException)
            {
                return Result<PessoaDto>.Failure(ErrosDaPessoa.ConflitoDeEdicao);
            }
            catch (ValorUnicoEmUsoException emUso)
            {
                return await RecusaPelaGravacaoSimultaneaAsync(command, dataAtual, emUso.Valor, cancellationToken);
            }

            // A versão nova nasce na gravação: a resposta é lida depois dela.
            PessoaDto resposta = await pessoaConsultas.ObterPorIdAsync(pessoa.Id, cancellationToken)
                ?? throw new InvalidOperationException("A pessoa gravada não foi encontrada pela consulta.");
            return Result<PessoaDto>.Success(resposta);
        }
    }

    // Outra operação gravou o valor depois da consulta (D10): a alteração é aplicada de novo sobre a pessoa gravada, com o valor em uso, e nada é gravado.
    private async Task<Result<PessoaDto>> RecusaPelaGravacaoSimultaneaAsync(
        AlterarPessoaCommand command, DateOnly dataAtual, ValorUnico valor, CancellationToken cancellationToken)
    {
        Pessoa? relida = await pessoaRepository.ObterPorIdAsync(command.Id, cancellationToken);
        if (relida is null)
        {
            return Result<PessoaDto>.Failure(ErrosDaPessoa.NaoEncontrada);
        }

        List<Error> recusas = await AplicarAsync(relida, command.Dados, dataAtual, valor, cancellationToken);
        return recusas.Count > 0
            ? Result<PessoaDto>.Failure(recusas)
            : throw new InvalidOperationException("O banco recusou um valor único que o domínio não recusa.");
    }

    // Consulta o banco e chama as operações na ordem dos campos do contrato (D9); cada recusa leva o caminho do papel.
    private async Task<List<Error>> AplicarAsync(
        Pessoa pessoa, DadosAlteracaoPessoa dados, DateOnly dataAtual, ValorUnico? valorEmUso,
        CancellationToken cancellationToken)
    {
        // A pessoa excluída precisa ser restaurada antes (RN-27): todas as operações dariam a mesma recusa, que vem uma vez.
        if (pessoa.Excluida)
        {
            return [.. pessoa.Alterar(dados.Comuns, dataAtual, VerificacoesDoCadastro.SemValoresEmUso).Errors];
        }

        VerificacoesDoCadastro unicidade = await pessoaConsultas.VerificarUnicidadeAsync(
            Pessoa.ValoresParaVerificar(dados.Comuns, dados.Vendedor), pessoa.Id, cancellationToken);
        if (valorEmUso is { } valor)
        {
            unicidade = unicidade.ComOValorEmUso(valor);
        }

        // Já vinculados: a própria pessoa e o vendedor do Cliente exercido; o do Cliente retirado não, porque a reinclusão cria o vínculo de novo.
        Guid[] jaVinculados = pessoa.Cliente is { Retirado: false, VendedorResponsavelId: Guid atual } ? [pessoa.Id, atual] : [pessoa.Id];
        DadosCliente? cliente = await pessoaConsultas.ComAptidaoDoVendedorAsync(
            pessoaRepository, dados.Cliente, jaVinculados, cancellationToken);

        // Só a retirada do Vendedor pergunta pelos outros clientes; o vínculo consigo mesma é decidido pelo domínio (CA-355 e CA-356).
        bool possuiOutrosClientesVinculados = dados.Vendedor is null
            && pessoa.Vendedor is { Retirado: false }
            && await pessoaConsultas.PossuiOutrosClientesVinculadosAsync(pessoa.Id, cancellationToken);

        // A inclusão e a alteração do Vendedor vêm antes do Cliente, para que a autoindicação valha pelo Vendedor resultante
        // (RN-16 e RN-24; CA-514 a CA-517); a retirada vem depois, para que o responsável seja trocado ou removido antes dela
        // (CA-356 a CA-359). As recusas continuam na ordem dos campos do contrato (D9 da atividade 6.5 e D6 da atividade 6.11).
        Result AplicarVendedor() => AplicarPapel(
            pessoa.Vendedor, dados.Vendedor,
            vendedor => pessoa.IncluirVendedor(vendedor, dataAtual, unicidade.CodigoVendedorEmUso),
            vendedor => pessoa.AlterarVendedor(vendedor, dataAtual, unicidade.CodigoVendedorEmUso),
            () => pessoa.RetirarVendedor(possuiOutrosClientesVinculados));

        List<Error> recusas = [.. pessoa.Alterar(dados.Comuns, dataAtual, unicidade).Errors];
        Result? vendedorAplicadoAntes = dados.Vendedor is null ? null : AplicarVendedor();
        recusas.AddRange(NoPapel(
            nameof(DadosAlteracaoPessoa.Cliente),
            AplicarPapel(pessoa.Cliente, cliente, pessoa.IncluirCliente, pessoa.AlterarCliente, pessoa.RetirarCliente)));
        recusas.AddRange(NoPapel(
            nameof(DadosAlteracaoPessoa.Fornecedor),
            AplicarPapel(
                pessoa.Fornecedor, dados.Fornecedor, pessoa.IncluirFornecedor, pessoa.AlterarFornecedor,
                pessoa.RetirarFornecedor)));
        recusas.AddRange(NoPapel(nameof(DadosAlteracaoPessoa.Vendedor), vendedorAplicadoAntes ?? AplicarVendedor()));
        recusas.AddRange(NoPapel(
            nameof(DadosAlteracaoPessoa.Transportadora),
            AplicarPapel(
                pessoa.Transportadora, dados.Transportadora, pessoa.IncluirTransportadora,
                pessoa.AlterarTransportadora, pessoa.RetirarTransportadora)));
        recusas.AddRange(NoPapel(
            nameof(DadosAlteracaoPessoa.Colaborador),
            AplicarPapel(
                pessoa.Colaborador, dados.Colaborador,
                colaborador => pessoa.IncluirColaborador(colaborador, dataAtual),
                colaborador => pessoa.AlterarColaborador(colaborador, dataAtual),
                pessoa.RetirarColaborador)));
        recusas.AddRange(AplicarEnderecos(pessoa, dados.Enderecos));
        recusas.AddRange(AplicarContatos(pessoa, dados.Contatos));
        return recusas;
    }

    // Os marcados como principal vêm primeiro, na ordem da lista: o antigo principal já foi desmarcado pela troca quando chega a vez
    // dele, e o último marcado continua valendo (RN-22, D6 da atividade 6.1 e CA-510). As recusas voltam à ordem da lista.
    private static List<Error> AplicarEnderecos(Pessoa pessoa, IReadOnlyList<EnderecoDaAlteracao> enviados)
    {
        Guid[] guardados = [.. pessoa.Enderecos.Select(endereco => endereco.Id)];
        HashSet<int> repetidos = PosicoesRepetidas([.. enviados.Select(endereco => endereco.Id)]);
        Result[] resultados = new Result[enviados.Count];
        foreach (int posicao in Enumerable.Range(0, enviados.Count).OrderByDescending(i => enviados[i].Dados.Principal))
        {
            EnderecoDaAlteracao enviado = enviados[posicao];
            resultados[posicao] = repetidos.Contains(posicao) ? Result.Failure(ErrosDaPessoa.ItemRepetido)
                : enviado.Id is Guid id ? pessoa.AlterarEndereco(id, enviado.Dados)
                : pessoa.IncluirEndereco(enviado.Dados);
        }

        List<Error> recusas = NosItens(nameof(DadosAlteracaoPessoa.Enderecos), resultados);

        // Só os guardados antes da operação que não vieram; o principal sai por último, quando é o único (RN-22 · INV-03).
        Endereco[] naoEnviados =
        [
            .. pessoa.Enderecos
                .Where(endereco => guardados.Contains(endereco.Id) && !enviados.Any(e => e.Id == endereco.Id))
                .OrderBy(endereco => endereco.Principal),
        ];
        foreach (Endereco endereco in naoEnviados)
        {
            recusas.AddRange(NoPapel(nameof(DadosAlteracaoPessoa.Enderecos), pessoa.RemoverEndereco(endereco.Id)));
        }

        return recusas;
    }

    // Os contatos não têm principal (RN-23): na ordem da lista, e depois a remoção dos guardados que não vieram.
    private static List<Error> AplicarContatos(Pessoa pessoa, IReadOnlyList<ContatoDaAlteracao> enviados)
    {
        Guid[] naoEnviados =
            [.. pessoa.Contatos.Select(contato => contato.Id).Where(id => !enviados.Any(e => e.Id == id))];
        HashSet<int> repetidos = PosicoesRepetidas([.. enviados.Select(contato => contato.Id)]);
        Result[] resultados =
        [
            .. enviados.Select((enviado, posicao) =>
                repetidos.Contains(posicao) ? Result.Failure(ErrosDaPessoa.ItemRepetido)
                : enviado.Id is Guid id ? pessoa.AlterarContato(id, enviado.Dados)
                : pessoa.IncluirContato(enviado.Dados)),
        ];

        List<Error> recusas = NosItens(nameof(DadosAlteracaoPessoa.Contatos), resultados);
        foreach (Guid id in naoEnviados)
        {
            recusas.AddRange(NoPapel(nameof(DadosAlteracaoPessoa.Contatos), pessoa.RemoverContato(id)));
        }

        return recusas;
    }

    // O id que já apareceu antes na lista: o segundo item é recusado, e o primeiro vale.
    private static HashSet<int> PosicoesRepetidas(Guid?[] ids) =>
        [.. ids.Select((id, posicao) => (id, posicao))
            .Where(item => item.id is not null && Array.IndexOf(ids, item.id) < item.posicao)
            .Select(item => item.posicao)];

    // O campo de cada recusa passa a ser o caminho do item: Cep vira Enderecos[1].Cep; sem campo, o do item.
    private static List<Error> NosItens(string lista, Result[] resultados) =>
        [.. resultados.SelectMany((resultado, posicao) => resultado.Errors.Select(erro => erro.ForItem(lista, posicao)))];

    // Enviado e exercido: alterado; enviado e ausente ou retirado: incluído (a reinclusão é do domínio, RN-29); exercido e não enviado: retirado.
    private static Result AplicarPapel<TDados>(
        Papel? guardado, TDados? enviado, Func<TDados, Result> incluir, Func<TDados, Result> alterar,
        Func<Result> retirar)
        where TDados : class
    {
        bool exercido = guardado is { Retirado: false };
        return enviado is not null
            ? (exercido ? alterar(enviado) : incluir(enviado))
            : (exercido ? retirar() : Result.Success());
    }

    // O campo de cada recusa passa a ser o caminho no contrato: Codigo vira Vendedor.Codigo; sem campo, o do papel ou da lista.
    private static IEnumerable<Error> NoPapel(string papel, Result resultado) =>
        resultado.Errors.Select(erro => erro.ForProperty(papel));

    // A rowversion em Base64 (D8 da atividade 6.1); vazia ou mal formada é recusada antes da leitura (CA-E06-09).
    private static byte[]? VersaoEnviada(string versao)
    {
        if (string.IsNullOrWhiteSpace(versao))
        {
            return null;
        }

        byte[] bytes = new byte[versao.Length];
        return Convert.TryFromBase64String(versao, bytes, out int tamanho) ? bytes[..tamanho] : null;
    }
}
