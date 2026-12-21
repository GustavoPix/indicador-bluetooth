namespace IndicadorBluetooth.Core.Tests;

/// <summary>Pasta temporária apagada no fim do teste.</summary>
public sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ib-tests-" + Guid.NewGuid());

    public TempFolder() => Directory.CreateDirectory(Path);

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
