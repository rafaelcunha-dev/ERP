using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Base dos papéis da Pessoa (RN-15): a retirada é lógica e os dados do papel ficam guardados (RN-29).</summary>
public abstract class Papel : Entity
{
    /// <summary>Verdadeiro quando o papel foi retirado: a pessoa não o exerce, mas os dados continuam guardados (RN-29).</summary>
    public bool Retirado { get; private set; }

    // Só a Pessoa, raiz do agregado, retira e reinclui um papel, depois de aplicar as regras de cada operação.
    internal void Retirar()
    {
        Retirado = true;
    }

    internal void Reincluir()
    {
        Retirado = false;
    }
}
