using System.Linq.Expressions;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Persistence.Consultas;

/// <summary>Porta de leitura no PessoasDbContext: os filtros de empresa e de exclusão valem em todas as perguntas (ADR 0003 e ADR 0004).</summary>
internal sealed class PessoaConsultas(PessoasDbContext contexto) : IPessoaConsultas
{
    public Task<int> ContarAsync(FiltroDaListagem filtro, CancellationToken cancellationToken) =>
        DaListagem(filtro).CountAsync(cancellationToken);

    // Ordem do RF-09: o nome, pela collation sem acento, e o Id no desempate (decisões técnicas da Etapa 04).
    public async Task<IReadOnlyList<PessoaDaListagemDto>> ListarAsync(
        FiltroDaListagem filtro, int pular, int quantidade, CancellationToken cancellationToken) =>
        await DaListagem(filtro)
            .OrderBy(p => p.Nome)
            .ThenBy(p => p.Id)
            .Skip(pular)
            .Take(quantidade)
            .Select(p => new PessoaDaListagemDto
            {
                Id = p.Id,
                Tipo = p.Tipo,
                Nome = p.Nome,
                NomeFantasia = p.NomeFantasia,
                Documento = p.Documento == null ? null : p.Documento.Numero,
                Celular = p.Celular,
                Telefone = p.Telefone,
                Email = p.Email,
                Situacao = p.Situacao,
                Excluida = p.Excluida,
            })
            .ToListAsync(cancellationToken);

    // A pessoa excluída também é lida, só para leitura (RF-10): só o filtro de exclusão é desligado, e o de empresa continua (ADR 0003).
    // O endereço principal vem primeiro, e o resto das listas numa ordem fixa, porque a ordem de inclusão não é gravada.
    public async Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        LeituraDaPessoa? leitura = await contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .Where(p => p.Id == id)
            .Select(p => new LeituraDaPessoa(
                new PessoaDto
                {
                    Id = p.Id,
                    Versao = Convert.ToBase64String(EF.Property<byte[]>(p, PessoaConfiguration.RowVersionProperty)),
                    Excluida = p.Excluida,

                    // Subconsulta EXISTS na tabela da foto, sem os bytes (D4 e D23 da atividade 6.7; CA-E06-25).
                    TemFoto = contexto.Set<FotoPessoa>().Any(f => f.Id == p.Id),
                    Tipo = p.Tipo,
                    Nome = p.Nome,
                    NomeFantasia = p.NomeFantasia,
                    RgInscricaoEstadual = p.RgInscricaoEstadual,
                    IsentoInscricaoEstadual = p.IsentoInscricaoEstadual,
                    DataNascimentoFundacao = p.DataNascimentoFundacao,
                    Email = p.Email,
                    Celular = p.Celular,
                    Telefone = p.Telefone,
                    Observacoes = p.Observacoes,
                    Responsavel = p.Responsavel,
                    IndicadorContribuinte = p.IndicadorContribuinte,
                    ConsumidorFinal = p.ConsumidorFinal,
                    InscricaoMunicipal = p.InscricaoMunicipal,
                    InscricaoSuframa = p.InscricaoSuframa,
                    EmailNotaFiscal = p.EmailNotaFiscal,
                    IdEstrangeiro = p.IdEstrangeiro,
                    Documento = p.Documento == null ? null : p.Documento.Numero,
                    Situacao = p.Situacao,
                    Cliente = p.Cliente == null
                        ? null
                        : new ClienteDto(
                            p.Cliente.LimiteCredito,
                            p.Cliente.DescontoFixo,
                            p.Cliente.CondicaoPagamentoId,
                            p.Cliente.BloqueioAutomaticoAtraso,
                            p.Cliente.VendedorResponsavelId),
                    Fornecedor = p.Fornecedor == null
                        ? null
                        : new FornecedorDto(
                            p.Fornecedor.PrazoEntregaDias,
                            p.Fornecedor.PedidoMinimo,
                            p.Fornecedor.FretePadrao,
                            p.Fornecedor.ChavePix),
                    Vendedor = p.Vendedor == null
                        ? null
                        : new VendedorDto(
                            p.Vendedor.Codigo,
                            p.Vendedor.NomeExibicao,
                            p.Vendedor.ComissaoPadrao,
                            p.Vendedor.MetaMensal,
                            p.Vendedor.Ativo,
                            p.Vendedor.DataAdmissao,
                            p.Vendedor.DataInativacao),
                    Transportadora = p.Transportadora == null
                        ? null
                        : new TransportadoraDto(p.Transportadora.ContatoResponsavel, p.Transportadora.SiteRastreio),
                    Colaborador = p.Colaborador == null
                        ? null
                        : new ColaboradorDto(p.Colaborador.Cargo, p.Colaborador.Salario, p.Colaborador.DataAdmissao),
                    Enderecos = p.Enderecos
                        .OrderByDescending(e => e.Principal)
                        .ThenBy(e => e.Id)
                        .Select(e => new EnderecoDto(
                            e.Id, e.NomeLocal, e.Cep, e.Logradouro, e.Numero, e.Complemento,
                            e.Bairro, e.Cidade, e.Uf, e.CodigoIbge, e.Principal))
                        .ToList(),
                    Contatos = p.Contatos
                        .OrderBy(c => c.Id)
                        .Select(c => new ContatoDto(c.Id, c.Nome, c.Departamento, c.Email, c.Celular, c.Telefone))
                        .ToList(),
                    PapeisRetirados = new PapeisDto(),
                },
                p.Cliente != null && p.Cliente.Retirado,
                p.Fornecedor != null && p.Fornecedor.Retirado,
                p.Vendedor != null && p.Vendedor.Retirado,
                p.Transportadora != null && p.Transportadora.Retirado,
                p.Colaborador != null && p.Colaborador.Retirado))
            .AsSingleQuery()
            .SingleOrDefaultAsync(cancellationToken);

        return leitura?.ComOsPapeisRetiradosSeparados();
    }

    // A única consulta que seleciona os bytes (D5 da atividade 6.7). A foto só tem o filtro de empresa, e por isso a da pessoa
    // excluída também é lida (D3), sem desligar filtro nenhum.
    public Task<FotoDto?> ObterFotoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        contexto.Set<FotoPessoa>()
            .Where(f => f.Id == pessoaId)
            .Select(f => new FotoDto(f.Foto.Tipo, f.Foto.Conteudo))
            .SingleOrDefaultAsync(cancellationToken);

    // A pessoa excluída também existe (RF-10): só o filtro de exclusão é desligado, e o de empresa continua (ADR 0003).
    public Task<bool> PessoaExisteAsync(Guid id, CancellationToken cancellationToken) =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .AnyAsync(p => p.Id == id, cancellationToken);

    // A comparação sem diferença de caixa vem da collation da coluna (D7 da atividade 4.7).
    public Task<bool> EmailEmUsoAsync(string email, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
        OutrasPessoas(pessoaIgnoradaId).AnyAsync(p => p.Email == email, cancellationToken);

    public Task<bool> DocumentoEmUsoAsync(string documento, Guid? pessoaIgnoradaId, CancellationToken cancellationToken)
    {
        Documento procurado = PessoaConfiguration.DocumentoDoNumero(documento);
        return OutrasPessoas(pessoaIgnoradaId).AnyAsync(p => p.Documento == procurado, cancellationToken);
    }

    // O vendedor inativo e a pessoa bloqueada continuam reservando o código (CA-130 e CA-289).
    public Task<bool> CodigoVendedorEmUsoAsync(string codigo, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
        OutrasPessoas(pessoaIgnoradaId).AnyAsync(
            p => p.Vendedor != null && !p.Vendedor.Retirado && p.Vendedor.Codigo == codigo,
            cancellationToken);

    public Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        contexto.Pessoas.AnyAsync(
            p => p.Id == pessoaId
                && p.Situacao == SituacaoPessoa.Ativa
                && p.Vendedor != null
                && !p.Vendedor.Retirado
                && p.Vendedor.Ativo,
            cancellationToken);

    // A pessoa bloqueada conta (CA-350), a excluída e o papel retirado não, e o vínculo guardado deles continua (CA-360).
    public Task<bool> PossuiOutrosClientesVinculadosAsync(Guid vendedorId, CancellationToken cancellationToken) =>
        contexto.Pessoas.AnyAsync(
            p => p.Id != vendedorId
                && p.Cliente != null
                && !p.Cliente.Retirado
                && p.Cliente.VendedorResponsavelId == vendedorId,
            cancellationToken);

    // O vendedor inativo e a pessoa bloqueada continuam exercendo o papel (CA-363); a excluída não é vista pelo filtro (CA-362).
    public Task<bool> VendedorExercePapelAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        contexto.Pessoas.AnyAsync(
            p => p.Id == pessoaId && p.Vendedor != null && !p.Vendedor.Retirado,
            cancellationToken);

    // Só o filtro de exclusão é desligado: o cliente excluído também guarda o vínculo (RN-28); o de empresa continua (ADR 0003).
    public Task<bool> PossuiClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken) =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .AnyAsync(ComVinculoGuardado(vendedorId), cancellationToken);

    /// <summary>Outra pessoa, excluída ou com o papel Cliente retirado, que guarda o vendedor como responsável (RN-28); a própria pessoa não conta. Usada também pelo repositório, na exclusão definitiva.</summary>
    internal static Expression<Func<Pessoa, bool>> ComVinculoGuardado(Guid vendedorId) =>
        p => p.Id != vendedorId
            && p.Cliente != null
            && p.Cliente.VendedorResponsavelId == vendedorId
            && (p.Excluida || p.Cliente.Retirado);

    // Situação, papel e busca juntos (RF-06 e RF-07, "Combinação"); o filtro de empresa vale sempre (ADR 0003).
    private IQueryable<Pessoa> DaListagem(FiltroDaListagem filtro)
    {
        // A excluída só aparece em Excluidas, qualquer que seja a situação guardada (RN-25): só aí o filtro de exclusão é desligado.
        IQueryable<Pessoa> pessoas = filtro.Situacao switch
        {
            SituacaoDaListagem.Todas => contexto.Pessoas,
            SituacaoDaListagem.Ativas => contexto.Pessoas.Where(p => p.Situacao == SituacaoPessoa.Ativa),
            SituacaoDaListagem.Bloqueadas => contexto.Pessoas.Where(p => p.Situacao == SituacaoPessoa.Bloqueada),
            SituacaoDaListagem.Excluidas => contexto.Pessoas
                .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
                .Where(p => p.Excluida),
            _ => throw new ArgumentOutOfRangeException(nameof(filtro), filtro.Situacao, "Situação da listagem sem filtro definido."),
        };

        // O papel retirado não conta (RN-29); o vendedor inativo conta (RN-18); na excluída, vale o papel de quando foi excluída (RN-26).
        pessoas = filtro.Papel switch
        {
            null => pessoas,
            PapelDaListagem.Cliente => pessoas.Where(p => p.Cliente != null && !p.Cliente.Retirado),
            PapelDaListagem.Fornecedor => pessoas.Where(p => p.Fornecedor != null && !p.Fornecedor.Retirado),
            PapelDaListagem.Vendedor => pessoas.Where(p => p.Vendedor != null && !p.Vendedor.Retirado),
            PapelDaListagem.Transportadora => pessoas.Where(p => p.Transportadora != null && !p.Transportadora.Retirado),
            PapelDaListagem.Colaborador => pessoas.Where(p => p.Colaborador != null && !p.Colaborador.Retirado),
            _ => throw new ArgumentOutOfRangeException(nameof(filtro), filtro.Papel, "Papel da listagem sem filtro definido."),
        };

        if (filtro.Termo is not { } termo)
        {
            return pessoas;
        }

        // O termo inteiro, em qualquer parte do nome ou do apelido, no texto de busca já normalizado, com comparação binária (RF-06;
        // D41 a D43 da atividade 6.10); o documento só entra com o termo sem a máscara e só de dígitos (RN-14; D36).
        string texto = termo.Texto;
        if (termo.Documento is not { } documento)
        {
            return pessoas.Where(p => p.TextoDeBusca.Contains(texto));
        }

        // A conversão dupla faz o EF Core ler a coluna do documento como o texto guardado, sem o conversor (risco técnico do passo 5.5).
        return pessoas.Where(p =>
            p.TextoDeBusca.Contains(texto)
            || (p.Documento != null && ((string)(object)p.Documento).Contains(documento)));
    }

    // Na alteração, a própria pessoa não conta (RN-24); o filtro só entra no SQL quando há id.
    private IQueryable<Pessoa> OutrasPessoas(Guid? pessoaIgnoradaId) =>
        pessoaIgnoradaId is { } id ? contexto.Pessoas.Where(p => p.Id != id) : contexto.Pessoas;

    // O papel retirado aparece como não exercido, e os dados guardados vão para os PapeisRetirados (RF-10 e RN-29).
    private sealed record LeituraDaPessoa(
        PessoaDto Pessoa,
        bool ClienteRetirado,
        bool FornecedorRetirado,
        bool VendedorRetirado,
        bool TransportadoraRetirada,
        bool ColaboradorRetirado)
    {
        public PessoaDto ComOsPapeisRetiradosSeparados() => Pessoa with
        {
            Cliente = ClienteRetirado ? null : Pessoa.Cliente,
            Fornecedor = FornecedorRetirado ? null : Pessoa.Fornecedor,
            Vendedor = VendedorRetirado ? null : Pessoa.Vendedor,
            Transportadora = TransportadoraRetirada ? null : Pessoa.Transportadora,
            Colaborador = ColaboradorRetirado ? null : Pessoa.Colaborador,
            PapeisRetirados = new PapeisDto
            {
                Cliente = ClienteRetirado ? Pessoa.Cliente : null,
                Fornecedor = FornecedorRetirado ? Pessoa.Fornecedor : null,
                Vendedor = VendedorRetirado ? Pessoa.Vendedor : null,
                Transportadora = TransportadoraRetirada ? Pessoa.Transportadora : null,
                Colaborador = ColaboradorRetirado ? Pessoa.Colaborador : null,
            },
        };
    }
}
