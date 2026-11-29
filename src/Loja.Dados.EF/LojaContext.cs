using Loja.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Loja.Dados.EF;

/// <summary>
/// O contexto recebe as opções de fora: a demonstração liga o log de SQL,
/// o benchmark não (senão só o EF pagaria o custo de escrever no console).
/// </summary>
public class LojaContext(DbContextOptions<LojaContext> options) : DbContext(options)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<ItemPedido> Itens => Set<ItemPedido>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("Clientes");
            e.Property(c => c.Nome).HasMaxLength(100).IsRequired();
            e.Property(c => c.Email).HasMaxLength(150);
            e.Property(c => c.Cidade).HasMaxLength(60).IsRequired();
            e.HasIndex(c => c.Cidade);
        });

        modelBuilder.Entity<Pedido>(e =>
        {
            e.ToTable("Pedidos");
            e.HasOne(p => p.Cliente)
             .WithMany(c => c.Pedidos)
             .HasForeignKey(p => p.ClienteId);
        });

        modelBuilder.Entity<ItemPedido>(e =>
        {
            e.ToTable("ItensPedido");
            e.Property(i => i.Produto).HasMaxLength(100).IsRequired();
            e.HasOne<Pedido>()
             .WithMany(p => p.Itens)
             .HasForeignKey(i => i.PedidoId);
        });
    }
}
