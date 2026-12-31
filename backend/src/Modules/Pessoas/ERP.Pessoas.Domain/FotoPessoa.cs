using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Foto guardada de uma pessoa (RN-08 e ADR 0007), fora do agregado da pessoa, para que ler a pessoa não carregue os bytes; o Id é o da pessoa, e cada pessoa tem no máximo uma foto.</summary>
public sealed class FotoPessoa : Entity, ITenantOwned
{
    private FotoPessoa(Guid pessoaId, Foto foto)
        : base(pessoaId) => Foto = foto;

    // Para o EF Core, que preenche o Id e a Foto ao ler do banco.
    private FotoPessoa() => Foto = null!;

    public Foto Foto { get; private set; }

    /// <exception cref="ArgumentException">Id da pessoa vazio.</exception>
    /// <exception cref="ArgumentNullException">Foto nula.</exception>
    public static FotoPessoa Criar(Guid pessoaId, Foto foto)
    {
        ArgumentNullException.ThrowIfNull(foto);

        return new FotoPessoa(pessoaId, foto);
    }

    /// <summary>Substitui a foto guardada pela nova, já verificada (RN-08).</summary>
    /// <exception cref="ArgumentNullException">Foto nula.</exception>
    public void Trocar(Foto foto)
    {
        ArgumentNullException.ThrowIfNull(foto);

        Foto = foto;
    }
}
