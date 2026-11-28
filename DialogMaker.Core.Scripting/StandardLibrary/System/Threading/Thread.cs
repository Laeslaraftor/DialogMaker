using Internal.System;
using Internal.System.Runtime;

namespace System.Threading;

public class Thread
{
    public Thread(ThreadStart start)
    {
        _start = start;
        _id = Attach(this, -1);
    }
    public Thread(ParameterizedThreadStart start)
    {
        _parametrizedStart = start;
        _id = Attach(this, -1);
    }
    public Thread(ThreadStart start, int maxStackSize)
    {
        ArgumentNullException.ThrowIfNull(start, nameof(start));
        
        if (0 > maxStackSize)
        {
            ThrowHelper.ThrowArgumentOutOfRange_ThreadMaxSizeIsLessThenZero();
        }

        _start = start;
    }
    public Thread(ParameterizedThreadStart start, int maxStackSize)
    {
        ArgumentNullException.ThrowIfNull(start, nameof(start));

        if (0 > maxStackSize)
        {
            ThrowHelper.ThrowArgumentOutOfRange_ThreadMaxSizeIsLessThenZero();
        }

        _id = Attach(this, maxStackSize);
        _parametrizedStart = start;
    }
    internal Thread()
    {
        _id = AttachToCurrent(this);
    }

    public string Name { get; set; }
    public int ManagedThreadId => _id;
    public bool IsBackground { get; }
    public bool IsThreadPoolThread { get; }
    public ThreadState ThreadState => (ThreadState)GetThreadState(_id);

    private readonly int _id;
    private ThreadStart? _start;
    private ParameterizedThreadStart? _parametrizedStart;

    public void Start()
    {
        if (ThreadState != ThreadState.Unstarted)
        {
            throw new InvalidOperationException("Thread alreay started");
        }
        if (_start == null)
        {
            throw new InvalidOperationException("Unable to start parameterized thread");
        }

        Start(_parameterlessMethodName, false, null);
    }
    public void Start(object? parameter)
    {
        if (ThreadState != ThreadState.Unstarted)
        {
            throw new InvalidOperationException("Thread alreay started");
        }
        if (_parametrizedStart == null)
        {
            throw new InvalidOperationException("Unable to start parameterless thread");
        }

        Start(_parameterizedMethodName, true, parameter);
    }

    private unsafe void Start(string methodName, bool hasParameter, object? obj)
    {
        if (_start == null && _parametrizedStart == null)
        {
            throw new InvalidOperationException("Thread alreay started");
        }

        var type = CompilerServices.GetObjectTypeToken(this);

        if (!RuntimeTypeInfo.TryGetMethod(type, methodName, out var method))
        {
            throw new InvalidOperationException("Unable to find method for starting thread");
        }

        Start(this, (nint)method, hasParameter, obj);

        _start = null;
        _parametrizedStart = null;
    }
    private void StartWithoutParameters()
    {
        if (_start == null)
        {
            throw new InvalidOperationException("Thread start delegate not provided");
        }

        _start();
    }
    private void StartWithParameter(object? obj)
    {
        if (_parametrizedStart == null)
        {
            throw new InvalidOperationException("Parameterized thread start delegate not provided");
        }

        _parametrizedStart(obj);
    }

    private extern void Start(object? instance, nint runtimeMethodInfo, bool hasParameter, object? obj);

    private static string _parameterlessMethodName = nameof(StartWithoutParameters);
    private static string _parameterizedMethodName = nameof(StartWithParameter);

    private static extern int Attach(Thread thread, int maxStackSize);
    private static extern int AttachToCurrent(Thread thread);
    private static extern int GetThreadState(int threadId);
}