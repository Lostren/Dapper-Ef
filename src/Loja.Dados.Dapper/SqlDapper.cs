namespace Loja.Dados.Dapper;

/// <summary>
/// Todo o SQL do lado Dapper, num lugar só (uma das mitigações para "SQL espalhado").
/// No SQLite os nomes de parâmetro diferenciam maiúsculas de minúsculas:
/// @id precisa casar com a propriedade "id" do objeto anônimo.
/// Estas strings NÃO são atualizadas pelo refactor do Visual Studio: é a cena do slide 8.
/// </summary>
public static class SqlDapper
{
    public const string ClientePorId =
        "SELECT Id, Nome, Email, Cidade FROM Clientes WHERE Id = @id";

    public const string ResumoPorId =
        "SELECT Id, Nome, Cidade FROM Clientes WHERE Id = @id";

    public const string ListarClientes =
        "SELECT Id, Nome, Email, Cidade FROM Clientes ORDER BY Id LIMIT @quantidade";

    public const string ListarResumos =
        "SELECT Id, Nome, Cidade FROM Clientes ORDER BY Id LIMIT @quantidade";

    public const string ClientesComPedidos = """
        SELECT c.Id, c.Nome, c.Email, c.Cidade,
               p.Id, p.ClienteId, p.Data, p.Total
        FROM Clientes c
        LEFT JOIN Pedidos p ON p.ClienteId = c.Id
        WHERE c.Cidade = @cidade
        ORDER BY c.Id, p.Id
        """;

    public const string InserirCliente =
        "INSERT INTO Clientes (Nome, Email, Cidade) VALUES (@Nome, @Email, @Cidade)";

    public const string AtualizarEmail =
        "UPDATE Clientes SET Email = @email WHERE Id = @id";

    public const string ContarPedidosDoCliente =
        "SELECT COUNT(*) FROM Pedidos WHERE ClienteId = @id";
}
