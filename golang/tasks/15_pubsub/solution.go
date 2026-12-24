//go:build solution

package pubsub

import "sync"

// ============================================================================
// РЕШЕНИЕ задачи 15. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Потеря сообщений медленному подписчику — осознанный выбор: иначе один
//     застрявший потребитель остановит всех. Если потеря недопустима, нужны
//     очередь на диске или брокер (Kafka, NATS JetStream), а не каналы.
//   - Можно считать dropped и отдавать метрикой, чтобы видеть отстающих.
//
// Разбор.
//   - Правило Go: канал закрывает тот, кто в него пишет, и только когда
//     никто больше не пишет. Здесь пишет Publish, закрывает отписка. Чтобы они
//     не пересеклись, Publish держит RLock на время рассылки, а отписка
//     закрывает канал под полным Lock. Так отправка в закрытый канал
//     исключена.
//   - Неблокирующая отправка (select с default) под RLock безопасна: она не
//     ждёт, значит и держать блокировку долго не приходится.
//   - sync.Once делает отписку идемпотентной: двойное закрытие канала
//     вызвало бы панику.
//   - Топик без подписчиков удаляем из карты, иначе она росла бы от каждого
//     когда-либо использованного имени.
//   - Close ставит флаг closed под Lock, закрывает все каналы и очищает карту.
//
// Что обычно спрашивают дальше:
//   - Как добавить подписку с контекстом вместо функции отписки?
//   - Как сделать «медленному подписчику терять старые, а не новые сообщения»?
// ============================================================================

type subscriber[T any] struct {
	ch chan T
}

// Broker рассылает сообщения подписчикам топиков.
type Broker[T any] struct {
	buffer int

	mu     sync.RWMutex
	topics map[string]map[*subscriber[T]]struct{}
	closed bool
}

func NewBroker[T any](buffer int) *Broker[T] {
	if buffer < 0 {
		buffer = 0
	}
	return &Broker[T]{buffer: buffer, topics: make(map[string]map[*subscriber[T]]struct{})}
}

func (b *Broker[T]) Subscribe(topic string) (<-chan T, func()) {
	sub := &subscriber[T]{ch: make(chan T, b.buffer)}

	b.mu.Lock()
	if b.closed {
		b.mu.Unlock()
		close(sub.ch)
		return sub.ch, func() {}
	}
	subs := b.topics[topic]
	if subs == nil {
		subs = make(map[*subscriber[T]]struct{})
		b.topics[topic] = subs
	}
	subs[sub] = struct{}{}
	b.mu.Unlock()

	var once sync.Once
	cancel := func() {
		once.Do(func() {
			b.mu.Lock()
			defer b.mu.Unlock()
			if subs, ok := b.topics[topic]; ok {
				if _, member := subs[sub]; member {
					delete(subs, sub)
					close(sub.ch)
				}
				if len(subs) == 0 {
					delete(b.topics, topic)
				}
			}
		})
	}
	return sub.ch, cancel
}

func (b *Broker[T]) Publish(topic string, msg T) (delivered, dropped int) {
	b.mu.RLock()
	defer b.mu.RUnlock()
	if b.closed {
		return 0, 0
	}
	for sub := range b.topics[topic] {
		select {
		case sub.ch <- msg:
			delivered++
		default:
			dropped++
		}
	}
	return delivered, dropped
}

func (b *Broker[T]) Topics() int {
	b.mu.RLock()
	defer b.mu.RUnlock()
	return len(b.topics)
}

func (b *Broker[T]) Close() {
	b.mu.Lock()
	defer b.mu.Unlock()
	if b.closed {
		return
	}
	b.closed = true
	for topic, subs := range b.topics {
		for sub := range subs {
			close(sub.ch)
		}
		delete(b.topics, topic)
	}
}
