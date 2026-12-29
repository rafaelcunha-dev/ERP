namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Porta de leitura do Cadastro de Pessoas (ADR 0002, seções 3 e 4): projeta direto para DTO, sem carregar o agregado.</summary>
public interface IPessoaConsultas
{
    /// <summary>A pessoa da empresa atual com o id, inclusive a excluída (RF-10), ou null; a de outra empresa não é encontrada.</summary>
    Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, não excluída, já tem o e-mail, sem diferença de maiúsculas (RN-07 e RN-14).</summary>
    Task<bool> EmailEmUsoAsync(string email, CancellationToken cancellationToken);

    /// <summary>Se outra pessoa da empresa atual, não excluída, já tem o documento, só com os dígitos (RN-14).</summary>
    Task<bool> DocumentoEmUsoAsync(string documento, CancellationToken cancellationToken);

    /// <summary>Se uma pessoa da empresa atual, não excluída, exerce o papel Vendedor, sem retirada, com o código, sem diferença de maiúsculas, mesmo inativo ou bloqueada (RN-18).</summary>
    Task<bool> CodigoVendedorEmUsoAsync(string codigo, CancellationToken cancellationToken);

    /// <summary>Se a pessoa é da empresa atual, ativa, não excluída e exerce o papel Vendedor, sem retirada, com a situação ativo (RN-16).</summary>
    Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken);
}
