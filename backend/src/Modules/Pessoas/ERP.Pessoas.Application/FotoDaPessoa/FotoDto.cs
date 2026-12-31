using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Foto lida da pessoa (D19 da atividade 6.7): o tipo da imagem, que a Api traduz para o tipo MIME (D11), e os bytes guardados.</summary>
/// <remarks>Lida à parte da pessoa, pela rota da foto: a consulta da pessoa só diz se há foto (D4), sem os bytes.</remarks>
public sealed record FotoDto(TipoFoto Tipo, ReadOnlyMemory<byte> Conteudo);
