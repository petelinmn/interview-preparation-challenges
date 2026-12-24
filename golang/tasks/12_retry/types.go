package retry

import (
	"errors"
	"time"
)

// Policy задаёт правила повторов.
type Policy struct {
	// MaxAttempts — общее число попыток, включая первую (>= 1).
	MaxAttempts int
	// BaseDelay — пауза перед второй попыткой; дальше удваивается.
	BaseDelay time.Duration
	// MaxDelay — потолок паузы. 0 — без потолка.
	MaxDelay time.Duration
	// Retryable решает, стоит ли повторять ошибку. nil — повторять любую.
	Retryable func(error) bool
}

type permanentError struct{ err error }

func (e *permanentError) Error() string { return e.err.Error() }
func (e *permanentError) Unwrap() error { return e.err }

// Permanent помечает ошибку как «повторять бессмысленно».
func Permanent(err error) error {
	if err == nil {
		return nil
	}
	return &permanentError{err: err}
}

// IsPermanent сообщает, помечена ли ошибка (на любой глубине обёрток).
func IsPermanent(err error) bool {
	var p *permanentError
	return errors.As(err, &p)
}
