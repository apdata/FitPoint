namespace FitPoint.Desktop.Hosting;

/// <summary>
/// Merkt sich systemweit, dass FitPoint ohne Fenster im Infobereich läuft. Ein erneuter Programmstart holt dann das
/// vorhandene Fenster hervor, statt ein zweites Programm zu starten.
/// </summary>
internal sealed class HiddenInstance : IDisposable
{
    private const string SignalName = @"Local\FitPoint.ShowWindow";

    private readonly EventWaitHandle _signal;
    private readonly RegisteredWaitHandle _registration;

    /// <param name="onShowRequested">Wird auf einem Thread des Threadpools aufgerufen.</param>
    public HiddenInstance(Action onShowRequested)
    {
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, SignalName);
        _registration = ThreadPool.RegisterWaitForSingleObject(
            _signal, (_, _) => onShowRequested(), null, Timeout.Infinite, executeOnlyOnce: true);
    }

    /// <summary>Liefert true, wenn eine verborgene Instanz ihr Fenster zeigt.</summary>
    public static bool TryShow()
    {
        if (!EventWaitHandle.TryOpenExisting(SignalName, out EventWaitHandle? signal))
        {
            return false;
        }

        using (signal)
        {
            return signal.Set();
        }
    }

    public void Dispose()
    {
        _registration.Unregister(null);
        _signal.Dispose();
    }
}
