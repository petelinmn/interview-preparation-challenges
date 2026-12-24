//go:build solution

package httpretry

import (
	"context"
	"io"
	"net/http"
	"strconv"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 35. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: jitter, бюджет повторов, общий дедлайн, учёт
// Retry-After в формате даты, метрики.
//
// Разбор.
//   - Повторять можно только то, что безопасно: идемпотентные методы или
//     запросы с Idempotency-Key. Повтор POST без ключа может создать
//     дубликат заказа.
//   - Тело запроса — поток, читаемый один раз. Для повтора нужен
//     req.GetBody (net/http заполняет его для bytes.Reader/strings.Reader). Если
//     его нет, повторять нельзя.
//   - Каждая попытка использует req.Clone(ctx) — RoundTripper не должен
//     менять входной запрос.
//   - Перед повтором ответ нужно дочитать до конца и закрыть: иначе TCP-
//     соединение не вернётся в пул keep-alive и повторы будут течь
//     соединениями.
//   - Экспоненциальная задержка с потолком; Retry-After сервера может
//     только увеличить паузу (но не выше MaxDelay).
//   - Sleep внедряется, чтобы тесты не ждали по-настоящему; реальный Sleep
//     слушает ctx.Done(), иначе отмена не прервёт ожидание.
//   - Транспортную ошибку из-за отмены контекста не повторяем: пользователь
//     уже ушёл.
//
// Что обычно спрашивают дальше:
//   - Jitter против «стада» повторов, hedged requests, circuit breaker.
// ============================================================================

type transport struct {
	base http.RoundTripper
	cfg  Config
}

func NewTransport(base http.RoundTripper, cfg Config) http.RoundTripper {
	if base == nil {
		base = http.DefaultTransport
	}
	if cfg.MaxAttempts <= 0 {
		cfg.MaxAttempts = 3
	}
	if cfg.BaseDelay <= 0 {
		cfg.BaseDelay = 100 * time.Millisecond
	}
	if cfg.MaxDelay <= 0 {
		cfg.MaxDelay = 5 * time.Second
	}
	if cfg.Sleep == nil {
		cfg.Sleep = func(ctx context.Context, d time.Duration) error {
			t := time.NewTimer(d)
			defer t.Stop()
			select {
			case <-t.C:
				return nil
			case <-ctx.Done():
				return ctx.Err()
			}
		}
	}
	return &transport{base: base, cfg: cfg}
}

func retryableStatus(code int) bool {
	switch code {
	case http.StatusTooManyRequests, http.StatusBadGateway, http.StatusServiceUnavailable, http.StatusGatewayTimeout:
		return true
	}
	return false
}

func retryableMethod(req *http.Request) bool {
	switch req.Method {
	case http.MethodGet, http.MethodHead, http.MethodOptions, http.MethodPut, http.MethodDelete:
		return true
	}
	return req.Header.Get("Idempotency-Key") != ""
}

func (t *transport) delay(attempt int, resp *http.Response) time.Duration {
	d := t.cfg.BaseDelay
	for i := 1; i < attempt && d < t.cfg.MaxDelay; i++ {
		d *= 2
	}
	if resp != nil {
		if secs, err := strconv.Atoi(resp.Header.Get("Retry-After")); err == nil && secs > 0 {
			if ra := time.Duration(secs) * time.Second; ra > d {
				d = ra
			}
		}
	}
	if d > t.cfg.MaxDelay {
		d = t.cfg.MaxDelay
	}
	return d
}

func (t *transport) RoundTrip(req *http.Request) (*http.Response, error) {
	ctx := req.Context()
	canRetry := retryableMethod(req) && (req.Body == nil || req.Body == http.NoBody || req.GetBody != nil)
	for attempt := 1; ; attempt++ {
		r := req.Clone(ctx)
		if attempt > 1 && req.GetBody != nil {
			body, err := req.GetBody()
			if err != nil {
				return nil, err
			}
			r.Body = body
		}
		resp, err := t.base.RoundTrip(r)

		again := canRetry && attempt < t.cfg.MaxAttempts
		if err != nil {
			if ctx.Err() != nil {
				return nil, ctx.Err()
			}
			if !again {
				return nil, err
			}
		} else {
			if !again || !retryableStatus(resp.StatusCode) {
				return resp, nil
			}
		}

		wait := t.delay(attempt, resp)
		if resp != nil {
			_, _ = io.Copy(io.Discard, resp.Body)
			_ = resp.Body.Close()
		}
		if err := t.cfg.Sleep(ctx, wait); err != nil {
			return nil, err
		}
	}
}
