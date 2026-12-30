namespace ERP.Pessoas.Application.Alteracao;

/// <summary>Pedido de alteração da pessoa, com a versão lida pelo usuário (a rowversion em Base64, D8 da atividade 6.1) e o estado enviado.</summary>
public sealed record AlterarPessoaCommand(Guid Id, string Versao, DadosAlteracaoPessoa Dados);
