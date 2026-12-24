//go:build solution

package retry

import (
	"context"
	"errors"
	"fmt"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 12. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Идемпотентна ли операция? Повтор неидемпотентного вызова (платёж,
//     отправка письма) без ключа идемпотентности опасен.
//   - Jitter: если тысяча клиентов упала одновременно, они же и повторят
//     одновременно и снова положат сервис. Случайная добавка к паузе
//     (например, ±20%) размазывает нагрузку. Здесь не включён, чтобы тесты были
//     детерминированы; в реальном коде нужен.
//   - Общий лимит времени: обычно передают ctx с таймаутом.
//
// Разбор.
//   - Пауза растёт экспоненциально (1, 2, 4, ... от базовой), чтобы дать
//     упавшему сервису шанс восстановиться; потолок не даёт ждать часами.
//   - Ожидание — через таймер и select с ctx.Done(): time.Sleep нельзя прервать,
//     и отмена запроса не освободила бы горутину.
//   - Для отмены возвращаем errors.Join(ctx.Err(), lastErr): вызывающий может
//     проверить и «нас отменили», и «что было не так до этого».
//   - Постоянные ошибки (неверный запрос, 4xx) повторять бессмысленно, а
//     Permanent позволяет вызывающему сказать об этом явно.
//   - Исчерпание попыток оборачиваем через %w, не теряя исходную ошибку.
//
// Что обычно спрашивают дальше:
//   - Как добавить jitter и протестировать недетерминированную паузу?
//   - Retry-After от сервера вместо своей паузы.
//   - Связь с circuit breaker: когда лучше перестать пробовать совсем.
// ============================================================================

func Do(ctx context.Context, policy Policy, fn func(context.Context) error) error {
	if policy.MaxAttempts < 1 {
		return errors.New("retry: MaxAttempts must be >= 1")
	}
	if err := ctx.Err(); err != nil {
		return err
	}

	var lastErr error
	for attempt := 1; attempt <= policy.MaxAttempts; attempt++ {
		lastErr = fn(ctx)
		if lastErr == nil {
			return nil
		}
		if IsPermanent(lastErr) || (policy.Retryable != nil && !policy.Retryable(lastErr)) {
			return lastErr
		}
		if err := ctx.Err(); err != nil {
			return errors.Join(err, lastErr)
		}
		if attempt == policy.MaxAttempts {
			break
		}

		timer := time.NewTimer(backoff(policy, attempt))
		select {
		case <-timer.C:
		case <-ctx.Done():
			timer.Stop()
			return errors.Join(ctx.Err(), lastErr)
		}
	}
	return fmt.Errorf("after %d attempts: %w", policy.MaxAttempts, lastErr)
}

// backoff — пауза после attempt-й неудачной попытки.
func backoff(p Policy, attempt int) time.Duration {
	d := p.BaseDelay
	for i := 1; i < attempt; i++ {
		d *= 2
		if p.MaxDelay > 0 && d >= p.MaxDelay {
			return p.MaxDelay
		}
	}
	if p.MaxDelay > 0 && d > p.MaxDelay {
		return p.MaxDelay
	}
	return d
}
