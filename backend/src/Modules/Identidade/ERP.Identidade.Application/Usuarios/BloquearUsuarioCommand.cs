namespace ERP.Identidade.Application.Usuarios;

/// <summary>Pedido de bloqueio do usuário indicado pelo e-mail como digitado (RF-ID-04 e RN-ID-16).</summary>
public sealed record BloquearUsuarioCommand(string? Email);
