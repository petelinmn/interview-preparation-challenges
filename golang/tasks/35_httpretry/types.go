package httpretry

import (
	"context"
	"time"
)

// Config — настройки повторов.
type Config struct {
	MaxAttempts int
	BaseDelay   time.Duration
	MaxDelay    time.Duration
	// Sleep ждёт d или возвращает ошибку контекста. nil — настоящий таймер.
	Sleep func(ctx context.Context, d time.Duration) error
}
