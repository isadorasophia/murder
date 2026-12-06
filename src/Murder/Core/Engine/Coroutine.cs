using Bang;
using Bang.StateMachines;
using Murder.Services;

namespace Murder.Core;

public readonly struct Coroutine
{
    public readonly int Index = -1;

    public Coroutine() { }

    public Coroutine(int index)
    {
        Index = index;
    }

    public void Stop(World world)
    {
        if (Index == -1)
        {
            return;
        }

        (world as MonoWorld)?.StopCoroutine(this);
    }
}

public class CoroutineContext : IDisposable
{
    private readonly World _world;
    private readonly Coroutine _coroutine;

    private bool _stopped = false;

    public CoroutineContext(World world, Coroutine coroutine) 
    {
        _world = world;
        _coroutine = coroutine;
    }

    public void Dispose()
    {
        Stop();
    }

    public void Stop()
    {
        if (_stopped)
        {
            return;
        }

        _coroutine.Stop(_world);
        _stopped = true;
    }
}