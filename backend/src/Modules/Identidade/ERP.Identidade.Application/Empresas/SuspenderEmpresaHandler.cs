using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Empresas;

/// <summary>Suspende a empresa ativa indicada pelo CNPJ (RF-ID-04 e RN-ID-15; D5 da atividade 5.8).</summary>
/// <remarks>Ordem: forma do CNPJ, empresa encontrada e regra de situação do domínio; nenhuma recusa grava.</remarks>
public sealed class SuspenderEmpresaHandler(IEmpresaRepository empresaRepository, IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecutarAsync(SuspenderEmpresaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Result<Cnpj> cnpj = Cnpj.Criar(command.Cnpj);
        if (cnpj.IsFailure)
        {
            return Result.Failure(cnpj.Errors);
        }

        Empresa? empresa = await empresaRepository.ObterPorCnpjAsync(cnpj.Value, cancellationToken);
        if (empresa is null)
        {
            return Result.Failure(ErrosDeCadastro.EmpresaNaoEncontrada);
        }

        Result suspensao = empresa.Suspender();
        if (suspensao.IsFailure)
        {
            return suspensao;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return suspensao;
    }
}
