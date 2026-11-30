using Internal.System;
using Internal.System.Runtime;

namespace System.Threading;

public class Thread
{
    public Thread(ThreadStart start)
        : this(start, -1, false)
    {
    }
    public Thread(ParameterizedThreadStart start)
        : this(start, -1)
    {
    }
    public Thread(ThreadStart start, int maxStackSize)
        : this(start, maxStackSize, false)
    {
    }
    public Thread(ParameterizedThreadStart start, int maxStackSize)
    {
        ArgumentNullException.ThrowIfNull(start, nameof(start));

        if (maxStackSize != -1 && 0 > maxStackSize)
        {
            ThrowHelper.ThrowArgumentOutOfRange_ThreadMaxSizeIsLessThenZero();
        }

        _id = Attach(this, maxStackSize);
        _parametrizedStart = start;
    }
    internal Thread(ThreadStart start, int maxStackSize, bool isThreadPoolThread)
    {
        ArgumentNullException.ThrowIfNull(start, nameof(start));

        if (maxStackSize != -1 && 0 > maxStackSize)
        {
            ThrowHelper.ThrowArgumentOutOfRange_ThreadMaxSizeIsLessThenZero();
        }

        IsThreadPoolThread = isThreadPoolThread;
        _start = start;
        _id = Attach(this, maxStackSize);
    }
    [ConstructorAsMethod(nameof(Create))]
    internal Thread()
    {
        _id = AttachToCurrent(this);
    }

    public string? Name
    {
        get
        {
            if (!IsNameEquals(field))
            {
                field = GetName();
            }

            return field;
        }
        set
        {
            field = value;
            SetName(value);
        }
    }
    public int ManagedThreadId => _id;
    public bool IsBackground
    {
        get => GetIsBackground();
        set
        {
            if (ThreadState != ThreadState.Unstarted)
            {
                throw new InvalidOperationException(nameof(IsBackground) + " flag can be setted only before starting");
            }

            SetIsBackground(value);
        }
    }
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
    private extern bool IsNameEquals(string? name);
    private extern string? GetName();
    private extern void SetName(string? name);
    private extern bool GetIsBackground();
    private extern bool SetIsBackground(bool isBackground);

    private static string _parameterlessMethodName = nameof(StartWithoutParameters);
    private static string _parameterizedMethodName = nameof(StartWithParameter);

    private static extern int Attach(Thread thread, int maxStackSize);
    private static extern int AttachToCurrent(Thread thread);
    private static extern int GetThreadState(int threadId);

    private static Thread Create()
    {
        throw new NotImplementedException();
    }
}