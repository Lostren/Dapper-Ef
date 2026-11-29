namespace Loja.Dominio;

public class ItemPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public string Produto { get; set; } = "";
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
}
