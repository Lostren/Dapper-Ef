namespace Loja.Dominio;

/// <summary>
/// Projeção com só três colunas, usada para comparar "trazer só o necessário".
/// É uma classe com propriedades (e não um record) porque o Dapper, com SQLite,
/// exige tipos idênticos aos da coluna quando usa construtor (o SQLite devolve long, não int).
/// </summary>
public class ClienteResumo
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Cidade { get; set; } = "";
}
