using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Dominio;

namespace Loja.Testes;

/// <summary>
/// EF Core e Dapper precisam devolver exatamente o mesmo conteúdo. Os testes usam só a
/// interface <see cref="IClienteRepositorio"/>: é aqui que se verifica que uma implementação
/// pode substituir a outra em tudo o que o contrato promete (substituição de Liskov).
/// O teste de inserção também documenta a única diferença conhecida, que está fora do
/// contrato: só o EF preenche o Id dos objetos inseridos.
/// </summary>
[TestClass]
public class EquivalenciaTests
{
    private readonly IClienteRepositorio _ef;
    private readonly IClienteRepositorio _dapper;

    public EquivalenciaTests()
    {
        var configuracao = ConfiguracaoBanco.Padrao;
        _ef = new ClienteRepositorioEf(new LojaContextFactory(configuracao));
        _dapper = new ClienteRepositorioDapper(configuracao.ConnString);
    }

    [TestMethod]
    public void ObterPorId_devolve_o_mesmo_cliente()
    {
        var viaEf = _ef.ObterPorId(GeradorDeDados.IdDeExemplo);
        var viaDapper = _dapper.ObterPorId(GeradorDeDados.IdDeExemplo);

        Assert.IsNotNull(viaEf);
        Assert.IsNotNull(viaDapper);
        Assert.AreEqual(Comparar.Linha(viaEf), Comparar.Linha(viaDapper));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(100)]
    [DataRow(1_000)]
    public void Listar_devolve_os_mesmos_clientes(int quantidade)
    {
        var viaEf = _ef.Listar(quantidade);
        var viaDapper = _dapper.Listar(quantidade);

        Assert.AreEqual(quantidade, viaEf.Count);
        CollectionAssert.AreEqual(Comparar.Linhas(viaEf), Comparar.Linhas(viaDapper));
    }

    [TestMethod]
    public void ListarComPedidos_devolve_os_mesmos_clientes_e_pedidos()
    {
        var viaEf = _ef.ListarComPedidos(GeradorDeDados.CidadeDeExemplo);
        var viaDapper = _dapper.ListarComPedidos(GeradorDeDados.CidadeDeExemplo);

        Assert.IsTrue(viaEf.Count > 0, "A cidade deveria ter clientes.");
        CollectionAssert.AreEqual(Comparar.Linhas(viaEf), Comparar.Linhas(viaDapper));
        CollectionAssert.AreEqual(Comparar.Pedidos(viaEf), Comparar.Pedidos(viaDapper));
    }

    [TestMethod]
    public void AtualizarEmail_tem_o_mesmo_efeito_nos_dois_lados()
    {
        const int id = GeradorDeDados.IdDeExemplo;
        var original = _ef.ObterPorId(id)?.Email;

        try
        {
            _ef.AtualizarEmail(id, "via.ef@teste.com");
            Assert.AreEqual("via.ef@teste.com", _dapper.ObterPorId(id)?.Email);

            _dapper.AtualizarEmail(id, "via.dapper@teste.com");
            Assert.AreEqual("via.dapper@teste.com", _ef.ObterPorId(id)?.Email);
        }
        finally
        {
            // Devolve o valor original, para os outros testes e a tela WPF não dependerem da ordem.
            _dapper.AtualizarEmail(id, original);
        }
    }

    [TestMethod]
    public void InserirLote_grava_nos_dois_lados_e_so_o_EF_preenche_o_Id()
    {
        // Numa cópia, para não alterar o banco usado pelos outros testes e pelos benchmarks.
        var copia = new ConfiguracaoBanco(Path.Combine(Path.GetTempPath(), $"loja-teste-{Guid.NewGuid():N}.db"));

        try
        {
            InicializadorBanco.Copiar(ConfiguracaoBanco.Padrao, copia);

            IClienteRepositorio ef = new ClienteRepositorioEf(new LojaContextFactory(copia));
            IClienteRepositorio dapper = new ClienteRepositorioDapper(copia.ConnString);
            var antes = ef.Listar(int.MaxValue).Count;

            var viaEf = NovosClientes("ef", 10);
            var viaDapper = NovosClientes("dapper", 10);
            ef.InserirLote(viaEf);
            dapper.InserirLote(viaDapper);

            Assert.AreEqual(antes + 20, dapper.Listar(int.MaxValue).Count);
            Assert.IsTrue(viaEf.All(c => c.Id > 0), "O EF preenche o Id gerado pelo banco.");
            Assert.IsTrue(viaDapper.All(c => c.Id == 0), "O Dapper não lê o Id gerado.");
        }
        finally
        {
            InicializadorBanco.Apagar(copia);
        }
    }

    private static List<Cliente> NovosClientes(string origem, int quantidade) =>
        Enumerable.Range(1, quantidade)
            .Select(i => new Cliente
            {
                Nome = $"Teste {origem} {i}",
                Email = $"{origem}{i}@teste.com",
                Cidade = GeradorDeDados.CidadeDeExemplo
            })
            .ToList();
}
