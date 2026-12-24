//go:build !solution

package jsonlesson

// ============================================================================
// Урок 18: JSON. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/18_json
//           go test -tags solution ./tutorial/18_json   (против решения)
//
// ============================================================================

// EncodeUser возвращает JSON пользователя строкой. Теги в types.go уже
// заданы: User{ID: 1, Name: "Ann"} -> `{"id":1,"name":"Ann"}`. Пароль в
// результат попадать не должен (за это отвечает тег `json:"-"`).
func EncodeUser(u User) (string, error) {
	panic("not implemented")
}

// DecodeUser разбирает JSON в User строго:
//   - неизвестные поля — ошибка;
//   - несоответствие типа (например, "id": "1") — ошибка, из которой
//     errors.As достаёт *json.UnmarshalTypeError;
//   - любые данные после значения (кроме пробелов) — ErrTrailingData.
//
// Подсказка: json.NewDecoder(strings.NewReader(s)), DisallowUnknownFields,
// после Decode проверь, что dec.Token() вернул io.EOF.
func DecodeUser(s string) (User, error) {
	panic("not implemented")
}

// NumberField разбирает JSON-объект в map[string]any и возвращает число по
// ключу key. Если JSON некорректен, ключа нет или значение не число,
// возвращает 0, false. Для чисел any хранит float64.
func NumberField(s, key string) (float64, bool) {
	panic("not implemented")
}

// MarshalJSON выводит сумму как десятичное число с двумя знаками:
// Cents(1234) -> 12.34, Cents(5) -> 0.05, Cents(-5) -> -0.05, Cents(200) -> 2.00.
// Результат — валидный JSON-литерал числа (без кавычек).
//
// Подсказка: знак, целая часть n/100, дробная n%100 с fmt "%02d".
func (c Cents) MarshalJSON() ([]byte, error) {
	panic("not implemented")
}

// UnmarshalJSON принимает JSON-число (12.34, 12, -0.05) и сохраняет копейки,
// округляя до ближайшей (math.Round). Строки и другие типы — ошибка.
// Значение null — ничего не делает (соглашение для UnmarshalJSON).
func (c *Cents) UnmarshalJSON(b []byte) error {
	panic("not implemented")
}
