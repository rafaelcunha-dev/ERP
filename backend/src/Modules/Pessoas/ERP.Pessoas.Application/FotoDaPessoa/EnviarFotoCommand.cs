namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Pedido de envio ou troca da foto da pessoa (ADR 0007, seção 2), com os bytes que a Api leu até o limite (D6 da atividade 6.7); sem versão, porque a foto não muda a versão da pessoa (D7).</summary>
public sealed record EnviarFotoCommand(Guid PessoaId, byte[] Conteudo);
