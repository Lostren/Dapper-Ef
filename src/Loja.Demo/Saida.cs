namespace Loja.Demo;

/// <summary>Mensagens coloridas no console, para as gravações ficarem legíveis.</summary>
public static class Saida
{
    public static void Nota(string texto) => Escrever(texto, ConsoleColor.Cyan);

    public static void Aviso(string texto) => Escrever(texto, ConsoleColor.Yellow);

    public static void Erro(Exception ex) => Escrever($"ERRO: {ex.GetType().Name} - {ex.Message}", ConsoleColor.Red);

    private static void Escrever(string texto, ConsoleColor cor)
    {
        var anterior = Console.ForegroundColor;
        Console.ForegroundColor = cor;
        Console.WriteLine(texto);
        Console.ForegroundColor = anterior;
    }
}
