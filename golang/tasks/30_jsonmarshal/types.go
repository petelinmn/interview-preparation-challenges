package jsonmarshal

import "time"

// Duration — длительность, сериализуемая строкой.
type Duration time.Duration

// Money — деньги в копейках.
type Money int64

// Status — статус заказа.
type Status int

const (
	Pending Status = iota
	Active
	Closed
)

// Event — пример структуры с кастомными типами.
type Event struct {
	ID      int       `json:"id"`
	At      time.Time `json:"at"`
	Timeout Duration  `json:"timeout"`
	Price   Money     `json:"price"`
	State   Status    `json:"state"`
	Note    *string   `json:"note,omitempty"`
}
