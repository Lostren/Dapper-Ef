using Dapper;
using Loja.Dominio;
using Microsoft.Data.Sqlite;

namespace Loja.Dados.Dapper;

/// <summary>
/// Implementação com Dapper: o SQL é escrito à mão e o Dapper só transforma as linhas
/// em objetos. Não há contexto nem rastreamento de alterações.
/// Os métodos são síncronos de propósito: o Microsoft.Data.Sqlite executa as versões
/// assíncronas de forma síncrona, então async aqui só acrescentaria código.
/// </summary>
public class ClienteRepositorioDapper : IClienteRepositorio
{
    private readonly string _connString;

    public ClienteRepositorioDapper(string connString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connString);
        _connString = connString;
    }

    // O Dapper abre e fecha a conexão sozinho quando ela chega fechada.
    private SqliteConnection NovaConexao() => new(_connString);

    public Cliente? ObterPorId(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        using var conn = NovaConexao();
        return conn.QuerySingleOrDefault<Cliente>(SqlDapper.ClientePorId, new { id });
    }

    public IReadOnlyList<Cliente> Listar(int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);

        using var conn = NovaConexao();
        return conn.Query<Cliente>(SqlDapper.ListarClientes, new { quantidade }).AsList();
    }

    /// <summary>
    /// Um-para-muitos com multi-mapping: o JOIN repete o cliente em cada linha,
    /// então é preciso agrupar à mão para montar a lista de pedidos de cada um.
    /// </summary>
    public IReadOnlyList<Cliente> ListarComPedidos(string cidade)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cidade);

        using var conn = NovaConexao();

        var porId = new Dictionary<int, Cliente>();
        var emOrdem = new List<Cliente>();

        conn.Query<Cliente, Pedido, Cliente>(
            SqlDapper.ClientesComPedidos,
            (c, p) =>
            {
                if (!porId.TryGetValue(c.Id, out var cliente))
                {
                    cliente = c;
                    porId.Add(c.Id, cliente);
                    emOrdem.Add(cliente);
                }

                // Com LEFT JOIN, um cliente sem pedidos chega com p == null.
                if (p is not null)
                    cliente.Pedidos.Add(p);

                return cliente;
            },
            new { cidade },
            splitOn: "Id"); // a segunda coluna "Id" (p.Id) marca o início do Pedido

        return emOrdem;
    }

    /// <summary>
    /// Um INSERT por cliente, todos dentro de uma única transação.
    /// O Dapper não lê o Id gerado: os objetos continuam com Id 0 (ver a interface).
    /// </summary>
    public void InserirLote(IEnumerable<Cliente> clientes)
    {
        ArgumentNullException.ThrowIfNull(clientes);

        using var conn = NovaConexao();
        conn.Open();
        using var transacao = conn.BeginTransaction();
        conn.Execute(SqlDapper.InserirCliente, clientes, transacao);
        transacao.Commit();
    }

    public void AtualizarEmail(int id, string? email)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        using var conn = NovaConexao();
        conn.Execute(SqlDapper.AtualizarEmail, new { id, email });
    }
}
