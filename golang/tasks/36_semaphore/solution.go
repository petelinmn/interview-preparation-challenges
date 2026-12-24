//go:build solution

package semaphore

import "context"

// ============================================================================
// РЕШЕНИЕ задачи 36. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: нужна ли честность, динамическая ёмкость, приоритеты,
// «взять сразу несколько ресурсов» (опасность deadlock).
//
// Разбор.
//   - FIFO: ожидающие стоят в list.List; выдаём ресурс только голове
//     очереди. Если голова требует 10, а свободно 3, никто за ней не
//     проходит — иначе поток мелких запросов вечно голодил бы крупный.
//   - Release вызывает notify: пока в голове есть тот, кому хватает
//     свободного, закрываем его канал ready и удаляем из очереди. Единицы
//     «резервируются» ДО пробуждения (cur += n в notify), поэтому между
//     сигналом и пробуждением никто не украдёт ресурс.
//   - Отмена: под мьютексом проверяем, не выдан ли ресурс уже (ready
//     закрыт). Если выдан — игнорируем отмену и возвращаем успех: иначе
//     единицы утекли бы (cur выросло, а владельца нет). Если ещё в очереди —
//     удаляем и, если были первыми, зовём notify: освободившееся место теперь
//     может подойти следующему.
//   - n > size проверяем сразу: иначе Acquire завис бы навсегда и заблокировал
//     всю очередь за собой.
//   - TryAcquire не обгоняет очередь, иначе честность нарушается «с чёрного
//     хода».
//
// Что обычно спрашивают дальше:
//   - Сравнить с буферизованным каналом-семафором (только вес 1),
//     x/sync/semaphore, rate limiter, bulkhead.
// ============================================================================

func NewWeighted(n int64) *Weighted { return &Weighted{size: n} }

func (s *Weighted) notifyLocked() {
	for {
		front := s.waiters.Front()
		if front == nil {
			return
		}
		w := front.Value.(*waiter)
		if s.size-s.cur < w.n {
			return
		}
		s.cur += w.n
		s.waiters.Remove(front)
		close(w.ready)
	}
}

func (s *Weighted) Acquire(ctx context.Context, n int64) error {
	if n <= 0 {
		return ErrInvalid
	}
	s.mu.Lock()
	if n > s.size {
		s.mu.Unlock()
		return ErrTooLarge
	}
	if err := ctx.Err(); err != nil {
		s.mu.Unlock()
		return err
	}
	if s.waiters.Len() == 0 && s.size-s.cur >= n {
		s.cur += n
		s.mu.Unlock()
		return nil
	}
	w := &waiter{n: n, ready: make(chan struct{})}
	elem := s.waiters.PushBack(w)
	s.mu.Unlock()

	select {
	case <-w.ready:
		return nil
	case <-ctx.Done():
		s.mu.Lock()
		defer s.mu.Unlock()
		select {
		case <-w.ready:
			return nil // ресурс уже выдан — отмену игнорируем
		default:
		}
		isFront := s.waiters.Front() == elem
		s.waiters.Remove(elem)
		if isFront {
			s.notifyLocked()
		}
		return ctx.Err()
	}
}

func (s *Weighted) TryAcquire(n int64) bool {
	s.mu.Lock()
	defer s.mu.Unlock()
	if n <= 0 || s.waiters.Len() > 0 || s.size-s.cur < n {
		return false
	}
	s.cur += n
	return true
}

func (s *Weighted) Release(n int64) {
	s.mu.Lock()
	defer s.mu.Unlock()
	if s.cur < n {
		panic("semaphore: released more than held")
	}
	s.cur -= n
	s.notifyLocked()
}
