using System.Windows.Input;

namespace IndicadorBluetooth.Helpers;

/// <summary>Comando simples que só executa uma ação.</summary>
public sealed class RelayCommand(Action execute) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => execute();
}
