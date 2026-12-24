//go:build solution

package slidingwindow

import "time"

// ============================================================================
// РЕШЕНИЕ задачи 33. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: точность против памяти, один процесс или кластер
// (тогда Redis + Lua), нужно ли «время до освобождения слота».
//
// Разбор.
//   - Три подхода: fixed window — просто, но на стыке окон пропускает 2×limit;
//     sliding log — точно, но хранит каждое событие; sliding window counter
//     (здесь) — O(buckets) памяти, погрешность до одной корзины.
//   - Каждая корзина хранит свой абсолютный номер (unixnano/width). При
//     чтении учитываются только корзины с номером > now-buckets: устаревшие
//     просто игнорируются, а при записи перезатираются. Поэтому нет ни
//     таймеров, ни фоновой очистки.
//   - Индекс в кольце = номер % buckets, поэтому пауза дольше окна «сама»
//     обнуляет всё: номера старых корзин меньше границы.
//   - Limiter не учитывает отклонённые запросы: иначе клиент, продолжающий
//     долбить, никогда бы не вышел из блокировки.
//   - Проверка и учёт в Allow выполняются под одним мьютексом, иначе два
//     параллельных запроса оба увидят «limit-1» и пройдут.
//
// Что обычно спрашивают дальше:
//   - Token bucket против sliding window, распределённый лимитер в Redis.
// ============================================================================

func NewCounter(window time.Duration, buckets int) *Counter {
	if window <= 0 {
		panic("invalid window")
	}
	if buckets < 1 {
		buckets = 1
	}
	width := window / time.Duration(buckets)
	if width <= 0 {
		width = 1
	}
	return &Counter{window: window, width: width, buckets: make([]bucket, buckets)}
}

func (c *Counter) currentID() int64 {
	return time.Now().UnixNano() / int64(c.width)
}

func (c *Counter) addLocked(n int) {
	id := c.currentID()
	b := &c.buckets[id%int64(len(c.buckets))]
	if b.id != id {
		b.id = id
		b.count = 0
	}
	b.count += n
}

func (c *Counter) countLocked() int {
	id := c.currentID()
	oldest := id - int64(len(c.buckets)) + 1
	total := 0
	for _, b := range c.buckets {
		if b.id >= oldest && b.id <= id {
			total += b.count
		}
	}
	return total
}

func (c *Counter) Add(n int) {
	c.mu.Lock()
	defer c.mu.Unlock()
	c.addLocked(n)
}

func (c *Counter) Count() int {
	c.mu.Lock()
	defer c.mu.Unlock()
	return c.countLocked()
}

func (c *Counter) Rate() float64 {
	return float64(c.Count()) / c.window.Seconds()
}

func NewLimiter(limit int, window time.Duration, buckets int) *Limiter {
	return &Limiter{limit: limit, c: NewCounter(window, buckets)}
}

func (l *Limiter) Allow() bool {
	l.mu.Lock()
	defer l.mu.Unlock()
	l.c.mu.Lock()
	defer l.c.mu.Unlock()
	if l.c.countLocked() >= l.limit {
		return false
	}
	l.c.addLocked(1)
	return true
}
