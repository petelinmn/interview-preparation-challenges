package channels

import (
	"slices"
	"testing"
	"testing/synctest"
	"time"
)

func TestGenerateSquareCollect(t *testing.T) {
	if got := Collect(Generate(5)); !slices.Equal(got, []int{0, 1, 2, 3, 4}) {
		t.Fatalf("Generate = %v", got)
	}
	if got := Collect(Square(Generate(5))); !slices.Equal(got, []int{0, 1, 4, 9, 16}) {
		t.Fatalf("Square = %v", got)
	}
	for _, n := range []int{0, -3} {
		if got := Collect(Generate(n)); got == nil || len(got) != 0 {
			t.Fatalf("Generate(%d) = %#v, want empty non-nil", n, got)
		}
	}
}

func TestMerge(t *testing.T) {
	got := Collect(Merge(Generate(3), Generate(4), Generate(2)))
	slices.Sort(got)
	if !slices.Equal(got, []int{0, 0, 0, 1, 1, 1, 2, 2, 3}) {
		t.Fatalf("Merge = %v", got)
	}
	if got := Collect(Merge()); len(got) != 0 {
		t.Fatalf("Merge() = %v, want closed empty channel", got)
	}
}

func TestRecvTimeout(t *testing.T) {
	t.Run("value arrives in time", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			ch := make(chan int)
			go func() {
				time.Sleep(time.Second)
				ch <- 7
			}()
			start := time.Now()
			v, ok := RecvTimeout(ch, 2*time.Second)
			if !ok || v != 7 || time.Since(start) != time.Second {
				t.Fatalf("got %d, %v after %v", v, ok, time.Since(start))
			}
		})
	})
	t.Run("timeout", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			ch := make(chan int)
			start := time.Now()
			v, ok := RecvTimeout(ch, 1500*time.Millisecond)
			if ok || v != 0 || time.Since(start) != 1500*time.Millisecond {
				t.Fatalf("got %d, %v after %v", v, ok, time.Since(start))
			}
		})
	})
	t.Run("closed channel", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			ch := make(chan int)
			close(ch)
			start := time.Now()
			v, ok := RecvTimeout(ch, time.Hour)
			if ok || v != 0 || time.Since(start) != 0 {
				t.Fatalf("got %d, %v after %v", v, ok, time.Since(start))
			}
		})
	})
}

func TestFirstOf(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		slow := func(d time.Duration, v int) func() int {
			return func() int {
				time.Sleep(d)
				return v
			}
		}
		start := time.Now()
		got := FirstOf(slow(3*time.Second, 3), slow(time.Second, 1), slow(2*time.Second, 2))
		if got != 1 || time.Since(start) != time.Second {
			t.Fatalf("got %d after %v, want 1 after 1s", got, time.Since(start))
		}
		// Даём медленным функциям доработать (время фальшивое). Если они
		// зависли на отправке результата, synctest.Test упадёт с ошибкой
		// deadlock: так ловится утечка горутин.
		time.Sleep(time.Minute)
	})
	if FirstOf() != 0 {
		t.Fatal("FirstOf() must be 0")
	}
}
