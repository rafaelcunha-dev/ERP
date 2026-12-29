namespace ERP.Identidade.Domain;

/// <summary>Situação do usuário (RN-ID-08): só o ativo tem acesso. Sem membro 0, como o SituacaoPessoa do Cadastro de Pessoas.</summary>
public enum SituacaoUsuario
{
    Ativo = 1,
    Bloqueado = 2,
}
