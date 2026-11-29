using Loja.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Loja.Dados.EF;

/// <summary>
/// Gera sempre os mesmos dados de exemplo (semente fixa): 10.000 clientes,
/// 50.000 pedidos e 200.000 itens. Acontece só na primeira execução e leva cerca de
/// 15 segundos num Intel Core 7 240H (mais em máquinas mais lentas), porque o EF faz
/// um INSERT por linha no SQLite.
/// </summary>
public static class GeradorDeDados
{
    // Valores usados por demonstração, testes e benchmarks, para todos falarem dos mesmos dados.
    public const int TotalDeClientes = 10_000;
    public const int IdDeExemplo = 4_321;
    public const string CidadeDeExemplo = "Curitiba";

    private const int PedidosPorCliente = 5;
    private const int ItensPorPedido = 4;
    private const int ClientesPorLote = 1_000;
    private const int Semente = 42;

    private static readonly DateTime InicioDosPedidos = new(2024, 1, 1);

    private static readonly string[] Cidades =
    [
        "São Paulo", "Rio de Janeiro", "Belo Horizonte", CidadeDeExemplo, "Porto Alegre",
        "Salvador", "Recife", "Fortaleza", "Brasília", "Campinas"
    ];

    private static readonly string[] Produtos =
    [
        "Teclado", "Mouse", "Monitor", "Notebook", "Cabo HDMI",
        "Headset", "Webcam", "SSD", "Memória RAM", "Cadeira"
    ];

    public static void Gerar(IDbContextFactory<LojaContext> fabrica)
    {
        ArgumentNullException.ThrowIfNull(fabrica);

        var aleatorio = new Random(Semente);

        using var db = fabrica.CreateDbContext();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        using var transacao = db.Database.BeginTransaction();

        for (var numero = 1; numero <= TotalDeClientes; numero++)
        {
            db.Clientes.Add(NovoCliente(numero, aleatorio));

            if (numero % ClientesPorLote == 0)
            {
                db.SaveChanges();
                db.ChangeTracker.Clear(); // libera a memória do lote já gravado
            }
        }

        db.SaveChanges();
        transacao.Commit();
    }

    private static Cliente NovoCliente(int numero, Random aleatorio)
    {
        var cliente = new Cliente
        {
            Nome = $"Cliente {numero:D5}",
            Email = $"cliente{numero:D5}@loja.com",
            Cidade = Cidades[aleatorio.Next(Cidades.Length)]
        };

        for (var i = 0; i < PedidosPorCliente; i++)
            cliente.Pedidos.Add(NovoPedido(aleatorio));

        return cliente;
    }

    private static Pedido NovoPedido(Random aleatorio)
    {
        var pedido = new Pedido
        {
            Data = InicioDosPedidos.AddDays(aleatorio.Next(0, 700)).AddMinutes(aleatorio.Next(0, 1440))
        };

        for (var i = 0; i < ItensPorPedido; i++)
        {
            var item = new ItemPedido
            {
                Produto = Produtos[aleatorio.Next(Produtos.Length)],
                Quantidade = aleatorio.Next(1, 5),
                PrecoUnitario = Math.Round((decimal)(aleatorio.NextDouble() * 490 + 10), 2)
            };
            pedido.Itens.Add(item);
            pedido.Total += item.Quantidade * item.PrecoUnitario;
        }

        return pedido;
    }
}
