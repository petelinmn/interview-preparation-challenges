package pubsub

import (
	"sync"
	"testing"
	"time"
)

func recv[T any](t *testing.T, ch <-chan T) T {
	t.Helper()
	select {
	case v, ok := <-ch:
		if !ok {
			t.Fatal("channel closed, expected a value")
		}
		return v
	case <-time.After(2 * time.Second):
		t.Fatal("timed out waiting for a message")
		panic("unreachable")
	}
}

func expectEmpty[T any](t *testing.T, ch <-chan T) {
	t.Helper()
	select {
	case v, ok := <-ch:
		if ok {
			t.Fatalf("unexpected message %v", v)
		}
	default:
	}
}

func expectClosed[T any](t *testing.T, ch <-chan T) {
	t.Helper()
	select {
	case v, ok := <-ch:
		if ok {
			t.Fatalf("expected closed channel, got value %v", v)
		}
	case <-time.After(2 * time.Second):
		t.Fatal("channel was not closed")
	}
}

func TestPublish_DeliversToAllSubscribersOfTopic(t *testing.T) {
	b := NewBroker[string](4)
	a, _ := b.Subscribe("orders")
	c, _ := b.Subscribe("orders")
	other, _ := b.Subscribe("users")

	delivered, dropped := b.Publish("orders", "o-1")

	if delivered != 2 || dropped != 0 {
		t.Fatalf("delivered=%d dropped=%d", delivered, dropped)
	}
	if recv(t, a) != "o-1" || recv(t, c) != "o-1" {
		t.Fatal("both subscribers must receive the message")
	}
	expectEmpty(t, other)
}

func TestPublish_NoSubscribers(t *testing.T) {
	b := NewBroker[int](1)
	if d, dr := b.Publish("nobody", 1); d != 0 || dr != 0 {
		t.Fatalf("delivered=%d dropped=%d", d, dr)
	}
}

func TestPublish_PreservesOrderPerSubscriber(t *testing.T) {
	b := NewBroker[int](100)
	ch, _ := b.Subscribe("t")

	for i := 0; i < 50; i++ {
		b.Publish("t", i)
	}

	for i := 0; i < 50; i++ {
		if got := recv(t, ch); got != i {
			t.Fatalf("message %d arrived as %d", i, got)
		}
	}
}

func TestPublish_SlowSubscriberDoesNotBlock(t *testing.T) {
	b := NewBroker[int](2)
	slow, _ := b.Subscribe("t") // никто не читает
	fast, _ := b.Subscribe("t")

	done := make(chan struct{})
	var delivered, dropped int
	go func() {
		defer close(done)
		for i := 0; i < 5; i++ {
			d, dr := b.Publish("t", i)
			delivered += d
			dropped += dr
			// быстрый подписчик успевает читать
			for len(fast) > 0 {
				<-fast
			}
		}
	}()

	select {
	case <-done:
	case <-time.After(2 * time.Second):
		t.Fatal("Publish blocked on a slow subscriber")
	}
	if delivered != 2+5 || dropped != 3 {
		t.Fatalf("delivered=%d dropped=%d, want 7/3 (slow: 2 buffered, 3 dropped; fast: all 5)", delivered, dropped)
	}
	if recv(t, slow) != 0 || recv(t, slow) != 1 {
		t.Fatal("slow subscriber must keep the first messages")
	}
}

func TestUnbufferedBroker_DropsWithoutReceiver(t *testing.T) {
	b := NewBroker[int](0)
	b.Subscribe("t")
	if d, dr := b.Publish("t", 1); d != 0 || dr != 1 {
		t.Fatalf("delivered=%d dropped=%d", d, dr)
	}
}

func TestCancel_ClosesChannelAndStopsDelivery(t *testing.T) {
	b := NewBroker[int](4)
	ch, cancel := b.Subscribe("t")
	other, _ := b.Subscribe("t")

	cancel()

	expectClosed(t, ch)
	if d, _ := b.Publish("t", 1); d != 1 {
		t.Fatalf("delivered=%d, want only the remaining subscriber", d)
	}
	if recv(t, other) != 1 {
		t.Fatal("remaining subscriber lost the message")
	}
}

func TestCancel_IsIdempotent(t *testing.T) {
	b := NewBroker[int](1)
	_, cancel := b.Subscribe("t")
	cancel()
	cancel() // второй вызов не паникует
}

func TestTopics_AreCleanedUp(t *testing.T) {
	b := NewBroker[int](1)
	_, c1 := b.Subscribe("a")
	_, c2 := b.Subscribe("a")
	_, c3 := b.Subscribe("b")
	if b.Topics() != 2 {
		t.Fatalf("Topics = %d", b.Topics())
	}
	c1()
	if b.Topics() != 2 {
		t.Fatalf("Topics = %d, topic a still has a subscriber", b.Topics())
	}
	c2()
	c3()
	if b.Topics() != 0 {
		t.Fatalf("Topics = %d, want 0", b.Topics())
	}
}

func TestPublishAndCancelConcurrently_NoPanic(t *testing.T) {
	b := NewBroker[int](1)
	var wg sync.WaitGroup

	for p := 0; p < 4; p++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 2000; i++ {
				b.Publish("t", i)
			}
		}()
	}
	for s := 0; s < 4; s++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 500; i++ {
				ch, cancel := b.Subscribe("t")
				select {
				case <-ch:
				default:
				}
				cancel()
			}
		}()
	}
	wg.Wait()
}

func TestClose(t *testing.T) {
	b := NewBroker[int](4)
	a, _ := b.Subscribe("x")
	c, _ := b.Subscribe("y")

	b.Close()
	b.Close() // повторно безопасно

	expectClosed(t, a)
	expectClosed(t, c)
	if d, dr := b.Publish("x", 1); d != 0 || dr != 0 {
		t.Fatalf("publish after Close: %d/%d", d, dr)
	}
	late, cancel := b.Subscribe("x")
	expectClosed(t, late)
	cancel() // не паникует
	if b.Topics() != 0 {
		t.Fatalf("Topics = %d after Close", b.Topics())
	}
}

func TestCancelAfterClose_NoPanic(t *testing.T) {
	b := NewBroker[int](1)
	_, cancel := b.Subscribe("t")
	b.Close()
	cancel()
}
