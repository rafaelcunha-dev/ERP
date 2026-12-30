using ERP.Pessoas.Application.Cadastro;
using ERP.Pessoas.Application.Consulta;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>Registro no DI dos casos de uso do Cadastro de Pessoas e de tudo o que eles usam (passo 6c da D12): uma dependência sem registro aparece aqui, antes dos endpoints.</summary>
public class RegistroDoCadastroDePessoasTests(ApiDeTeste api)
{
    [Fact]
    public void Os_handlers_do_cadastro_e_da_consulta_sao_resolvidos_num_escopo()
    {
        using IServiceScope escopo = api.Services.CreateScope();

        Assert.NotNull(escopo.ServiceProvider.GetRequiredService<CadastrarPessoaHandler>());
        Assert.NotNull(escopo.ServiceProvider.GetRequiredService<ObterPessoaPorIdHandler>());
    }
}
