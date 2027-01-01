namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Pedido de remoção da foto da pessoa (ADR 0007, seção 4), aceito também sem foto (D2 da atividade 6.7); sem versão, porque a foto não muda a versão da pessoa (D7).</summary>
public sealed record RemoverFotoCommand(Guid PessoaId);
