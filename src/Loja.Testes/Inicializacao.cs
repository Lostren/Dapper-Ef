using Loja.Dados.EF;

// Os testes usam o mesmo arquivo de banco e um deles troca a cultura da thread:
// rodar em sequência evita interferência entre eles.
[assembly: DoNotParallelize]

namespace Loja.Testes;

/// <summary>Prepara o banco uma vez, antes de todos os testes.</summary>
[TestClass]
public static class Inicializacao
{
    [AssemblyInitialize]
    public static void PrepararBanco(TestContext _) => InicializadorBanco.Preparar(ConfiguracaoBanco.Padrao);
}
