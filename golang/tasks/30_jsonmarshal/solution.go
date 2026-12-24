//go:build solution

package jsonmarshal

import (
	"bytes"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"strconv"
	"strings"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 30. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: точность денег, формат валюты, научная нотация,
// обратная совместимость.
//
// Разбор.
//   - MarshalJSON на ЗНАЧЕНИИ (value receiver) работает и для значений, и для
//     указателей; на указателе — только когда поле адресуемо (иначе
//     encoding/json печатает «как есть», тихо игнорируя метод). Поэтому
//     Marshal* — на значении, Unmarshal* — на указателе.
//   - Деньги: целое число копеек + разбор строки по частям. float64 не умеет
//     точно хранить 0.1, а «12.50» — это 1250. Лишние знаки отвергаем, а не
//     округляем: молча потерять копейки хуже, чем вернуть ошибку.
//   - Крайний случай "-0.05": целая часть "-0" равна нулю, поэтому знак надо
//     брать из строки, а не из числа.
//   - Status через TextMarshaler: encoding/json применяет его и для значений, и
//     для ключей map — бесплатно. Ошибка содержит исходную строку.
//   - Строгий разбор: Decoder.DisallowUnknownFields + проверка, что после
//     значения входной поток пуст (иначе `{} мусор` принимался бы).
//   - Число в Duration читаем через json.Number, не float64, чтобы не терять
//     точность на больших значениях.
//
// Что обычно спрашивают дальше:
//   - json.RawMessage, отложенный разбор, omitzero (Go 1.24), encoding/json/v2.
// ============================================================================

func (d Duration) MarshalJSON() ([]byte, error) {
	return json.Marshal(time.Duration(d).String())
}

func (d *Duration) UnmarshalJSON(b []byte) error {
	b = bytes.TrimSpace(b)
	if len(b) == 0 {
		return errors.New("empty duration")
	}
	switch b[0] {
	case 'n':
		if string(b) != "null" {
			return fmt.Errorf("invalid duration %s", b)
		}
		*d = 0
		return nil
	case '"':
		var s string
		if err := json.Unmarshal(b, &s); err != nil {
			return err
		}
		v, err := time.ParseDuration(s)
		if err != nil {
			return fmt.Errorf("invalid duration %q: %w", s, err)
		}
		*d = Duration(v)
		return nil
	default:
		var n json.Number
		if err := json.Unmarshal(b, &n); err != nil {
			return fmt.Errorf("invalid duration %s", b)
		}
		f, err := n.Float64()
		if err != nil {
			return fmt.Errorf("invalid duration %s", b)
		}
		*d = Duration(f * float64(time.Second))
		return nil
	}
}

func (m Money) MarshalJSON() ([]byte, error) {
	v := int64(m)
	sign := ""
	if v < 0 {
		sign = "-"
		v = -v
	}
	return json.Marshal(fmt.Sprintf("%s%d.%02d", sign, v/100, v%100))
}

func parseMoney(s string) (Money, error) {
	orig := s
	neg := false
	if strings.HasPrefix(s, "-") {
		neg = true
		s = s[1:]
	}
	whole, frac, _ := strings.Cut(s, ".")
	if whole == "" || len(frac) > 2 || strings.ContainsAny(whole+frac, "+-eE ") {
		return 0, fmt.Errorf("invalid money %q", orig)
	}
	for _, part := range []string{whole, frac} {
		for _, r := range part {
			if r < '0' || r > '9' {
				return 0, fmt.Errorf("invalid money %q", orig)
			}
		}
	}
	for len(frac) < 2 {
		frac += "0"
	}
	w, err := strconv.ParseInt(whole, 10, 64)
	if err != nil {
		return 0, fmt.Errorf("invalid money %q", orig)
	}
	f, _ := strconv.ParseInt(frac, 10, 64)
	total := w*100 + f
	if neg {
		total = -total
	}
	return Money(total), nil
}

func (m *Money) UnmarshalJSON(b []byte) error {
	b = bytes.TrimSpace(b)
	var s string
	if len(b) > 0 && b[0] == '"' {
		if err := json.Unmarshal(b, &s); err != nil {
			return err
		}
	} else {
		var n json.Number
		if err := json.Unmarshal(b, &n); err != nil {
			return fmt.Errorf("invalid money %s", b)
		}
		s = n.String()
	}
	v, err := parseMoney(s)
	if err != nil {
		return err
	}
	*m = v
	return nil
}

var statusNames = [...]string{"pending", "active", "closed"}

func (s Status) MarshalText() ([]byte, error) {
	if s < 0 || int(s) >= len(statusNames) {
		return nil, fmt.Errorf("invalid status %d", int(s))
	}
	return []byte(statusNames[s]), nil
}

func (s *Status) UnmarshalText(b []byte) error {
	for i, name := range statusNames {
		if string(b) == name {
			*s = Status(i)
			return nil
		}
	}
	return fmt.Errorf("unknown status %q", string(b))
}

func UnmarshalEvent(data []byte) (Event, error) {
	var e Event
	dec := json.NewDecoder(bytes.NewReader(data))
	dec.DisallowUnknownFields()
	if err := dec.Decode(&e); err != nil {
		return Event{}, err
	}
	if _, err := dec.Token(); err != io.EOF {
		return Event{}, errors.New("unexpected data after JSON value")
	}
	return e, nil
}
