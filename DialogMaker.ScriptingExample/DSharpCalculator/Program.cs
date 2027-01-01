using System;
using System.Collections.Generic;

public class Program
{
    public static void Main()
    {
        while (Execute());
    }

    private static bool Execute()
    {
        Console.Write("> ");
        var value = Console.ReadLine();

        if (value == "exit")
        {
            return false;
        }
        else if (value == "clear")
        {
            Console.Clear();
            return true;
        }

        try
        {
            var result = Evaluate(value);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(result);
            Console.ResetColor();
        }
        catch (Exception error)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(error.GetType().Name + ": " + error.Message);
            Console.ResetColor();
        }

        return true;
    }

    static double Evaluate(string expr)
    {
        expr = expr.Trim();

        if (expr.Length == 0)
        {
            throw new ArgumentException("Пустое выражение", nameof(expr));
        }

        List<string> tokens = Tokenize(expr);
        int position = 0;
        double result = ParseExpression(tokens, ref position);

        if (position < tokens.Count)
        {
            throw new ExpressionException("Лишний токен: " + tokens[position] + " (" + position + ") из " + string.Join(", ", tokens));
        }

        return result;
    }

    // Уровень 0: | (низший приоритет)
    static double ParseExpression(List<string> tokens, ref int position)
    {
        double left = ParseBitOr(tokens, ref position);
        return left;
    }

    // Уровень 1: |
    static double ParseBitOr(List<string> tokens, ref int position)
    {
        double left = ParseBitXor(tokens, ref position);
        while (position < tokens.Count && tokens[position] == "|")
        {
            position++;
            double right = ParseBitXor(tokens, ref position);
            left = (long)left | (long)right;
        }
        return left;
    }

    // Уровень 2: ^ — но у нас ^ это степень, поэтому битовый XOR не поддерживаем
    static double ParseBitXor(List<string> tokens, ref int position)
    {
        double left = ParseBitAnd(tokens, ref position);
        return left;
    }

    // Уровень 3: &
    static double ParseBitAnd(List<string> tokens, ref int position)
    {
        double left = ParseShift(tokens, ref position);
        while (position < tokens.Count && tokens[position] == "&")
        {
            position++;
            double right = ParseShift(tokens, ref position);
            left = (long)left & (long)right;
        }
        return left;
    }

    // Уровень 4: << и >>
    static double ParseShift(List<string> tokens, ref int position)
    {
        double left = ParseAddSub(tokens, ref position);
        while (position < tokens.Count && (tokens[position] == "<<" || tokens[position] == ">>"))
        {
            string op = tokens[position];
            position++;
            double right = ParseAddSub(tokens, ref position);
            if (op == "<<")
            {
                left = (long)left << (int)right;
            }
            else
            {
                left = (long)left >> (int)right;
            }
        }
        return left;
    }

    // Уровень 5: + и -
    static double ParseAddSub(List<string> tokens, ref int position)
    {
        double left = ParseMulDiv(tokens, ref position);
        while (position < tokens.Count && (tokens[position] == "+" || tokens[position] == "-"))
        {
            string op = tokens[position];
            position++;
            double right = ParseMulDiv(tokens, ref position);
            if (op == "+")
            {
                left = left + right;
            }
            else
            {
                left = left - right;
            }
        }
        return left;
    }

    // Уровень 6: * и /
    static double ParseMulDiv(List<string> tokens, ref int position)
    {
        double left = ParsePower(tokens, ref position);
        while (position < tokens.Count && (tokens[position] == "*" || tokens[position] == "/"))
        {
            string op = tokens[position];
            position++;
            double right = ParsePower(tokens, ref position);
            if (op == "*")
            {
                left = left * right;
            }
            else
            {
                if (right == 0)
                {
                    throw new DivideByZeroException("Деление на ноль");
                }
                left = left / right;
            }
        }
        return left;
    }

    // Уровень 7: ^ (степень) — право-ассоциативный
    static double ParsePower(List<string> tokens, ref int position)
    {
        double left = ParseUnary(tokens, ref position);
        if (position < tokens.Count && tokens[position] == "^")
        {
            position++;
            double right = ParsePower(tokens, ref position);
            return Math.Pow(left, right);
        }
        return left;
    }

    // Уровень 8: унарный минус/плюс
    static double ParseUnary(List<string> tokens, ref int position)
    {
        if (position < tokens.Count && tokens[position] == "-")
        {
            position++;
            return -ParseUnary(tokens, ref position);
        }
        if (position < tokens.Count && tokens[position] == "+")
        {
            position++;
            return ParseUnary(tokens, ref position);
        }
        return ParsePrimary(tokens, ref position);
    }

    // Уровень 9: число или выражение в скобках
    static double ParsePrimary(List<string> tokens, ref int position)
    {
        if (position >= tokens.Count)
        {
            throw new ArgumentException("Неожиданный конец выражения", nameof(position));
        }

        string token = tokens[position];

        if (token == "(")
        {
            position++;
            double value = ParseExpression(tokens, ref position);
            if (position >= tokens.Count || tokens[position] != ")")
            {
                throw new ExpressionException("Не закрыта скобка");
            }
            position++;
            return value;
        }

        if (token == ")")
        {
            throw new ExpressionException("Лишняя закрывающая скобка");
        }

        double number;
        if (!double.TryParse(token, out number))
        {
            throw new ExpressionException("Ожидалось число, получено: " + token);
        }

        position++;
        return number;
    }

    static List<string> Tokenize(string expr)
    {
        List<string> tokens = new List<string>();
        int i = 0;

        while (i < expr.Length)
        {
            char c = expr[i];

            if (c == ' ')
            {
                i++;
                continue;
            }

            if (char.IsDigit(c) || c == '.')
            {
                int start = i;
                while (i < expr.Length && (char.IsDigit(expr[i]) || expr[i] == '.'))
                {
                    i++;
                }
                tokens.Add(expr.Substring(start, i - start));
                continue;
            }

            // Двухсимвольные операторы
            if (i + 1 < expr.Length)
            {
                string two = expr.Substring(i, 2);
                if (two == "<<" || two == ">>")
                {
                    tokens.Add(two);
                    i += 2;
                    continue;
                }
            }

            int operatorIndex = "+-*/^&|()".IndexOf(c);
            if (operatorIndex >= 0)
            {
                tokens.Add(c.ToString());
                i++;
                continue;
            }

            throw new ExpressionException("Некорректный символ: " + c);
        }

        return tokens;
    }

    private sealed class ExpressionException : Exception
    {
        public ExpressionException(string message) : base(message)
        {
        }
    }
}