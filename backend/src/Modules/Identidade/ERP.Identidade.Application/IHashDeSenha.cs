using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Hash de senha (ADR 0005, seção 3): a senha nunca é guardada, só o hash.</summary>
public interface IHashDeSenha
{
    /// <summary>Gera o hash da senha já validada; duas chamadas com a mesma senha dão hashes diferentes.</summary>
    string Gerar(Senha senha);

    /// <summary>Confere o texto digitado, exatamente como veio, com o hash guardado (D4 da atividade 5.6).</summary>
    /// <remarks>Recebe o texto, e não a <see cref="Senha"/>: no login, uma senha fora das regras de tamanho é só uma senha que não confere.</remarks>
    bool Conferir(string senhaDigitada, string hash);

    /// <summary>Faz o trabalho de uma conferência, com o mesmo custo, quando o e-mail não existe; nunca confere (RN-ID-09 e CA-ID-53).</summary>
    /// <remarks>Sem ela, a recusa por e-mail inexistente seria mais rápida e revelaria quais e-mails estão cadastrados (D13 da atividade 5.6).</remarks>
    void SimularConferencia(string senhaDigitada);
}
