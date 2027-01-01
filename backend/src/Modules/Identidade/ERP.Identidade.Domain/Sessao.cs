using ERP.SharedKernel;

namespace ERP.Identidade.Domain;

/// <summary>Sessão aberta por um login (RN-ID-11): vale 12 horas desde a abertura, renova trocando o token de renovação (RF-ID-02) e é encerrada pela saída (RF-ID-03), pela redefinição de senha (RN-ID-17) ou pelo reúso de um token já trocado (RN-ID-12).</summary>
/// <remarks>Guarda só os hashes dos tokens de renovação, nunca o valor que o cliente apresenta (ADR 0005, seção 6); o instante atual e os hashes chegam como parâmetro (D3 e D6 da atividade 5.4).</remarks>
public sealed class Sessao : Entity
{
    private static readonly TimeSpan _duracao = TimeSpan.FromHours(12);

    /// <summary>Recusa da renovação (RN-ID-13): o mesmo erro para o token desconhecido, trocado, vencido ou de sessão encerrada.</summary>
    public static readonly Error ErroEncerrada =
        new("Sessao.Encerrada", "Sessão encerrada. Entre novamente.", ErrorType.Unauthorized);

    // Hashes dos tokens já trocados nesta sessão: até 48 em 12 horas (D6); persistidos na 5.5.
    private readonly List<string> _hashesTrocados = [];

    private Sessao(Guid usuarioId, string hashDoTokenVigente, DateTimeOffset abertaEm)
    {
        UsuarioId = usuarioId;
        AbertaEm = abertaEm;
        HashDoTokenVigente = hashDoTokenVigente;
    }

    public Guid UsuarioId { get; }

    /// <summary>Instante do login que abriu a sessão.</summary>
    public DateTimeOffset AbertaEm { get; }

    /// <summary>Fim da sessão, 12 horas depois do login; a renovação não o estende (RN-ID-11).</summary>
    public DateTimeOffset ExpiraEm => AbertaEm + _duracao;

    /// <summary>Hash do único token de renovação que ainda renova a sessão.</summary>
    public string HashDoTokenVigente { get; private set; }

    public bool Encerrada { get; private set; }

    /// <summary>Abre a sessão do login (RN-ID-11); as verificações do login (RN-ID-09 e RN-ID-10) são do caso de uso.</summary>
    /// <param name="usuario">Usuário do login.</param>
    /// <param name="hashDoToken">Hash do primeiro token de renovação.</param>
    /// <param name="agora">Instante do login.</param>
    /// <exception cref="ArgumentNullException">Usuário nulo.</exception>
    /// <exception cref="ArgumentException">Hash vazio ou só de espaços.</exception>
    public static Sessao Abrir(Usuario usuario, string hashDoToken, DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashDoToken);

        return new Sessao(usuario.Id, hashDoToken, agora);
    }

    /// <summary>Troca o token vigente pelo novo (RF-ID-02); recusa a sessão encerrada ou vencida e o token que não é o vigente, e encerra a sessão quando o token já foi trocado (RN-ID-12 e RN-ID-13).</summary>
    /// <param name="hashApresentado">Hash do token de renovação apresentado.</param>
    /// <param name="hashNovo">Hash do novo token de renovação.</param>
    /// <param name="agora">Instante da renovação.</param>
    /// <exception cref="ArgumentException">Hash vazio ou só de espaços.</exception>
    public Result Renovar(string hashApresentado, string hashNovo, DateTimeOffset agora)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hashApresentado);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashNovo);

        if (Encerrada || agora >= ExpiraEm)
        {
            return Result.Failure(ErroEncerrada);
        }

        if (_hashesTrocados.Contains(hashApresentado))
        {
            Encerrar();
            return Result.Failure(ErroEncerrada);
        }

        if (hashApresentado != HashDoTokenVigente)
        {
            return Result.Failure(ErroEncerrada);
        }

        _hashesTrocados.Add(HashDoTokenVigente);
        HashDoTokenVigente = hashNovo;
        return Result.Success();
    }

    /// <summary>Encerra a sessão: o token vigente deixa de renovar (RF-ID-03 e RN-ID-17); encerrar de novo não muda nada.</summary>
    public void Encerrar() => Encerrada = true;
}
