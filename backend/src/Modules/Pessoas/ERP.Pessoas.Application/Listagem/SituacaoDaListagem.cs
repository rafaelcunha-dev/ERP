namespace ERP.Pessoas.Application.Listagem;

/// <summary>Opções do filtro de situação da listagem (RF-05 e D13 da atividade 6.1). A pessoa excluída só aparece em Excluidas, qualquer que seja a situação guardada (RN-25).</summary>
/// <remarks>Sem membro 0, como as opções do domínio: o filtro ausente vale Todas, e quem decide é o handler.</remarks>
public enum SituacaoDaListagem
{
    /// <summary>Ativas e bloqueadas, sem as excluídas: o padrão (CA-383).</summary>
    Todas = 1,

    Ativas = 2,

    Bloqueadas = 3,

    /// <summary>Só as excluídas, ativas ou bloqueadas quando foram excluídas.</summary>
    Excluidas = 4,
}
