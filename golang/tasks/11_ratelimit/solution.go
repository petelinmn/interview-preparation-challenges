//go:build solution

package ratelimit

import (
	"context"
	"errors"
	"sync"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 11. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Несколько инстансов сервиса: состояние должно быть общим (Redis с
//     Lua-скриптом, чтобы «прочитать, посчитать, записать» было атомарно).
//   - Какие значения отдавать клиенту: заголовки Retry-After и RateLimit-*.
//
// Разбор.
//   - «Ленивое» пополнение. Вместо горутины-тикера на каждый ключ храним
//     время последнего пополнения и при обращении считаем, сколько токенов
//     набежало. Нет фоновых горутин, нечего останавливать, нет утечек.
//   - last сдвигается ровно на n*refillEvery, а не ставится в now: иначе
//     дробная часть интервала терялась бы, и лимит получался бы чуть ниже
//     заявленного.
//   - Ведро, которое снова полное, неотличимо от только что созданного, поэтому
//     его можно забыть. Чистим ключи при обращениях (не чаще раза за
//     refillEvery*capacity): амортизированная стоимость мала, а фоновая
//     горутина не нужна.
//   - time.Now() содержит монотонную составляющую, поэтому Sub не ломается при
//     переводе системных часов.
//   - Wait считает точное время до следующего токена и спит ровно столько;
//     после пробуждения повторяет попытку, потому что токен мог забрать
//     другой ждущий.
//
// Что обычно спрашивают дальше:
//   - Как сделать то же в Redis? Как сделать скользящее окно?
//   - Как применить лимитер в HTTP middleware и что вернуть при отказе (429)?
// ============================================================================

type bucket struct {
	tokens int
	last   time.Time
}

// Limiter — token bucket по ключам.
type Limiter struct {
	capacity    int
	refillEvery time.Duration

	mu        sync.Mutex
	buckets   map[string]*bucket
	lastSweep time.Time
}

func New(capacity int, refillEvery time.Duration) (*Limiter, error) {
	if capacity < 1 {
		return nil, errors.New("ratelimit: capacity must be >= 1")
	}
	if refillEvery <= 0 {
		return nil, errors.New("ratelimit: refillEvery must be positive")
	}
	return &Limiter{
		capacity:    capacity,
		refillEvery: refillEvery,
		buckets:     make(map[string]*bucket),
	}, nil
}

func (l *Limiter) Allow(key string) bool {
	ok, _ := l.reserve(key)
	return ok
}

func (l *Limiter) Wait(ctx context.Context, key string) error {
	for {
		if err := ctx.Err(); err != nil {
			return err
		}
		ok, wait := l.reserve(key)
		if ok {
			return nil
		}

		timer := time.NewTimer(wait)
		select {
		case <-timer.C:
		case <-ctx.Done():
			timer.Stop()
			return ctx.Err()
		}
	}
}

func (l *Limiter) Len() int {
	l.mu.Lock()
	defer l.mu.Unlock()
	l.sweep(time.Now(), true)
	return len(l.buckets)
}

// reserve забирает токен, если он есть; иначе сообщает, сколько ждать.
func (l *Limiter) reserve(key string) (bool, time.Duration) {
	l.mu.Lock()
	defer l.mu.Unlock()

	now := time.Now()
	l.sweep(now, false)

	b, ok := l.buckets[key]
	if !ok {
		b = &bucket{tokens: l.capacity, last: now}
		l.buckets[key] = b
	}
	l.refill(b, now)

	if b.tokens > 0 {
		b.tokens--
		return true, 0
	}
	return false, b.last.Add(l.refillEvery).Sub(now)
}

func (l *Limiter) refill(b *bucket, now time.Time) {
	n := int(now.Sub(b.last) / l.refillEvery)
	if n <= 0 {
		return
	}
	b.tokens += n
	if b.tokens >= l.capacity {
		b.tokens = l.capacity
		b.last = now
		return
	}
	b.last = b.last.Add(time.Duration(n) * l.refillEvery)
}

// sweep забывает ключи, чьи вёдра снова полны. Вызывать под мьютексом.
func (l *Limiter) sweep(now time.Time, force bool) {
	interval := l.refillEvery * time.Duration(l.capacity)
	if !force && !l.lastSweep.IsZero() && now.Sub(l.lastSweep) < interval {
		return
	}
	l.lastSweep = now
	for key, b := range l.buckets {
		l.refill(b, now)
		if b.tokens >= l.capacity {
			delete(l.buckets, key)
		}
	}
}
