using Loja.Benchmarks;

namespace Loja.Testes;

/// <summary>
/// Uma comparação de desempenho só vale se todas as variantes devolverem o mesmo conteúdo.
/// Aqui cada método de benchmark é chamado uma vez, como um método comum.
/// </summary>
[TestClass]
public class VariantesDoBenchmarkTests
{
    [TestMethod]
    public void BuscaPorId_variantes_devolvem_o_mesmo()
    {
        var benchmark = new BuscaPorIdBenchmarks();

        var esperado = benchmark.Dapper();
        var padrao = benchmark.EfPadrao();
        var semRastreamento = benchmark.EfSemRastreamento();
        Assert.IsNotNull(esperado);
        Assert.IsNotNull(padrao);
        Assert.IsNotNull(semRastreamento);
        Assert.AreEqual(Comparar.Linha(esperado), Comparar.Linha(padrao));
        Assert.AreEqual(Comparar.Linha(esperado), Comparar.Linha(semRastreamento));

        var resumoDapper = benchmark.DapperResumo();
        var resumoEf = benchmark.EfSqlQuery();
        Assert.IsNotNull(resumoDapper);
        Assert.IsNotNull(resumoEf);
        CollectionAssert.AreEqual(Comparar.Resumos([resumoDapper]), Comparar.Resumos([resumoEf]));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(100)]
    public void Listagem_variantes_devolvem_o_mesmo(int quantidade)
    {
        var benchmark = new ListagemBenchmarks { Quantidade = quantidade };

        var completos = Comparar.Linhas(benchmark.Dapper());
        Assert.AreEqual(quantidade, completos.Count);
        CollectionAssert.AreEqual(completos, Comparar.Linhas(benchmark.EfPadrao()));

        var resumos = Comparar.Resumos(benchmark.DapperResumo());
        CollectionAssert.AreEqual(resumos, Comparar.Resumos(benchmark.EfSemRastreamentoComProjecao()));
        CollectionAssert.AreEqual(resumos, Comparar.Resumos(benchmark.EfSqlQuery()));
    }

    [TestMethod]
    public void Relacionamento_variantes_devolvem_o_mesmo()
    {
        var benchmark = new RelacionamentoBenchmarks();

        var dapper = benchmark.DapperMultiMapping();
        var include = benchmark.EfInclude();
        var semRastreamento = benchmark.EfIncludeSemRastreamento();

        CollectionAssert.AreEqual(Comparar.Linhas(dapper), Comparar.Linhas(include));
        CollectionAssert.AreEqual(Comparar.Pedidos(dapper), Comparar.Pedidos(include));
        CollectionAssert.AreEqual(Comparar.Pedidos(dapper), Comparar.Pedidos(semRastreamento));
    }
}
