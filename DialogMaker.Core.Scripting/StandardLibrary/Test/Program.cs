using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Internal.System.Runtime;

public unsafe class Program
{
    public enum ProgramType
    {
        Default,
        MegaGovno
    }

    private static int _counter = 0;
    private static int _first = 0;
    private static int _second = 0;

    public static void Main()
    {
        List<Exception> exceptions = new();

        while (true)
        {
            try
            {
                MainImpl();
            }
            catch (Exception error)
            {
                exceptions.Add(error);
            }

            Console.WriteLine();
            Console.WriteLine("Restart?");
            bool restart = false;
            
            while (true)
            {
                Console.Write("y/n > ");
                var value = Console.ReadLine();

                if (value == "y")
                {
                    restart = true;
                    break;
                }
                else if (value == "n")
                {
                    break;
                }
            }

            if (restart)
            {
                continue;
            }

            break;
        }

        Console.WriteLine("Program ended with " + exceptions.Count + " exceptions:");

        foreach (var exception in exceptions)
        {
            Console.WriteLine(exception.Message);
        }
    }
    private static void MainImpl()
    {
        while (true)
        {
            Console.Write("> ");
            var value = Console.ReadLine();
            
            if (string.IsNullOrEmpty(value))
            {
                continue;
            }
            if (value == "malinovka")
            {
                Console.WriteLine("Малиновка шоколадного кольца");
            }
            else if (value == "zeWhite")
            {
                Console.WriteLine("zeWhite on the beat");
            }
            else if (value == "clear")
            {
                Console.Clear();
            }
            else if (value == "using")
            {
                using (DisposableObject disposable = new("first disposable"))
                {
                    Console.WriteLine("Now inside disposable block");
                }

                Console.WriteLine();
                using DisposableObject disposable2 = new("second disposable");
                throw new InvalidOperationException("Exception after creating disposable");
            }
            else if (value == "split")
            {
                Console.Write("Enter value: ");
                var valueToSplit = Console.ReadLine();
                Console.Write("Enter separator: ");
                var separator = Console.ReadLine();
                var parts = valueToSplit.Split(separator[0]);

                Console.WriteLine();
                Console.WriteLine("Parts:");

                foreach (var part in parts)
                {
                    Console.WriteLine(part);
                }
            }
            else if (value == "replace")
            {
                Console.Write("Enter value: ");
                var valueToTestReplacing = Console.ReadLine();
                Console.Write("Enter value that need to replace: ");
                var oldValue = Console.ReadLine();
                Console.Write("Enter new value: ");
                var newValue = Console.ReadLine();
                valueToTestReplacing = valueToTestReplacing.Replace(oldValue, newValue);

                Console.WriteLine();
                Console.WriteLine("New value: " + valueToTestReplacing);
            }
            else if (value == "findRandom")
            {
                int minValue;
                int maxValue;
                string textNumber;

                do
                {
                    Console.Write("Enter min value: ");
                    textNumber = Console.ReadLine();
                } 
                while (!int.TryParse(textNumber, out minValue));
                do
                {
                    Console.Write("Enter max value: ");
                    textNumber = Console.ReadLine();
                } 
                while (!int.TryParse(textNumber, out maxValue));

                IEnumerable<int> GetValuesWhileNotInRange()
                {
                    var random = Random.Shared;

                    int GetRandomNumber()
                    {
                        return random.Next(0, 100);
                    }

                    while (true)
                    {
                        var value = GetRandomNumber();

                        if (value >= minValue && value <= maxValue)
                        {
                            yield break;
                        }

                        yield return value;
                    }
                }

                Console.WriteLine("Printing numbers 0-100 while it not in range " + minValue + "-" + maxValue + ":");

                foreach (var number in GetValuesWhileNotInRange())
                {
                    Console.WriteLine(number);
                }
            }
            else if (value == "stackText")
            {
                Console.Write("Enter text for recreating it on stack: ");
                var text = Console.ReadLine();
                int length = text.Length;

                Console.WriteLine("Text length: " + length);
                Span<char> buffer = stackalloc char[length];
                Span<char> invertBuffer = stackalloc char[length];

                for (int i = 0; i < length; i++)
                {
                    buffer[i] = text[i];
                    invertBuffer[i] = text[length - i - 1];
                }

                string newText = new(buffer);
                string invertText = new(invertBuffer);

                Console.Write("Recreated text: ");
                Console.WriteLine(newText);
                Console.Write("Inverted text: ");
                Console.WriteLine(invertText);
            }
            else if (value == "loopTest")
            {
                string textIterationsAmount;
                int iterationsAmount = 0;

                do
                {
                    Console.Write("Enter amount of iterations: ");
                    textIterationsAmount = Console.ReadLine();
                } 
                while (!int.TryParse(textIterationsAmount, out iterationsAmount));

                int sum = 0;
                Stopwatch stopwatch = new();
                stopwatch.Start();

                for (int i = 0; i < iterationsAmount; i++)
                {
                    sum += i;
                }

                stopwatch.Stop();

                Console.WriteLine("Duration: " + stopwatch.Elapsed.TotalSeconds + "s");
            }
            else if (value == "staticMath")
            {
                string firstNumberText;
                string secondNumberText;
                int firstNumber = 0;
                int secondNumber = 0;

                do
                {
                    Console.Write("Enter first number: ");
                    firstNumberText = Console.ReadLine();
                } 
                while (!int.TryParse(firstNumberText, out firstNumber));
                do
                {
                    Console.Write("Enter second number: ");
                    secondNumberText = Console.ReadLine();
                } 
                while (!int.TryParse(secondNumberText, out secondNumber));

                _first = firstNumber;
                _second = secondNumber;

                Console.WriteLine(_first + " + " + _second + " = " + (_first + _second));
                Console.WriteLine(_first + " - " + _second + " = " + (_first - _second));
                Console.WriteLine(_first + " * " + _second + " = " + (_first * _second));
                Console.WriteLine(_first + " / " + _second + " = " + (_first / _second));
                Console.WriteLine(_first + " % " + _second + " = " + (_first % _second));
                Console.WriteLine(_first + " ^ " + _second + " = " + (_first ^ _second));
                Console.WriteLine(_first + " << " + _second + " = " + (_first << _second));
                Console.WriteLine(_first + " >> " + _second + " = " + (_first >> _second));
                Console.WriteLine(_first + " == " + _second + " = " + (_first == _second));
                Console.WriteLine(_first + " != " + _second + " = " + (_first != _second));
                Console.WriteLine(_first + " < " + _second + " = " + (_first < _second));
                Console.WriteLine(_first + " <= " + _second + " = " + (_first <= _second));
                Console.WriteLine(_first + " > " + _second + " = " + (_first > _second));
                Console.WriteLine(_first + " >= " + _second + " = " + (_first >= _second));
            }
            else if (value == "exit")
            {
                break;
            }
            else
            {
                Console.WriteLine("Неизвестная команда");
            }

            Console.WriteLine();
        }

        Console.WriteLine();
        
        string capturedText = "first captured value";

        void LocalFunction()
        {
            Console.WriteLine(capturedText);
            capturedText = "second captured text";
            OtherLocalFunction();

            void OtherLocalFunction()
            {
                _counter++;
                Console.WriteLine(capturedText);
                capturedText = "third captured value!";
            }
        } 

        LocalFunction();

        Console.WriteLine(capturedText);
        IPlayer player = new ValuePlayer("zeWhite");

        for (int i = 0; i < 5; i++)
        {
            player.PrintMessage();
        }

        TestRandom();

        var playerType = player.GetType();
        Console.WriteLine(playerType.ToString());
        var enumType = typeof(ProgramType);
        Console.WriteLine(enumType.ToString());
        Console.WriteLine(ObjectType.Class);
        Console.WriteLine(ObjectType.Class == ObjectType.Class);
        Console.WriteLine(ObjectType.Class == ObjectType.Enum);
        Console.WriteLine();

        if (player is ValuePlayer valuePlayer)
        {
            Console.WriteLine("player is value player: " + valuePlayer.Name);
        }
        else
        {
            Console.WriteLine("player is not value player");
        }

        Console.WriteLine("Selection 1: " + Selector<Enemy>(player, "Гавёшка"));
        Console.WriteLine("Selection 2: " + Selector<IPlayer>(player, "Гавёшка"));
        Enemy enemy = new("Evil zeBlack");
        enemy.PrintMessage();
        enemy.TestInstanceClosure();

        Console.WriteLine();

        TestArray();

        Console.WriteLine();

        try
        {
            Activator.CreateInstance(typeof(Program));
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception);
        }

        Console.WriteLine();

        TestPlayersArray("zeBlack", 2);

        Console.WriteLine("Text: " + "example" + Numbers.Int64ToString(12));
        Console.WriteLine("Int size: " + GetSize<int>());
        Console.WriteLine("Long size: " + GetGenericObject<long>().Size);
        Console.WriteLine();

        int testCounter = 1;
        IPlayer valuePlayerForRef = new Player("Cudicorn");

        Console.WriteLine("Start counter value: " + testCounter);

        TestOutputs();
        TestCaptures(10);
        TestNullable();
        TestReferenceArgs(ref testCounter, ref valuePlayerForRef);
        TestPointers();
        TestSwitch();

        Console.WriteLine("End counter value: " + testCounter);
        Console.WriteLine("Delegates test:");

        DelegatesTest("Delegates test method captured value");
        // last exception should be unhandled

        Console.WriteLine();
        Console.WriteLine("Events test:");
        EventsTest();

        Console.WriteLine();
        MethodWithDefaultParametersTest();
        Console.WriteLine();

        try
        {
            TestExceptionHandling();
        }
        finally
        {
            Console.WriteLine("Test exception handling finalling");
        }
    }

    private static void TestRandom()
    {
        var random = Random.Shared;

        lock (random)
        {
            Console.WriteLine();
            Console.WriteLine("Random values:");

            for (int i = 0; i < 5; i++)
            {
                int value = random.Next(100);
                Console.WriteLine(value);
            }

            Console.WriteLine();
        }
    }
    private static object Selector<T>(object? value1, object value2)
    {
        return (value1 as T) ?? value2;
    }
    private static void TestArray()
    {
        string[] values = new string[] { "value", "value2" };
        string[] values2 = new string[] { "clay", "sand" };
        int i = 0;

        foreach (var value in values)
        {
            Console.WriteLine(value + i);
            i++;
        }

        Console.WriteLine("Test enumerable:");
        TestEnumerable testEnumerable = new();

        foreach (var value in testEnumerable)
        {
            void PrintValue()
            {
                Console.WriteLine(value);
            }

            PrintValue();
        }

        Console.WriteLine();
        testEnumerable.ThrowException = true;

        try
        {
            foreach (var value in testEnumerable)
            {
                Console.WriteLine(value);
            }
        }
        catch (Exception error)
        {
            Console.WriteLine("Exception from foreach: " + error.Message);
        }

        Console.WriteLine();
        Console.WriteLine("Iteration method:");

        foreach (var value in TestIterationMethod(50, 60))
        {
            Console.WriteLine(value);
        }

        Console.WriteLine();
        var firstValue = Enumerator.FirstOrDefault(values);

        if (firstValue != null)
        {
            Console.WriteLine("first value: " + firstValue);
        }
        else
        {
            Console.WriteLine("first value not found");
        }

        Console.WriteLine("Union:");

        foreach (var unionValue in values.Union(values2))
        {
            Console.WriteLine(unionValue);
        }
    }
    private static int GetSize<T>() => sizeof(T);
    private static GenericObject<T> GetGenericObject<T>() => new GenericObject<T>();
    private static void TestPlayersArray(string name, int count)
    {
        ValuePlayer[] players = new ValuePlayer[count];

        for (int i = 0; i < players.Length; i++)
        {
            players[i] = new(name);
            players[i].PrintMessage();
        }
    }
    private static void TestExceptionHandling()
    {
        try
        {
            throw new Exception("Random exception");
        }
        catch
        {
            Console.WriteLine("An random exception was catched");
        }
        try
        {
            throw new InvalidOperationException("Invalid operation exception");
            Console.WriteLine("Этого никогда не было");
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine(exception.Message);
        }
        finally
        {
            Console.WriteLine("\"TestExceptionHandling\" completed");
        }

        throw new NotImplementedException("Сказал как с лестницы упал");
    }
    private static void TestOutputs()
    {
        if (TryGetZeBlack("govno", out var ze))
        {
            Console.WriteLine("zeBlack ответил: " + ze);
        }
        else
        {
            Console.WriteLine("zeBlack не ответил");
        }
        if (TryGetZeBlack("zeBlack", out ze))
        {
            Console.WriteLine("zeBlack ответил: " + ze);
        }
        else
        {
            Console.WriteLine("zeBlack не ответил");
        }
    }
    private static void TestCaptures(int argValue)
    {
        void Increment()
        {
            argValue++;
        }

        Console.WriteLine();
        Console.WriteLine("==== Captures ====");
        Console.WriteLine();

        Console.WriteLine("Start arg: " + argValue);

        Increment();

        argValue++;

        foreach (var value in TestIterationMethod(50, 60))
        {
            void PrintCurrentValue()
            {
                Console.WriteLine("Current value: " + value);
            }

            PrintCurrentValue();
        }

        Console.WriteLine("End arg: " + argValue);

        Console.WriteLine();
        Console.WriteLine("==================");
        Console.WriteLine();
    }
    private static void TestReferenceArgs(ref int counter, ref IPlayer player)
    {
        Console.WriteLine();
        Console.WriteLine("==== Reference args ====");
        Console.WriteLine();

        player.PrintMessage();

        counter++;

        Console.WriteLine("Middle counter value: " + counter);
        TestInnerReference(ref counter);
        Console.WriteLine("Middle after inner counter value: " + counter);

        Console.WriteLine();
        Console.WriteLine("========================");
        Console.WriteLine();
    }
    private static void TestInnerReference(ref int counter)
    {
        Console.WriteLine("Inner counter start value: " + counter);
        counter++;
        Console.WriteLine("Inner counter end value: " + counter);
    }
    private static void TestNullable()
    {
        Console.WriteLine();
        Console.WriteLine("==== Nullable ====");
        Console.WriteLine();

        Container? container = null;

        Console.WriteLine(container?.Name ?? "Null name");
        Console.WriteLine(container?.Id.ToString() ?? "Id is null");
        container?.Name = "Name to null";

        container = new()
        {
            Id = 10,
            NullableId = null
        };

        container?.Name = "Container name";

        Console.WriteLine(container?.Name ?? "Null name");
        Console.WriteLine((container?.GetHashCode()).GetType().Name ?? "Null type name");
        Console.WriteLine(container?.Id.ToString() ?? "Id still is null");
        Console.WriteLine(container.NullableId?.ToString() ?? "Nullable id is null");

        container.NullableId = 123;

        Console.WriteLine(container.NullableId?.ToString() ?? "Nullable id is still null");

        Console.WriteLine();
        Console.WriteLine("==================");
        Console.WriteLine();
    }
    private static void TestPointers()
    {
        Console.WriteLine();
        Console.WriteLine("==== Pointers ====");
        Console.WriteLine();

        void* nullPointer = null;
        int value = 0;    
        int* firstPointer = &value;
        int** secondPointer = &firstPointer;
        ValuesStorage storage = new()
        {
            Value = 6767
        };

        Console.WriteLine("First pointer type: " + typeof(int*).FullName);
        Console.WriteLine("Start first pointer value: " + (*firstPointer).ToString());

        value = 10;

        Console.WriteLine("Middle first pointer value: " + (*firstPointer).ToString());

        firstPointer[0] += 20;
        **secondPointer += 30;

        Console.WriteLine("End first pointer value: " + (*firstPointer).ToString());
        Console.WriteLine("Pointer type full name: " + typeof(void*).FullName);

        firstPointer = &firstPointer[0]; // top 5 most useless lines in the world

        Console.WriteLine("Value after useless line: " + (*firstPointer).ToString());

        ValuesStorage* storagePointer = &storage;

        Console.WriteLine("Value from storage: " + storagePointer->Value.ToString());

        Console.WriteLine();
        Console.WriteLine("==================");
        Console.WriteLine();
    }
    private static void TestSwitch()
    {
        Console.WriteLine();
        Console.WriteLine("Switch statement:");
        Console.WriteLine();

        TestSwitchStatement(0);
        TestSwitchStatement(67);
        TestSwitchStatement(100);

        Console.WriteLine();
        Console.WriteLine("Switch expression:");
        Console.WriteLine();

        Console.WriteLine(TestSwitchExpression(ProgramType.Default));
        Console.WriteLine(TestSwitchExpression(ProgramType.MegaGovno));
        Console.WriteLine(TestSwitchExpression((ProgramType)67));

        Console.WriteLine();
        Console.WriteLine("glina");
        Console.WriteLine();
    }
    private static void TestSwitchStatement(int state)
    {
        switch (state)
        {
            case 0:
                Console.WriteLine("Zero state");
                break;
            case 67:
                Console.WriteLine("67s");
                break;
            default:
                Console.WriteLine("Default state");
                break;
        }
    }
    private static string TestSwitchExpression(ProgramType type)
    {
        return type switch
        {
            ProgramType.Default => "Is default program",
            ProgramType.MegaGovno => "MegaGovno!!!!!",
            _ => "Дрисня"
        };
    }
    private static IEnumerable<int> TestIterationMethod(int requiredMin, int requiredMax)
    {
        var random = Random.Shared;

        bool GetRandomNumber(out int number)
        {
            var randomValue = random.Next(0, 100);

            if (randomValue >= requiredMin && randomValue <= requiredMax)
            {
                number = -1;
                return false;
            }

            number = randomValue;
            return true;
        }

        while (GetRandomNumber(out var num))
        {
            yield return num;
        }
    }
    private static bool TestLogicalExpression(bool statement, int left, int right)
    {
        return (left + right == 0) || statement && !statement || statement;
    }
    private static void DelegatesTest(string input)
    {
        void DelegateInvoker(Action<string> action)
        {
            action("Action invoked by invoker");
        } 

        string firstIterationMessage = "First Iteration";

        var simpleDelegate = () =>
        {
            Console.WriteLine("Message from simple delegate");
        };
        var valueDelegate = () =>
        {
            return "Value from delegate";
        };
        var captureValueDelegate = () =>
        {
            return input;
        };          
        Func<IEnumerable<string>> iterationDelegate = () =>
        {
            yield return firstIterationMessage;
            yield return "Iteration 1";
            yield return "Iteration 2: " + input;
        };
        Action<string> delegateWithParameter = v => Console.WriteLine(v);

        bool IsValidValue(string value) => value == firstIterationMessage;

        input += "_Extra";

        Console.WriteLine(simpleDelegate.GetType().FullName);
        simpleDelegate.Invoke();
        Console.WriteLine(valueDelegate.Invoke());
        Console.WriteLine(captureValueDelegate.Invoke());

        Console.WriteLine();
        Console.WriteLine("Delegate iterator:");
        foreach (var value in iterationDelegate().Where(IsValidValue).Append("Final iteration"))
        {
            Console.WriteLine(value);
        }

        Console.WriteLine();
        delegateWithParameter.Invoke("Message from parameterized delegate");
        DelegateInvoker(v =>
        {
            Console.Write(v);
            Console.Write(". Then: ");
            Console.WriteLine(input);
        });
    }
    private static void EventsTest()
    {
        IPlayer enemy = new Enemy("EventEnemy");

        void LocalEnemyEventHander(object? sender, EventArgs e)
        {
            Console.WriteLine("Local enemy \"" + enemy.Name + "\" was killed");
        }

        enemy.Kill();

        enemy.Killed += StaticEnemyEventHander;
        enemy.Killed += LocalEnemyEventHander;
        enemy.Killed += StaticEnemyEventHander;

        Console.WriteLine();
        enemy.Kill();

        enemy.Killed -= LocalEnemyEventHander;
        enemy.Killed -= StaticEnemyEventHander;

        Console.WriteLine();
        enemy.Kill();
    }
    private static void MethodWithDefaultParametersTest()
    {
        PrintMessageNewLine("some message");
    }

    private static void PrintMessageNewLine(string message, bool newLine = true)
    {
        if (newLine)
        {
            Console.WriteLine();
        }

        Console.WriteLine(message);
    }

    private static void StaticEnemyEventHander(object? sender, EventArgs e)
    {
        Console.WriteLine("Static enemy event handler");
    }

    private static bool TryGetZeBlack(string value, out string? result)
    {
        if (value == "zeBlack")
        {
            result = "zeWhite";
            return true;
        }

        result = null;
        return false;
    }
}

public class TestEnumerable : IEnumerable
{
    public bool ThrowException;

    public IEnumerator GetEnumerator()
    {
        return new Enumerator()
        {
            ThrowException = ThrowException
        };
    }

    private class Enumerator : IEnumerator, IDisposable
    {
        public Enumerator()
        {
            Current = 0;
        }

        public object Current { get; private set; }
        public bool ThrowException;

        private int _counter;

        public void Dispose()
        {
            Console.WriteLine("Enumerator disposed");
        }

        public bool MoveNext()
        {
            if (_counter >= 5)
            {
                if (ThrowException)
                {
                    throw new InvalidOperationException("Exception by enumerator");
                }

                return false;
            }

            if (ThrowException)
            {
                _counter += 2;
            }
            else
            {
                _counter++;
            }

            Current = _counter;

            return true;
        }

        public void Reset()
        {
            _counter = 0;
        }
    }
}
public struct ValuesStorage
{
    public int Value;
}
public class Container
{
    public string? Name;
    public int Id;
    public int? NullableId;
}
public class DisposableObject : IDisposable
{
    public DisposableObject(string name)
    {
        _name = name;
        Console.WriteLine("Disposable object \"" + name + "\" created");
    }

    private readonly string _name;

    public void Dispose()
    {
        Console.WriteLine("Object \"" + _name + "\" was successfully disposed!");
    }
}
public struct GenericObject<T>
{
    public GenericObject()
    {
        Size = sizeof(T);
    }

    public int Size;
}
public interface IPlayer
{
    public event EventHandler? Killed;

    public string Name { get; }

    public void PrintMessage();
    public void Kill();
}
public struct ValuePlayer : IPlayer
{
    public ValuePlayer(string name)
    {
        Name = name;
    }

    public event EventHandler? Killed;

    public string Name { get; }

    public void PrintMessage() => Console.WriteLine(Name);

    public override string ToString()
    {
        return Name;
    }
    public void Kill()
    {
        Killed?.Invoke(this, EventArgs.Empty);
    }
}
public class Player : IPlayer
{
    public Player(string name)
    {
        Name = name;
    }

    public event EventHandler? Killed;

    public virtual string Name { get; }

    public virtual void PrintMessage()
    {
        int counter = 0;

        void PrintName()
        {
            counter++;
            Console.WriteLine(ToString());
        }
        
        PrintName();
    }
    public override string ToString()
    {
        return Name;
    }
    public void Kill()
    {
        Killed?.Invoke(this, EventArgs.Empty);
    }
}
public class Enemy : Player
{
    public Enemy(string name) : base(name)
    {
        Killed += OnEnemyKilled;
    }

    public override string Name => "Поедатель миров";

    public override void PrintMessage()
    {
        base.PrintMessage();        
        Console.WriteLine("Фигня №1");
    }
    public void TestInstanceClosure()
    {
        var nameVariable = "Глиномес";

        void PrintMessage()
        {
            Console.WriteLine("My name is " + Name);
            Console.WriteLine("Current type: " + this.GetType());
        }
        void PrintGlinomes()
        {
            Console.WriteLine("Тут я " + nameVariable + ", хотя по паспорту " + Name);
        }
        IEnumerable<string> GetAllGlinomeses(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return i % 2 == 0 ? nameVariable : Name;
            }
        }

        PrintMessage();
        PrintGlinomes();

        Console.WriteLine();
        Console.WriteLine("Главные глиномесы:");

        foreach (var name in GetAllGlinomeses(6))
        {
            Console.WriteLine(name);
        }
    }

    private void OnEnemyKilled(object? sender, EventArgs e)
    {
        if (sender is Enemy enemy)
        {
            Console.WriteLine("Enemy \"" + enemy.Name + "\" killed");
        }
        else
        {
            Console.WriteLine("Someone else was killed");
        }
    }
}