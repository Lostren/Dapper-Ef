using Loja.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Loja.Dados.EF;

/// <summary>
/// Implementação com EF Core. Cada operação usa um contexto novo (uma unidade de trabalho),
/// que é o uso recomendado. As leituras usam AsNoTracking porque o contexto é descartado
/// logo em seguida e não haverá alteração para gravar.
/// </summary>
public class ClienteRepositorioEf : IClienteRepositorio
{
    private readonly IDbContextFactory<LojaContext> _fabrica;

    public ClienteRepositorioEf(IDbContextFactory<LojaContext> fabrica)
    {
        ArgumentNullException.ThrowIfNull(fabrica);
        _fabrica = fabrica;
    }

    public Cliente? ObterPorId(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        using var db = _fabrica.CreateDbContext();
        return db.Clientes
            .AsNoTracking()
            .FirstOrDefault(c => c.Id == id);
    }

    public IReadOnlyList<Cliente> Listar(int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);

        using var db = _fabrica.CreateDbContext();
        return db.Clientes
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Take(quantidade)
            .ToList();
    }

    public IReadOnlyList<Cliente> ListarComPedidos(string cidade)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cidade);

        using var db = _fabrica.CreateDbContext();
        return db.Clientes
            .AsNoTracking()
            .Include(c => c.Pedidos.OrderBy(p => p.Id))
            .Where(c => c.Cidade == cidade)
            .OrderBy(c => c.Id)
            .ToList();
    }

    public void InserirLote(IEnumerable<Cliente> clientes)
    {
        ArgumentNullException.ThrowIfNull(clientes);

        using var db = _fabrica.CreateDbContext();
        db.Clientes.AddRange(clientes);
        db.SaveChanges(); // uma transação implícita para o lote inteiro
    }

    public void AtualizarEmail(int id, string? email)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        // ExecuteUpdate vai direto ao banco, sem passar pelo rastreamento: um cliente já
        // carregado em outro contexto continua com o valor antigo (a mesma ideia da tela WPF).
        using var db = _fabrica.CreateDbContext();
        db.Clientes
            .Where(c => c.Id == id)
            .ExecuteUpdate(s => s.SetProperty(c => c.Email, email));
    }
}
