namespace WindowsTools;

/// <summary>Controla os espelhos ativos, indexados pela janela original.</summary>
internal sealed class MirrorManager
{
    private readonly Dictionary<IntPtr, MirrorWindow> _mirrors = new();

    public int Count => _mirrors.Count;

    public MirrorWindow? Get(IntPtr source) => _mirrors.GetValueOrDefault(source);

    /// <summary>Se <paramref name="hWnd"/> for um espelho, devolve a original; senão, a própria janela.</summary>
    public IntPtr Resolve(IntPtr hWnd)
    {
        foreach (var m in _mirrors.Values)
            if (m.Handle == hWnd) return m.Source;
        return hWnd;
    }

    public MirrorWindow? Create(IntPtr source, int opacity, bool clickThrough)
    {
        if (_mirrors.TryGetValue(source, out var existing)) return existing;
        var mirror = MirrorWindow.Create(source, opacity, clickThrough);
        if (mirror == null) return null;
        mirror.SourceLost += m => Remove(m.Source, restoreSource: false);
        _mirrors[source] = mirror;
        return mirror;
    }

    public void Remove(IntPtr source, bool restoreSource = true)
    {
        if (!_mirrors.Remove(source, out var mirror)) return;
        mirror.Release(restoreSource);
    }

    public IEnumerable<MirrorWindow> All => _mirrors.Values.ToList();

    public void RemoveAll()
    {
        foreach (var source in _mirrors.Keys.ToList()) Remove(source);
    }
}
