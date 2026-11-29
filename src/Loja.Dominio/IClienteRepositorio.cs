namespace Loja.Dominio;

/// <summary>
/// Contrato comum: o EF Core e o Dapper implementam exatamente as mesmas operações.
/// Os testes de equivalência (Loja.Testes) verificam que uma implementação pode
/// substituir a outra em tudo o que o contrato promete (princípio de substituição de Liskov).
/// </summary>
public interface IClienteRepositorio
{
    Cliente? ObterPorId(int id);

    /// <summary>Os primeiros <paramref name="quantidade"/> clientes, em ordem de Id.</summary>
    IReadOnlyList<Cliente> Listar(int quantidade);

    /// <summary>Clientes de uma cidade, cada um com a lista de pedidos, em ordem de Id.</summary>
    IReadOnlyList<Cliente> ListarComPedidos(string cidade);

    /// <summary>
    /// Insere todos os clientes numa única transação.
    /// O contrato NÃO garante que o <see cref="Cliente.Id"/> dos objetos seja preenchido:
    /// o EF preenche com o valor gerado pelo banco; o Dapper não (os objetos continuam com Id 0).
    /// Quem chama não deve depender do Id depois de inserir.
    /// </summary>
    void InserirLote(IEnumerable<Cliente> clientes);

    /// <summary>Altera só o e-mail, direto no banco, sem carregar o cliente.</summary>
    void AtualizarEmail(int id, string? email);
}
