using Avalonia.Controls;
using Avalonia.Input;
using CloudSave.Desktop.ViewModels;

namespace CloudSave.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // Doble clic en una fila de la lista: abrir el editor
    private void OnGridDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && vm.SelectedGame != null)
            vm.EditCommand.Execute(vm.SelectedGame);
    }

    // Doble clic en una portada: abrir el editor
    private void OnCardDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is Control { DataContext: GameCardViewModel card })
            vm.EditCommand.Execute(card);
    }
}
