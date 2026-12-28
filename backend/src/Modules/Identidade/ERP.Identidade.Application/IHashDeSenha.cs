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
}
