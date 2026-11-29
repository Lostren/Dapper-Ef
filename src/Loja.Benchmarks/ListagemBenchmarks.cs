using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Dapper;
using Loja.Dados.Dapper;
using Loja.Dominio;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Loja.Benchmarks;

/// <summary>
/// Listar com volumes diferentes. H2 (EF padrão contra EF sem rastreamento e com projeção)
/// compara métodos de categorias diferentes: a razão é calculada à mão a partir da tabela.
/// H3 e H4 usam a linha de base da categoria "tres colunas".
/// </summary>
[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
public class ListagemBenchmarks
{
    // Mesmos nomes de categoria da BuscaPorIdBenchmarks, para o gráfico do slide 10.
    private const string Completo = "cliente completo";
    private const string Resumo = "tres colunas";

    [Params(1, 100, 10_000)]
    public int Quantidade { get; set; }

    [Benchmark(Baseline = true), BenchmarkCategory(Completo)]
    public List<Cliente> Dapper()
    {
        using var conn = new SqliteConnection(Ambiente.ConnString);
        return conn.Query<Cliente>(SqlDapper.ListarClientes, new { quantidade = Quantidade }).AsList();
    }

    [Benchmark, BenchmarkCategory(Completo)]
    public List<Cliente> EfPadrao()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Clientes.OrderBy(c => c.Id).Take(Quantidade).ToList();
    }

    [Benchmark(Baseline = true), BenchmarkCategory(Resumo)]
    public List<ClienteResumo> DapperResumo()
    {
        using var conn = new SqliteConnection(Ambiente.ConnString);
        return conn.Query<ClienteResumo>(SqlDapper.ListarResumos, new { quantidade = Quantidade }).AsList();
    }

    // H2 mede os dois efeitos juntos (sem rastreamento E só as colunas necessárias)
    // e não separa quanto vem de cada um.
    [Benchmark, BenchmarkCategory(Resumo)]
    public List<ClienteResumo> EfSemRastreamentoComProjecao()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Clientes
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Take(Quantidade)
            .Select(c => new ClienteResumo { Id = c.Id, Nome = c.Nome, Cidade = c.Cidade })
            .ToList();
    }

    // Mesmo SQL de SqlDapper.ListarResumos, com a string interpolada (forma segura).
    [Benchmark, BenchmarkCategory(Resumo)]
    public List<ClienteResumo> EfSqlQuery()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Database
            .SqlQuery<ClienteResumo>($"SELECT Id, Nome, Cidade FROM Clientes ORDER BY Id LIMIT {Quantidade}")
            .ToList();
    }
}
