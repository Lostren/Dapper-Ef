using BenchmarkDotNet.Attributes;
using Dapper;
using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.Data.Sqlite;

namespace Loja.Benchmarks;

/// <summary>
/// H5: inserir 1.000 clientes, sempre numa cópia do banco, restaurada antes de cada iteração.
/// Fica numa classe separada porque o [IterationSetup] é desaconselhado em benchmarks rápidos
/// e força uma invocação por iteração; aqui cada invocação leva dezenas de milissegundos ou mais.
/// Poucas iterações porque a variante sem transação é lenta de propósito.
/// </summary>
[MemoryDiagnoser]
[SimpleJob(warmupCount: 2, iterationCount: 10)]
public class InsercaoBenchmarks
{
    private const int Quantidade = 1_000;

    private readonly ConfiguracaoBanco _copia =
        new(Path.Combine(Ambiente.Configuracao.Pasta, "insercao.db"));

    private string _connStringDaCopia = "";
    private ClienteRepositorioEf _ef = null!;
    private ClienteRepositorioDapper _dapper = null!;
    private List<Cliente> _novos = [];

    [IterationSetup]
    public void RestaurarBanco()
    {
        InicializadorBanco.Copiar(Ambiente.Configuracao, _copia);

        // Montados aqui, fora da medição.
        _connStringDaCopia = _copia.ConnString;
        _ef = new ClienteRepositorioEf(new LojaContextFactory(_copia));
        _dapper = new ClienteRepositorioDapper(_connStringDaCopia);

        _novos = Enumerable.Range(1, Quantidade)
            .Select(i => new Cliente { Nome = $"Novo {i:D4}", Email = $"novo{i:D4}@loja.com", Cidade = GeradorDeDados.CidadeDeExemplo })
            .ToList();
    }

    [Benchmark(Baseline = true)]
    public void DapperComTransacao() => _dapper.InserirLote(_novos);

    /// <summary>
    /// A armadilha fica aqui, onde é medida, e não no repositório (que só oferece o jeito certo):
    /// sem transação, cada INSERT vira uma transação própria.
    /// </summary>
    [Benchmark]
    public void DapperSemTransacao()
    {
        using var conn = new SqliteConnection(_connStringDaCopia);
        conn.Execute(SqlDapper.InserirCliente, _novos);
    }

    // No SQLite o EF também faz um INSERT por linha (o provider não agrupa comandos),
    // todos na transação implícita do SaveChanges. Ele ainda lê o Id gerado de cada linha,
    // trabalho que o Dapper não faz.
    [Benchmark]
    public void EfSaveChanges() => _ef.InserirLote(_novos);
}
