package fanin

import (
	"context"
	"reflect"
	"slices"
	"sync"
	"testing"
	"testing/synctest"
)

func drain(ch <-chan int) []int {
	var out []int
	for v := range ch {
		out = append(out, v)
	}
	return out
}

func TestGenerate_InOrderThenClosed(t *testing.T) {
	got := drain(Generate(context.Background(), 3, 1, 2))
	if !reflect.DeepEqual(got, []int{3, 1, 2}) {
		t.Fatalf("got %v", got)
	}
	if got := drain(Generate(context.Background())); len(got) != 0 {
		t.Fatalf("no values: got %v", got)
	}
}

func TestSquare_KeepsOrder(t *testing.T) {
	in := Generate(context.Background(), 1, 2, 3, 4)
	got := drain(Square(context.Background(), in))
	if !reflect.DeepEqual(got, []int{1, 4, 9, 16}) {
		t.Fatalf("got %v", got)
	}
}

func TestMerge_DeliversEverything(t *testing.T) {
	ctx := context.Background()
	got := drain(Merge(ctx,
		Generate(ctx, 1, 2, 3),
		Generate(ctx, 10, 20),
		Generate(ctx),
		Generate(ctx, 100),
	))
	slices.Sort(got)
	if !reflect.DeepEqual(got, []int{1, 2, 3, 10, 20, 100}) {
		t.Fatalf("got %v", got)
	}
}

func TestMerge_KeepsOrderWithinOneInput(t *testing.T) {
	ctx := context.Background()
	got := drain(Merge(ctx, Generate(ctx, 5, 4, 3, 2, 1)))
	if !reflect.DeepEqual(got, []int{5, 4, 3, 2, 1}) {
		t.Fatalf("got %v", got)
	}
}

func TestMerge_NoInputsClosesImmediately(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ch := Merge(context.Background())
		synctest.Wait()
		select {
		case _, ok := <-ch:
			if ok {
				t.Fatal("unexpected value")
			}
		default:
			t.Fatal("channel with no inputs must be closed")
		}
	})
}

func TestMerge_ClosesOnlyAfterAllInputsClosed(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		a := make(chan int)
		b := make(chan int)
		out := Merge(context.Background(), a, b)

		close(a)
		synctest.Wait()
		select {
		case <-out:
			t.Fatal("output closed while input b is still open")
		default:
		}

		close(b)
		synctest.Wait()
		select {
		case _, ok := <-out:
			if ok {
				t.Fatal("unexpected value")
			}
		default:
			t.Fatal("output must be closed after all inputs are closed")
		}
	})
}

func TestPipeline_SquaresFromTwoSources(t *testing.T) {
	ctx := context.Background()
	got := drain(Merge(ctx,
		Square(ctx, Generate(ctx, 1, 2, 3)),
		Square(ctx, Generate(ctx, 4, 5, 6)),
	))
	sum := 0
	for _, v := range got {
		sum += v
	}
	if len(got) != 6 || sum != 91 {
		t.Fatalf("got %v (sum %d), want six values summing to 91", got, sum)
	}
}

// Потребитель ушёл: никто не читает выход, контекст отменён.
// synctest.Test падает, если после возврата остались заблокированные горутины.
func TestCancel_NoGoroutineLeak_WhenNobodyReads(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		big := make([]int, 1000)
		out := Merge(ctx,
			Square(ctx, Generate(ctx, big...)),
			Square(ctx, Generate(ctx, big...)),
		)

		<-out // прочитали одно значение и перестали
		cancel()
		synctest.Wait()

		// После отмены выход обязан закрыться.
		for range out {
		}
	})
}

func TestCancel_StageStopsEvenIfInputNeverCloses(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		never := make(chan int) // не закроется и в него никто не пишет
		sq := Square(ctx, never)
		merged := Merge(ctx, never)

		cancel()
		synctest.Wait()

		if _, ok := <-sq; ok {
			t.Fatal("Square output must be closed")
		}
		if _, ok := <-merged; ok {
			t.Fatal("Merge output must be closed")
		}
	})
}

func TestCancel_BeforeStart(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		cancel()

		out := Merge(ctx, Generate(ctx, 1, 2, 3))
		got := drain(out)

		if len(got) > 1 {
			t.Fatalf("a canceled pipeline delivered %v", got)
		}
	})
}

func TestMerge_ManyProducersNoLoss(t *testing.T) {
	ctx := context.Background()
	const inputs, per = 20, 200
	var chans []<-chan int
	for i := 0; i < inputs; i++ {
		vals := make([]int, per)
		for j := range vals {
			vals[j] = i*per + j
		}
		chans = append(chans, Generate(ctx, vals...))
	}

	var mu sync.Mutex
	seen := map[int]int{}
	for v := range Merge(ctx, chans...) {
		mu.Lock()
		seen[v]++
		mu.Unlock()
	}

	if len(seen) != inputs*per {
		t.Fatalf("got %d distinct values, want %d", len(seen), inputs*per)
	}
	for v, n := range seen {
		if n != 1 {
			t.Fatalf("value %d delivered %d times", v, n)
		}
	}
}
