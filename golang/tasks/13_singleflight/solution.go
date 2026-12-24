//go:build solution

package singleflight

import (
	"context"
	"sync"
)

// ============================================================================
// РЕШЕНИЕ задачи 13. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Ошибку тоже схлопываем: иначе при падении базы 1000 ждущих по очереди
//     пойдут в неё снова. Но не кэшируем: следующий запрос должен попробовать.
//   - Если fn зависает, ждущие зависнут вместе с ней (кроме тех, чей ctx
//     отменится). Поэтому внутри fn нужен свой таймаут.
//
// Разбор.
//   - Структура: карта «ключ -> текущий вызов» под мьютексом. Первый вызывающий
//     создаёт запись и запускает fn; остальные находят запись и ждут её done.
//   - fn идёт в своей горутине, а не в горутине лидера. Иначе отмена ctx лидера
//     оборвала бы вызов, нужный остальным, а лидер не смог бы уйти раньше,
//     чем fn закончит.
//   - Все ждут одинаково: select между done и своим ctx. Отмена одного
//     никого не задевает.
//   - Запись удаляется ДО close(done): иначе новый Do, пришедший сразу после
//     завершения, застал бы запись с уже готовым результатом и вернул бы
//     «вчерашний» ответ (получилось бы кэширование).
//   - Паника: recover в горутине с fn, ошибка раздаётся всем. Без этого
//     паника роняла бы процесс, а ждущие остались бы без ответа.
//   - Поле dups читается уже после done, и запись в него происходит под
//     мьютексом до завершения вызова, поэтому гонки нет.
//
// Что обычно спрашивают дальше:
//   - Forget(key): отпустить ключ, не дожидаясь результата.
//   - Как это связано с golang.org/x/sync/singleflight (там ещё DoChan)?
// ============================================================================

type call[V any] struct {
	done chan struct{}
	val  V
	err  error
	dups int
}

// Group объединяет одинаковые вызовы.
type Group[V any] struct {
	mu    sync.Mutex
	calls map[string]*call[V]
}

func (g *Group[V]) Do(ctx context.Context, key string, fn func() (V, error)) (v V, shared bool, err error) {
	g.mu.Lock()
	if g.calls == nil {
		g.calls = make(map[string]*call[V])
	}
	c, ok := g.calls[key]
	if ok {
		c.dups++
	} else {
		c = &call[V]{done: make(chan struct{})}
		g.calls[key] = c
		go g.run(key, c, fn)
	}
	g.mu.Unlock()

	select {
	case <-c.done:
		g.mu.Lock()
		shared = c.dups > 0
		g.mu.Unlock()
		return c.val, shared, c.err
	case <-ctx.Done():
		var zero V
		return zero, false, ctx.Err()
	}
}

func (g *Group[V]) run(key string, c *call[V], fn func() (V, error)) {
	defer func() {
		if r := recover(); r != nil {
			c.err = &PanicError{Value: r}
		}
		g.mu.Lock()
		delete(g.calls, key)
		g.mu.Unlock()
		close(c.done)
	}()
	c.val, c.err = fn()
}

func (g *Group[V]) InFlight() int {
	g.mu.Lock()
	defer g.mu.Unlock()
	return len(g.calls)
}
