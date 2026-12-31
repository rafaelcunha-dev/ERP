using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application;

/// <summary>Consultas que o cadastro e a alteração fazem antes do domínio (RN-24): as respostas vão para o domínio, que cria as recusas (D18 da atividade 6.4).</summary>
internal static class VerificacoesNoBanco
{
    // Um valor nulo não foi informado ou já foi recusado por outra regra do campo, e não é consultado (RN-14 e CA-279).
    public static async Task<VerificacoesDoCadastro> VerificarUnicidadeAsync(
        this IPessoaConsultas pessoaConsultas, ValoresUnicos valores, Guid? pessoaIgnoradaId,
        CancellationToken cancellationToken) =>
        new(
            EmailEmUso: valores.Email is not null
                && await pessoaConsultas.EmailEmUsoAsync(valores.Email, pessoaIgnoradaId, cancellationToken),
            DocumentoEmUso: valores.Documento is not null
                && await pessoaConsultas.DocumentoEmUsoAsync(valores.Documento, pessoaIgnoradaId, cancellationToken),
            CodigoVendedorEmUso: valores.CodigoVendedor is not null
                && await pessoaConsultas.CodigoVendedorEmUsoAsync(
                    valores.CodigoVendedor, pessoaIgnoradaId, cancellationToken));

    // A aptidão do vendedor é a resposta da consulta, nunca a do pedido (RN-16); sem indicação, não há consulta (CA-94).
    // Manter o vendedor guardado e a autoindicação são decididos pelo domínio (CA-344 e CA-95).
    // O vínculo novo protege a pessoa vendedora antes da consulta (D23 e D24 da atividade 6.5): quem a retirar ou excluir depois da
    // proteção faz esta gravação falhar. O vendedor já vinculado e a própria pessoa não são protegidos: o vínculo já está gravado.
    public static async Task<DadosCliente?> ComAptidaoDoVendedorAsync(
        this IPessoaConsultas pessoaConsultas, IPessoaRepository pessoaRepository, DadosCliente? cliente,
        IReadOnlyCollection<Guid> jaVinculados, CancellationToken cancellationToken)
    {
        if (cliente is null)
        {
            return null;
        }

        if (cliente.VendedorResponsavelId is Guid novo && !jaVinculados.Contains(novo))
        {
            await pessoaRepository.ProtegerVendedorAsync(novo, cancellationToken);
        }

        bool apto = cliente.VendedorResponsavelId is Guid vendedorId
            && await pessoaConsultas.VendedorAptoAsync(vendedorId, cancellationToken);
        return cliente with { VendedorResponsavelApto = apto };
    }

    // Outra operação gravou o valor depois da consulta (RNF-03 e CA-449): o domínio cria a mesma recusa de sem a corrida (D22 da atividade 6.4).
    public static VerificacoesDoCadastro ComOValorEmUso(this VerificacoesDoCadastro verificacoes, ValorUnico valor) =>
        valor switch
        {
            ValorUnico.Email => verificacoes with { EmailEmUso = true },
            ValorUnico.Documento => verificacoes with { DocumentoEmUso = true },
            ValorUnico.CodigoVendedor => verificacoes with { CodigoVendedorEmUso = true },
            _ => throw new ArgumentOutOfRangeException(nameof(valor), valor, "Valor único desconhecido."),
        };
}
