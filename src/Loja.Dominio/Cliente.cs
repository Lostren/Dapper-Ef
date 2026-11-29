namespace Loja.Dominio;

// As mesmas classes servem ao EF Core e ao Dapper. Os setters públicos são exigidos
// pelo Dapper; encapsular as entidades seria mais SOLID do que este projeto precisa.
// O EF usa as propriedades de navegação; o Dapper ignora o que não vem no SELECT.
public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string? Email { get; set; }
    public string Cidade { get; set; } = "";

    public List<Pedido> Pedidos { get; set; } = [];
}
