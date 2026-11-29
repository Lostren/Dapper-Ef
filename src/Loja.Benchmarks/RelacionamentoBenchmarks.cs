using BenchmarkDotNet.Attributes;
using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Loja.Benchmarks;

/// <summary>H6: um-para-muitos (clientes de uma cidade, com os pedidos).</summary>
[MemoryDiagnoser]
public class RelacionamentoBenchmarks
{
    // Campo, e não constante, para o EF usar parâmetro como o Dapper (@cidade).
    private readonly string _cidade = GeradorDeDados.CidadeDeExemplo;

    private readonly ClienteRepositorioDapper _dapper = new(Ambiente.ConnString);

    // O agrupamento manual do multi-mapping faz parte do custo do Dapper, então é medido junto.
    [Benchmark(Baseline = true)]
    public IReadOnlyList<Cliente> DapperMultiMapping() => _dapper.ListarComPedidos(_cidade);

    // Mesma ordenação do SQL do Dapper (ORDER BY c.Id, p.Id), para os dois fazerem o mesmo trabalho.
    [Benchmark]
    public List<Cliente> EfInclude()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Clientes
            .Include(c => c.Pedidos.OrderBy(p => p.Id))
            .Where(c => c.Cidade == _cidade)
            .OrderBy(c => c.Id)
            .ToList();
    }

    [Benchmark]
    public List<Cliente> EfIncludeSemRastreamento()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Clientes
            .AsNoTracking()
            .Include(c => c.Pedidos.OrderBy(p => p.Id))
            .Where(c => c.Cidade == _cidade)
            .OrderBy(c => c.Id)
            .ToList();
    }
}
