namespace ERP.Identidade.Domain;

/// <summary>Situação da empresa (RN-ID-03): só a ativa permite o acesso dos usuários. Sem membro 0, como o SituacaoPessoa do Cadastro de Pessoas.</summary>
public enum SituacaoEmpresa
{
    Ativa = 1,
    Suspensa = 2,
    Cancelada = 3,
}
