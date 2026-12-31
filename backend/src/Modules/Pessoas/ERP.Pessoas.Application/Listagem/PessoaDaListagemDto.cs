using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Listagem;

/// <summary>
/// Pessoa na listagem (RF-04), com os dados brutos (D15 da atividade 6.1): o documento sem máscara, o celular e o telefone separados,
/// e a situação guardada com a marca de excluída em campo próprio (RN-25). A formatação e a escolha do contato exibido ficam com a
/// interface (Etapa 08).
/// </summary>
public sealed record PessoaDaListagemDto
{
    /// <summary>Para as ações da listagem (RF-04): editar, excluir, consultar, restaurar e excluir definitivamente.</summary>
    public required Guid Id { get; init; }

    public required TipoPessoa Tipo { get; init; }

    /// <summary>Nome ou razão social.</summary>
    public required string Nome { get; init; }

    /// <summary>Apelido ou nome fantasia, exibido logo abaixo do nome quando informado.</summary>
    public string? NomeFantasia { get; init; }

    /// <summary>Só os dígitos (RN-14), ou null sem documento.</summary>
    public string? Documento { get; init; }

    public string? Celular { get; init; }

    public string? Telefone { get; init; }

    public required string Email { get; init; }

    /// <summary>A situação guardada, mesmo na pessoa excluída (RN-25).</summary>
    public required SituacaoPessoa Situacao { get; init; }

    public required bool Excluida { get; init; }
}
