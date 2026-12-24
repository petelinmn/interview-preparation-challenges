//go:build solution

package scheduler

import (
	"container/heap"
	"context"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 31. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: масштаб, персистентность, догонять ли пропущенные
// запуски, ограничение числа одновременных задач, распределённость.
//
// Разбор.
//   - Приоритетная очередь (container/heap) по времени запуска: ближайшая
//     задача всегда наверху, вставка и извлечение за O(log n). Для равных
//     времён вторым ключом идёт порядковый номер seq — получаем FIFO.
//   - Один диспетчер спит на таймере до ближайшей задачи и ещё слушает
//     канал wake. Когда добавлена более ранняя задача, add шлёт в wake
//     (буфер 1, отправка неблокирующая), диспетчер пересчитывает ожидание.
//   - Cancel использует индекс элемента в куче (heap.Remove за O(log n)); поле
//     index поддерживается Swap/Push. Запущенную задачу отменить нельзя —
//     честно возвращаем false.
//   - Every: следующее время = предыдущее ЗАПЛАНИРОВАННОЕ + interval, а не
//     time.Now()+interval: иначе дрейф копится. Если диспетчер сильно
//     отстал, берём ближайшее будущее время, чтобы не запускать пачку
//     пропущенных тиков подряд.
//   - Задачи запускаем в отдельных горутинах и ВНЕ мьютекса, чтобы
//     медленная задача не останавливала диспетчера.
//   - Таймер: Stop + Reset на «живом» таймере — классическая ловушка; проще
//     создавать новый time.NewTimer на каждый цикл и останавливать его.
//
// Что обычно спрашивают дальше:
//   - Timing wheel для миллионов таймеров, cron-выражения, распределённые
//     планировщики и «ровно один запуск».
// ============================================================================

func New() *Scheduler {
	return &Scheduler{byID: make(map[ID]*job), wake: make(chan struct{}, 1)}
}

func (s *Scheduler) add(t time.Time, fn func(), interval time.Duration) ID {
	s.mu.Lock()
	s.nextID++
	s.seq++
	j := &job{id: s.nextID, at: t, seq: s.seq, fn: fn, interval: interval}
	heap.Push(&s.heap, j)
	s.byID[j.id] = j
	s.mu.Unlock()
	select {
	case s.wake <- struct{}{}:
	default:
	}
	return j.id
}

func (s *Scheduler) At(t time.Time, fn func()) ID { return s.add(t, fn, 0) }

func (s *Scheduler) After(d time.Duration, fn func()) ID {
	return s.add(time.Now().Add(d), fn, 0)
}

func (s *Scheduler) Every(interval time.Duration, fn func()) ID {
	if interval <= 0 {
		interval = time.Nanosecond
	}
	return s.add(time.Now().Add(interval), fn, interval)
}

func (s *Scheduler) Cancel(id ID) bool {
	s.mu.Lock()
	defer s.mu.Unlock()
	j, ok := s.byID[id]
	if !ok {
		return false
	}
	heap.Remove(&s.heap, j.index)
	delete(s.byID, id)
	return true
}

func (s *Scheduler) Len() int {
	s.mu.Lock()
	defer s.mu.Unlock()
	return len(s.heap)
}

func (s *Scheduler) Run(ctx context.Context) error {
	for {
		if err := ctx.Err(); err != nil {
			return err
		}
		s.mu.Lock()
		var wait time.Duration = -1
		if len(s.heap) > 0 {
			wait = time.Until(s.heap[0].at)
			if wait <= 0 {
				j := heap.Pop(&s.heap).(*job)
				if j.interval > 0 {
					next := j.at.Add(j.interval)
					if now := time.Now(); !next.After(now) {
						missed := now.Sub(next)/j.interval + 1
						next = next.Add(missed * j.interval)
					}
					j.at = next
					s.seq++
					j.seq = s.seq
					heap.Push(&s.heap, j)
				} else {
					delete(s.byID, j.id)
				}
				s.mu.Unlock()
				go j.fn()
				continue
			}
		}
		s.mu.Unlock()

		if wait < 0 {
			select {
			case <-s.wake:
			case <-ctx.Done():
				return ctx.Err()
			}
			continue
		}
		timer := time.NewTimer(wait)
		select {
		case <-timer.C:
		case <-s.wake:
			timer.Stop()
		case <-ctx.Done():
			timer.Stop()
			return ctx.Err()
		}
	}
}
