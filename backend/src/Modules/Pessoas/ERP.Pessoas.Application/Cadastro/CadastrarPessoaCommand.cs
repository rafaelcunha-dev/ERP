using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Cadastro;

/// <summary>Pedido de cadastro de uma pessoa, com os dados como chegaram; a aptidão do vendedor informada é ignorada (RN-16).</summary>
public sealed record CadastrarPessoaCommand(DadosCadastroPessoa Dados);
