namespace ERP.Pessoas.Application.Listagem;

/// <summary>Opções do filtro de papel da listagem (RF-07 e D13 da atividade 6.1): aparecem só as pessoas que exercem o papel, sem retirada (RN-29), mesmo o vendedor inativo (RN-18).</summary>
/// <remarks>Sem "Todos os papéis": o parâmetro ausente vale todos, inclusive as pessoas sem papel, e o filtro guarda null.</remarks>
public enum PapelDaListagem
{
    Cliente = 1,

    Fornecedor = 2,

    Vendedor = 3,

    Transportadora = 4,

    Colaborador = 5,
}
