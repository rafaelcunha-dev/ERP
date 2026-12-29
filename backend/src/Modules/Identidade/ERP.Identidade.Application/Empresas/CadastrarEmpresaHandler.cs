using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Empresas;

/// <summary>Cadastra a empresa ativa e devolve o Id dela (RF-ID-04 e RN-ID-01 a RN-ID-03; D5 da atividade 5.8).</summary>
/// <remarks>Ordem: forma pelo domínio, depois a unicidade do CNPJ (CA-ID-11). O índice único é a última garantia contra dois cadastros simultâneos, sem tradução própria (D6).</remarks>
public sealed class CadastrarEmpresaHandler(IEmpresaRepository empresaRepository, IUnitOfWork unitOfWork)
{
    public async Task<Result<Guid>> ExecutarAsync(CadastrarEmpresaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Result<Empresa> cadastro = Empresa.Cadastrar(command.Cnpj, command.RazaoSocial);
        if (cadastro.IsFailure)
        {
            return Result<Guid>.Failure(cadastro.Errors);
        }

        Empresa empresa = cadastro.Value;
        if (await empresaRepository.ObterPorCnpjAsync(empresa.Cnpj, cancellationToken) is not null)
        {
            return Result<Guid>.Failure(ErrosDeCadastro.CnpjJaCadastrado);
        }

        empresaRepository.Adicionar(empresa);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Success(empresa.Id);
    }
}
