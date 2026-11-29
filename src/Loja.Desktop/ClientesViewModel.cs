using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Loja.Desktop;

/// <summary>
/// Cena do slide 9. A ViewModel é dona de UM contexto enquanto a janela está aberta
/// (como no tutorial de WPF da Microsoft). Com o rastreamento ligado, uma nova consulta
/// no MESMO contexto devolve os objetos que ele já tinha na memória, sem sobrescrever
/// os valores com o que está no banco. Só um contexto novo mostra o dado atual.
/// </summary>
public sealed class ClientesViewModel : INotifyPropertyChanged, IDisposable
{
    private const int ClientesNaTela = 20;
    private const int ClienteDaCena = 1;

    private readonly IDbContextFactory<LojaContext> _fabrica;
    private readonly IClienteRepositorio _outroUsuario;
    private LojaContext _db;
    private ObservableCollection<Cliente> _clientes = new();
    private string _status = "";

    /// <param name="fabrica">Cria o contexto que esta tela mantém aberto.</param>
    /// <param name="outroUsuario">
    /// Simula outra pessoa alterando o banco, por fora deste contexto.
    /// </param>
    public ClientesViewModel(IDbContextFactory<LojaContext> fabrica, IClienteRepositorio outroUsuario)
    {
        ArgumentNullException.ThrowIfNull(fabrica);
        ArgumentNullException.ThrowIfNull(outroUsuario);

        _fabrica = fabrica;
        _outroUsuario = outroUsuario;
        _db = _fabrica.CreateDbContext();
        Carregar();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<Cliente> Clientes
    {
        get => _clientes;
        private set { _clientes = value; Notificar(); }
    }

    public string Status
    {
        get => _status;
        private set { _status = value; Notificar(); }
    }

    public void AlterarPorFora()
    {
        var novoEmail = $"alterado.{DateTime.Now:HHmmss}@loja.com";
        _outroUsuario.AtualizarEmail(ClienteDaCena, novoEmail);

        Status = $"No banco, o e-mail do cliente {ClienteDaCena} agora é {novoEmail}. A lista ainda não sabe disso.";
    }

    public void ConsultarDeNovo()
    {
        // Vai ao banco de novo, mas o EF mantém as instâncias que já estavam rastreadas.
        _db.Clientes.Where(c => c.Id <= ClientesNaTela).Load();
        var emailNaMemoria = _db.Clientes.Local.FirstOrDefault(c => c.Id == ClienteDaCena)?.Email;

        Status = $"Consultou o banco de novo com o MESMO contexto. E-mail do cliente {ClienteDaCena} " +
                 $"na memória: {emailNaMemoria}. O EF manteve o objeto que já tinha.";
    }

    public void Recarregar()
    {
        _db.Dispose();
        _db = _fabrica.CreateDbContext();
        Carregar();
    }

    public void Dispose() => _db.Dispose();

    private void Carregar()
    {
        _db.Clientes.Where(c => c.Id <= ClientesNaTela).Load();

        // Uma coleção nova a cada contexto: o aviso de mudança faz a grade trocar de lista.
        Clientes = _db.Clientes.Local.ToObservableCollection();
        Status = $"Carregado às {DateTime.Now:HH:mm:ss} por um contexto novo.";
    }

    private void Notificar([CallerMemberName] string? propriedade = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propriedade));
}
