namespace ERP.Pessoas.Domain;

/// <summary>Formato da foto da pessoa (RN-08), reconhecido pela assinatura do conteúdo (ADR 0007, seção 3). Sem membro 0: toda foto criada tem um dos três formatos.</summary>
public enum TipoFoto
{
    Png = 1,

    /// <summary>Extensões .jpg e .jpeg: o conteúdo é o mesmo.</summary>
    Jpeg = 2,

    Webp = 3,
}
