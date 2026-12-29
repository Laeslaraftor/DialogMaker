namespace DialogMaker.ScriptingExample
{
    internal static class Extensions
    {
        extension(Console)
        {
            public static void RewriteLine(string text)
            {
                Console.SetCursorPosition(0, Console.GetCursorPosition().Top);
                Console.Write(text);

                for (int i = 0; i < Console.WindowWidth - text.Length; i++)
                {
                    Console.Write(' ');
                }

                Console.WriteLine();
            }
        }
    }
}
