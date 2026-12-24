//go:build !solution

package jsonmarshal

import "time"

// ============================================================================
// Задача 30: свои MarshalJSON / UnmarshalJSON
// ============================================================================
//
// Контекст. Внешний API присылает странные форматы: длительности строкой
// "1h30m", деньги в копейках числом, статус цифрой, nullable-поля. Нужно
// описать типы так, чтобы encoding/json работал «из коробки».
//
// Требования:
//  1. Duration (обёртка над time.Duration): JSON — строка "1h30m0s"
//     (Duration.String()). Разбор: строка через time.ParseDuration; число
//     (секунды, может быть дробным) тоже допускается; null — нулевое значение;
//     остальное — ошибка.
//  2. Money (хранит копейки int64): JSON — строка "12.50" (всегда ровно две
//     цифры, знак минус допустим: "-0.05"). Разбор принимает строку "12.5",
//     "12", "-0.05" и число 12.5; больше двух знаков после точки -> ошибка
//     (не округлять!). Никаких float при хранении и печати.
//  3. Status (iota: Pending, Active, Closed): JSON — строка "pending",
//     "active", "closed". Неизвестная строка при разборе — ошибка с текстом
//     `unknown status "xyz"`. Реализуй через encoding.TextMarshaler /
//     TextUnmarshaler: тогда Status работает и как ключ map[Status]int.
//  4. Event — структура {ID int, At time.Time, Timeout Duration, Price Money,
//     State Status, Note *string}. JSON-имена: id, at, timeout, price, state,
//     note. Поле note пропускается, если nil (omitempty); price всегда пишется.
//  5. UnmarshalEvent(data []byte) (Event, error): строгий разбор —
//     неизвестные поля запрещены, после значения не должно быть мусора.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Точность денег? Поддерживать ли
//      научную нотацию? Обратная совместимость формата?)
//   - Value- или pointer-получатель для MarshalJSON? Что будет с полем-значением,
//      если метод определён на указателе?
//   - Почему деньги нельзя хранить в float64?
//
// Проверка:  go test ./tasks/30_jsonmarshal
//            go test -tags solution ./tasks/30_jsonmarshal   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. Для Duration в UnmarshalJSON сначала проверь первый байт: '"' — строка,
//     'n' — null, иначе число.
//  2. Money: разбери целую и дробную часть как строки, а не через ParseFloat.
// ============================================================================

var _ = time.Second

func (d Duration) MarshalJSON() ([]byte, error)  { panic("not implemented") }
func (d *Duration) UnmarshalJSON(b []byte) error { panic("not implemented") }

func (m Money) MarshalJSON() ([]byte, error)  { panic("not implemented") }
func (m *Money) UnmarshalJSON(b []byte) error { panic("not implemented") }

func (s Status) MarshalText() ([]byte, error)  { panic("not implemented") }
func (s *Status) UnmarshalText(b []byte) error { panic("not implemented") }

func UnmarshalEvent(data []byte) (Event, error) { panic("not implemented") }
