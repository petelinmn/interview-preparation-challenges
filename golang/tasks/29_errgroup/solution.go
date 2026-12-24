//go:build solution

package errgroup

import "context"

// ============================================================================
// РЕШЕНИЕ задачи 29. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: собирать ли все ошибки (errors.Join), поведение при
// панике, контекст на каждую задачу.
//
// Разбор.
//   - Первая ошибка сохраняется через sync.Once: ровно один победитель без
//     явной блокировки, остальные ошибки отбрасываются.
//   - Лимит — буферизованный канал-семафор: Go кладёт значение (блокируясь,
//     если места нет), горутина по завершении достаёт. TryGo — то же через
//     select с default.
//   - Слот освобождаем в defer: иначе паника или ранний return «утопят»
//     лимит.
//   - Паника: recover внутри горутины превращает её в *PanicError. Иначе
//     паника в чужой горутине убивает процесс, а defer вызывающего её не
//     перехватит.
//   - Отмена контекста при первой ошибке позволяет остальным задачам выйти
//     раньше; Wait отменяет его в конце, освобождая ресурсы контекста.
//   - SetLimit при активных горутинах — программная ошибка (panic), как в x/sync.
//
// Что обычно спрашивают дальше:
//   - Сравнить с sync.WaitGroup, worker pool, semaphore.Weighted.
// ============================================================================

func WithContext(ctx context.Context) (*Group, context.Context) {
	ctx, cancel := context.WithCancel(ctx)
	return &Group{cancel: cancel}, ctx
}

func (g *Group) SetLimit(n int) {
	if len(g.sem) != 0 {
		panic("errgroup: modify limit while goroutines are active")
	}
	if n < 0 {
		g.sem = nil
		return
	}
	g.sem = make(chan struct{}, n)
}

func (g *Group) fail(err error) {
	g.errOnce.Do(func() {
		g.err = err
		if g.cancel != nil {
			g.cancel()
		}
	})
}

func (g *Group) run(f func() error) {
	defer g.wg.Done()
	defer func() {
		if g.sem != nil {
			<-g.sem
		}
	}()
	defer func() {
		if r := recover(); r != nil {
			g.fail(&PanicError{Value: r})
		}
	}()
	if err := f(); err != nil {
		g.fail(err)
	}
}

func (g *Group) Go(f func() error) {
	if g.sem != nil {
		g.sem <- struct{}{}
	}
	g.wg.Add(1)
	go g.run(f)
}

func (g *Group) TryGo(f func() error) bool {
	if g.sem != nil {
		select {
		case g.sem <- struct{}{}:
		default:
			return false
		}
	}
	g.wg.Add(1)
	go g.run(f)
	return true
}

func (g *Group) Wait() error {
	g.wg.Wait()
	if g.cancel != nil {
		g.cancel()
	}
	return g.err
}
