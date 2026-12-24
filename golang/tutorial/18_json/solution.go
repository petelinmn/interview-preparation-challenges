//go:build solution

package jsonlesson

import (
	"encoding/json"
	"fmt"
	"io"
	"math"
	"strconv"
	"strings"
)

func EncodeUser(u User) (string, error) {
	b, err := json.Marshal(u)
	if err != nil {
		return "", err
	}
	return string(b), nil
}

// Разбор. Decoder читает поток значений, поэтому после первого значения
// спрашиваем следующий токен: если он не io.EOF, в хвосте мусор.
func DecodeUser(s string) (User, error) {
	var u User
	dec := json.NewDecoder(strings.NewReader(s))
	dec.DisallowUnknownFields()
	if err := dec.Decode(&u); err != nil {
		return User{}, err
	}
	if _, err := dec.Token(); err != io.EOF {
		return User{}, ErrTrailingData
	}
	return u, nil
}

func NumberField(s, key string) (float64, bool) {
	var m map[string]any
	if err := json.Unmarshal([]byte(s), &m); err != nil {
		return 0, false
	}
	f, ok := m[key].(float64) // чтение из nil-карты и отсутствующий ключ дают ok == false
	return f, ok
}

func (c Cents) MarshalJSON() ([]byte, error) {
	n := int(c)
	sign := ""
	if n < 0 {
		sign = "-"
		n = -n
	}
	return []byte(fmt.Sprintf("%s%d.%02d", sign, n/100, n%100)), nil
}

// Разбор. Строку в кавычках ParseFloat не примет, поэтому строки отвергаются
// сами собой: сообщение об ошибке оборачивает ошибку разбора.
func (c *Cents) UnmarshalJSON(b []byte) error {
	s := string(b)
	if s == "null" {
		return nil
	}
	f, err := strconv.ParseFloat(s, 64)
	if err != nil {
		return fmt.Errorf("cents: invalid number %s: %w", s, err)
	}
	*c = Cents(math.Round(f * 100))
	return nil
}
