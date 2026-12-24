//go:build solution

package calc

import (
	"math"
	"strconv"
)

// ============================================================================
// РЕШЕНИЕ задачи 32. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: набор операторов и функций, точность, компиляция в
// AST для многократного вычисления, локализация чисел.
//
// Разбор.
//   - Рекурсивный спуск: каждому уровню приоритета — своя функция; приоритет
//     «зашит» в структуре вызовов (expr → term → unary → power → atom).
//   - Левоассоциативность — цикл «while встречаем оператор». Правоассоциативная
//     степень — рекурсия вправо: power = atom ['^' unary], поэтому 2^3^2 = 2^9,
//     а 2^-1 работает (справа разрешён унарный минус). Унарный минус ниже
//     степени: -2^2 = -(2^2) = -4.
//   - Ошибки возвращаем, а не паникуем: парсер хранит первую ошибку
//     (p.err) и все функции быстро выходят; публичный Eval конвертирует её в
//     *EvalError с позицией.
//   - Глубина ограничена счётчиком: иначе 100 000 открывающих скобок
//     переполнят стек горутины и уронят процесс (stack overflow — не panic,
//     его нельзя перехватить recover).
//   - Деление на ноль и sqrt(<0) проверяем явно: float даёт Inf/NaN, а это
//     молчаливая порча результата.
//   - Для сообщений полезны позиции: пользователь видит, где ошибка.
//
// Что обычно спрашивают дальше:
//   - AST и вычисление отдельно, алгоритм shunting-yard, go/parser для
//     готовых выражений Go.
// ============================================================================

const maxDepth = 200

type parser struct {
	s     string
	pos   int
	vars  map[string]float64
	depth int
	err   *EvalError
}

func (p *parser) fail(pos int, msg string) float64 {
	if p.err == nil {
		p.err = &EvalError{Pos: pos, Msg: msg}
	}
	return 0
}

func (p *parser) skip() {
	for p.pos < len(p.s) && (p.s[p.pos] == ' ' || p.s[p.pos] == '\t' || p.s[p.pos] == '\n') {
		p.pos++
	}
}

func (p *parser) peek() byte {
	p.skip()
	if p.pos < len(p.s) {
		return p.s[p.pos]
	}
	return 0
}

func (p *parser) expr() float64 {
	v := p.term()
	for p.err == nil {
		c := p.peek()
		if c != '+' && c != '-' {
			return v
		}
		p.pos++
		r := p.term()
		if c == '+' {
			v += r
		} else {
			v -= r
		}
	}
	return v
}

func (p *parser) term() float64 {
	v := p.unary()
	for p.err == nil {
		c := p.peek()
		if c != '*' && c != '/' && c != '%' {
			return v
		}
		opPos := p.pos
		p.pos++
		r := p.unary()
		if p.err != nil {
			return 0
		}
		switch c {
		case '*':
			v *= r
		case '/':
			if r == 0 {
				return p.fail(opPos, "division by zero")
			}
			v /= r
		case '%':
			if r == 0 {
				return p.fail(opPos, "division by zero")
			}
			v = math.Mod(v, r)
		}
	}
	return v
}

func (p *parser) unary() float64 {
	if p.peek() == '-' {
		p.pos++
		p.depth++
		if p.depth > maxDepth {
			return p.fail(p.pos, "expression is nested too deeply")
		}
		v := p.unary()
		p.depth--
		return -v
	}
	return p.power()
}

func (p *parser) power() float64 {
	base := p.atom()
	if p.err == nil && p.peek() == '^' {
		opPos := p.pos
		p.pos++
		p.depth++
		if p.depth > maxDepth {
			return p.fail(p.pos, "expression is nested too deeply")
		}
		exp := p.unary()
		p.depth--
		if p.err != nil {
			return 0
		}
		r := math.Pow(base, exp)
		if math.IsNaN(r) || math.IsInf(r, 0) {
			return p.fail(opPos, "invalid power")
		}
		return r
	}
	return base
}

func isIdentStart(c byte) bool {
	return c == '_' || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
}

func isDigit(c byte) bool { return c >= '0' && c <= '9' }

func (p *parser) atom() float64 {
	c := p.peek()
	start := p.pos
	switch {
	case c == 0:
		return p.fail(p.pos, "unexpected end of expression")
	case c == '(':
		p.pos++
		p.depth++
		if p.depth > maxDepth {
			return p.fail(start, "expression is nested too deeply")
		}
		v := p.expr()
		p.depth--
		if p.err != nil {
			return 0
		}
		if p.peek() != ')' {
			return p.fail(p.pos, "missing closing parenthesis")
		}
		p.pos++
		return v
	case isDigit(c) || c == '.':
		for p.pos < len(p.s) && (isDigit(p.s[p.pos]) || p.s[p.pos] == '.') {
			p.pos++
		}
		v, err := strconv.ParseFloat(p.s[start:p.pos], 64)
		if err != nil {
			return p.fail(start, "invalid number "+strconv.Quote(p.s[start:p.pos]))
		}
		return v
	case isIdentStart(c):
		for p.pos < len(p.s) && (isIdentStart(p.s[p.pos]) || isDigit(p.s[p.pos])) {
			p.pos++
		}
		name := p.s[start:p.pos]
		if p.peek() == '(' {
			return p.call(name, start)
		}
		v, ok := p.vars[name]
		if !ok {
			return p.fail(start, "unknown variable "+strconv.Quote(name))
		}
		return v
	}
	return p.fail(p.pos, "unexpected character "+strconv.QuoteRune(rune(c)))
}

func (p *parser) call(name string, start int) float64 {
	p.pos++ // '('
	p.depth++
	if p.depth > maxDepth {
		return p.fail(start, "expression is nested too deeply")
	}
	var args []float64
	if p.peek() == ')' {
		p.pos++
	} else {
		for {
			args = append(args, p.expr())
			if p.err != nil {
				return 0
			}
			c := p.peek()
			if c == ',' {
				p.pos++
				continue
			}
			if c == ')' {
				p.pos++
				break
			}
			return p.fail(p.pos, "expected ',' or ')'")
		}
	}
	p.depth--
	need := func(n int) bool {
		if len(args) != n {
			p.fail(start, name+": wrong number of arguments")
			return false
		}
		return true
	}
	switch name {
	case "min", "max":
		if len(args) == 0 {
			return p.fail(start, name+": wrong number of arguments")
		}
		r := args[0]
		for _, a := range args[1:] {
			if (name == "min" && a < r) || (name == "max" && a > r) {
				r = a
			}
		}
		return r
	case "abs":
		if !need(1) {
			return 0
		}
		return math.Abs(args[0])
	case "sqrt":
		if !need(1) {
			return 0
		}
		if args[0] < 0 {
			return p.fail(start, "sqrt of a negative number")
		}
		return math.Sqrt(args[0])
	case "pow":
		if !need(2) {
			return 0
		}
		r := math.Pow(args[0], args[1])
		if math.IsNaN(r) || math.IsInf(r, 0) {
			return p.fail(start, "invalid power")
		}
		return r
	}
	return p.fail(start, "unknown function "+strconv.Quote(name))
}

func Eval(expr string, vars map[string]float64) (float64, error) {
	p := &parser{s: expr, vars: vars}
	if p.peek() == 0 {
		return 0, &EvalError{Pos: 0, Msg: "empty expression"}
	}
	v := p.expr()
	if p.err == nil && p.peek() != 0 {
		p.fail(p.pos, "unexpected character "+strconv.QuoteRune(rune(p.peek())))
	}
	if p.err != nil {
		return 0, p.err
	}
	return v, nil
}
