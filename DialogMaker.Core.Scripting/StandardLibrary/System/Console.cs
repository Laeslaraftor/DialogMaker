namespace System;

public static class Console
{
    public static ConsoleColor BackgroundColor
    {
        get => (ConsoleColor)GetBackgroundColor();
        set => SetBackgroundColor(value);
    }
    public static ConsoleColor ForegroundColor
    {
        get => (ConsoleColor)GetForegroundColor();
        set => SetForegroundColor(value);
    }

    public static extern void Write(string text);
    public static extern void WriteLine(string text);
    public static extern void WriteLine(char text);
    public static void WriteLine(object? obj)
    {
        if (obj == null)
        {
            WriteLine();
            return;
        }

        WriteLine(obj.ToString());
    }
    public static extern void WriteLine();
    public static extern string ReadLine();
    public static extern void Clear();
    public static extern void ResetColor();

    private static extern void SetBackgroundColor(ConsoleColor color);
    private static extern int GetBackgroundColor();
    private static extern void SetForegroundColor(ConsoleColor color);
    private static extern int GetForegroundColor();
}