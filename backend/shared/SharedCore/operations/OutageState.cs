namespace Teremok.SharedCore.operations;

public sealed class OutageState
{
    private int _failed;

    public bool Failed() => Interlocked.Exchange(ref _failed, 1) == 0;

    public bool Recovered() => Interlocked.Exchange(ref _failed, 0) == 1;
}
