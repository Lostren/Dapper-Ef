using System.Windows;

namespace Loja.Desktop;

/// <summary>
/// A janela só exibe e repassa os cliques para a ViewModel.
/// Sem ICommand de propósito (KISS): para três botões, o repasse direto é mais simples
/// e não esconde nada do que a cena quer mostrar.
/// </summary>
public partial class MainWindow : Window
{
    private readonly ClientesViewModel _viewModel;

    public MainWindow(ClientesViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void AlterarPorFora_Click(object sender, RoutedEventArgs e) => _viewModel.AlterarPorFora();

    private void ConsultarDeNovo_Click(object sender, RoutedEventArgs e) => _viewModel.ConsultarDeNovo();

    private void Recarregar_Click(object sender, RoutedEventArgs e) => _viewModel.Recarregar();

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Dispose(); // o contexto vive enquanto a janela vive
        base.OnClosed(e);
    }
}
