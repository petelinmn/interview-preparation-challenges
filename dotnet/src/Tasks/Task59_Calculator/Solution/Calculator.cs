using System.Globalization;

namespace Tasks.Task59_Calculator.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 59. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Рекурсивный спуск. Грамматика (от низшего приоритета к высшему):
//
//   expression := term   (('+' | '-') term)*
//   term       := factor (('*' | '/') factor)*
//   factor     := ('-' | '+') factor | '(' expression ')' | number
//
// Каждое правило — один метод; повторение "(...)*" — цикл. Из-за цикла
// операции одного приоритета считаются слева направо (левая ассоциативность),
// а длинная цепочка "1+1+1+..." не создаёт глубокой рекурсии — только вложенные
// скобки и подряд идущие унарные знаки углубляют стек.
//
// После разбора всего выражения проверяем, что вход закончился: иначе "2 3"
// разобралось бы как "2" с лишним хвостом.
//
// Деление на ноль для double дало бы Infinity, поэтому проверяем явно.
//
// Число читаем вручную (цифры и точки), затем double.Parse c InvariantCulture:
// "1.2.3" тогда превратится в число "1.2" и остаток ".3" — ошибка хвоста.
//
// Альтернатива — shunting-yard: два стека (чисел и операций) и таблица
// приоритетов; удобна, когда операций много и они задаются данными.
// ============================================================================

public static class Calculator
{
    public static double Evaluate(string expression)
    {
        ArgumentNullException.ThrowIfNull(expression);

        var parser = new Parser(expression);
        var result = parser.ParseExpression();
        parser.SkipWhitespace();
        if (!parser.AtEnd) throw new FormatException($"Unexpected '{parser.Current}' at position {parser.Position}.");

        return result;
    }

    private sealed class Parser(string text)
    {
        private int _position;

        public int Position => _position;

        public bool AtEnd => _position >= text.Length;

        public char Current => text[_position];

        public void SkipWhitespace()
        {
            while (!AtEnd && char.IsWhiteSpace(Current)) _position++;
        }

        public double ParseExpression()
        {
            var value = ParseTerm();
            while (TryTake('+', '-', out var op))
            {
                var right = ParseTerm();
                value = op == '+' ? value + right : value - right;
            }

            return value;
        }

        private double ParseTerm()
        {
            var value = ParseFactor();
            while (TryTake('*', '/', out var op))
            {
                var right = ParseFactor();
                if (op == '*')
                {
                    value *= right;
                }
                else
                {
                    if (right == 0) throw new DivideByZeroException();
                    value /= right;
                }
            }

            return value;
        }

        private double ParseFactor()
        {
            if (TryTake('-', '-', out _)) return -ParseFactor();
            if (TryTake('+', '+', out _)) return ParseFactor();

            if (TryTake('(', '(', out _))
            {
                var inner = ParseExpression();
                if (!TryTake(')', ')', out _)) throw new FormatException("')' expected.");
                return inner;
            }

            return ParseNumber();
        }

        private double ParseNumber()
        {
            SkipWhitespace();
            var start = _position;
            while (!AtEnd && (char.IsAsciiDigit(Current) || Current == '.')) _position++;

            if (start == _position) throw new FormatException($"Number expected at position {start}.");

            var token = text.AsSpan(start, _position - start);
            if (!double.TryParse(token, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
                throw new FormatException($"Invalid number '{token}'.");

            return number;
        }

        private bool TryTake(char first, char second, out char taken)
        {
            SkipWhitespace();
            if (!AtEnd && (Current == first || Current == second))
            {
                taken = Current;
                _position++;
                return true;
            }

            taken = default;
            return false;
        }
    }
}
