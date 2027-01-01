using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Listagem;

namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Porta de leitura do Cadastro de Pessoas (ADR 0002, seções 3 e 4): projeta direto para DTO, sem carregar o agregado.</summary>
public interface IPessoaConsultas
{
    /// <summary>Quantas pessoas da empresa atual atendem ao filtro (RF-05 a RF-07): o total da listagem, de que sai o total de páginas (RF-08).</summary>
    Task<int> ContarAsync(FiltroDaListagem filtro, CancellationToken cancellationToken);

    /// <summary>As pessoas da empresa atual que atendem ao filtro, ordenadas pelo nome, sem diferença de maiúsculas nem de acentos, com desempate pelo id (RF-09).</summary>
    /// <param name="pular">Quantas pessoas da ordem pular antes da fatia, zero ou mais.</param>
    /// <param name="quantidade">Quantas pessoas ler, no máximo.</param>
    Task<IReadOnlyList<PessoaDaListagemDto>> ListarAsync(
        FiltroDaListagem filtro, int pular, int quantidade, CancellationToken cancellationToken);

    /// <summary>A pessoa da empresa atual com o id, inclusive a excluída (RF-10), ou null; a de outra empresa não é encontrada.</summary>
    Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>A foto da pessoa da empresa atual, inclusive da excluída (D3 da atividade 6.7), ou null quando não há foto ou a pessoa não é encontrada.</summary>
    Task<FotoDto?> ObterFotoAsync(Guid pessoaId, CancellationToken cancellationToken);

    /// <summary>Se a pessoa é da empresa atual, inclusive a excluída (RF-10): separa a pessoa sem foto da não encontrada (D2 da atividade 6.7).</summary>
    Task<bool> PessoaExisteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, não excluída, já tem o e-mail, sem diferença de maiúsculas (RN-07 e RN-14).</summary>
    /// <param name="pessoaIgnoradaId">A pessoa em alteração, que não conta (RN-24); null no cadastro.</param>
    Task<bool> EmailEmUsoAsync(string email, Guid? pessoaIgnoradaId, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, não excluída, já tem o documento, só com os dígitos (RN-14).</summary>
    /// <param name="pessoaIgnoradaId">A pessoa em alteração, que não conta (RN-24); null no cadastro.</param>
    Task<bool> DocumentoEmUsoAsync(string documento, Guid? pessoaIgnoradaId, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, não excluída, exerce o papel Vendedor, sem retirada, com o código, sem diferença de maiúsculas, mesmo inativo ou bloqueada (RN-18).</summary>
    /// <param name="pessoaIgnoradaId">A pessoa em alteração, que não conta (RN-24); null no cadastro.</param>
    Task<bool> CodigoVendedorEmUsoAsync(string codigo, Guid? pessoaIgnoradaId, CancellationToken cancellationToken);

    /// <summary>Se a pessoa é da empresa atual, ativa, não excluída e exerce o papel Vendedor, sem retirada, com a situação ativo (RN-16).</summary>
    Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, não excluída, com o papel Cliente exercido, tem a pessoa como vendedor responsável (RN-16); a própria pessoa não conta, porque o domínio trata o vínculo consigo mesma (CA-355).</summary>
    Task<bool> PossuiOutrosClientesVinculadosAsync(Guid vendedorId, CancellationToken cancellationToken);

    /// <summary>Se a pessoa é da empresa atual, não excluída, e exerce o papel Vendedor, sem retirada, em qualquer situação da pessoa e do vendedor (RN-27: o vínculo do cliente restaurado é preservado).</summary>
    Task<bool> VendedorExercePapelAsync(Guid pessoaId, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, excluída ou com o papel Cliente retirado, tem a pessoa como vendedor responsável guardado (RN-28: o aviso da exclusão definitiva); a própria pessoa não conta.</summary>
    Task<bool> PossuiClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken);
}
