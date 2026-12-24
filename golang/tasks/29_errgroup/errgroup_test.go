package errgroup

import (
	"context"
	"errors"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

func TestWaitReturnsFirstError(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		g, _ := WithContext(context.Background())
		first := errors.New("first")
		g.Go(func() error { time.Sleep(time.Second); return first })
		g.Go(func() error { time.Sleep(2 * time.Second); return errors.New("second") })
		g.Go(func() error { return nil })
		if err := g.Wait(); !errors.Is(err, first) {
			t.Fatalf("err = %v", err)
		}
	})
}

func TestErrorCancelsContext(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		g, ctx := WithContext(context.Background())
		var cancelled atomic.Bool
		g.Go(func() error {
			select {
			case <-ctx.Done():
				cancelled.Store(true)
				return ctx.Err()
			case <-time.After(time.Hour):
				return nil
			}
		})
		g.Go(func() error { time.Sleep(time.Second); return errors.New("boom") })
		err := g.Wait()
		if err == nil || err.Error() != "boom" {
			t.Fatalf("err = %v", err)
		}
		if !cancelled.Load() {
			t.Fatal("sibling was not cancelled")
		}
	})
}

func TestWaitCancelsContextOnSuccess(t *testing.T) {
	g, ctx := WithContext(context.Background())
	g.Go(func() error { return nil })
	if err := g.Wait(); err != nil {
		t.Fatal(err)
	}
	select {
	case <-ctx.Done():
	default:
		t.Fatal("context must be cancelled after Wait")
	}
}

func TestZeroValueGroupWorks(t *testing.T) {
	var g Group
	var n atomic.Int32
	for i := 0; i < 10; i++ {
		g.Go(func() error { n.Add(1); return nil })
	}
	if err := g.Wait(); err != nil || n.Load() != 10 {
		t.Fatalf("err = %v, n = %d", err, n.Load())
	}
}

func TestLimitBoundsConcurrency(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group
		g.SetLimit(3)
		var running, peak atomic.Int32
		start := time.Now()
		for i := 0; i < 9; i++ {
			g.Go(func() error {
				cur := running.Add(1)
				for {
					p := peak.Load()
					if cur <= p || peak.CompareAndSwap(p, cur) {
						break
					}
				}
				time.Sleep(time.Second)
				running.Add(-1)
				return nil
			})
		}
		_ = g.Wait()
		if peak.Load() != 3 {
			t.Fatalf("peak = %d, want 3", peak.Load())
		}
		if d := time.Since(start); d != 3*time.Second {
			t.Fatalf("took %v, want 3s", d)
		}
	})
}

func TestGoBlocksWhenLimitReached(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group
		g.SetLimit(1)
		release := make(chan struct{})
		g.Go(func() error { <-release; return nil })
		returned := make(chan struct{})
		go func() {
			g.Go(func() error { return nil })
			close(returned)
		}()
		synctest.Wait()
		select {
		case <-returned:
			t.Fatal("Go must block while the limit is exhausted")
		default:
		}
		close(release)
		synctest.Wait()
		<-returned
		_ = g.Wait()
	})
}

func TestTryGo(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group
		g.SetLimit(1)
		release := make(chan struct{})
		if !g.TryGo(func() error { <-release; return nil }) {
			t.Fatal("first TryGo must succeed")
		}
		if g.TryGo(func() error { return nil }) {
			t.Fatal("TryGo must fail when the limit is reached")
		}
		close(release)
		_ = g.Wait()
		if !g.TryGo(func() error { return nil }) {
			t.Fatal("slot must be free after Wait")
		}
		_ = g.Wait()
	})
}

func TestSetLimitWhileActivePanics(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group
		g.SetLimit(2)
		release := make(chan struct{})
		g.Go(func() error { <-release; return nil })
		func() {
			defer func() {
				r := recover()
				if r == nil || r.(string) != "errgroup: modify limit while goroutines are active" {
					t.Errorf("recover = %v", r)
				}
			}()
			g.SetLimit(5)
		}()
		close(release)
		_ = g.Wait()
	})
}

func TestPanicBecomesError(t *testing.T) {
	var g Group
	g.Go(func() error { panic("kaboom") })
	err := g.Wait()
	var pe *PanicError
	if !errors.As(err, &pe) || pe.Value != "kaboom" {
		t.Fatalf("err = %v", err)
	}
}

func TestPanicReleasesLimitSlot(t *testing.T) {
	var g Group
	g.SetLimit(1)
	g.Go(func() error { panic("x") })
	g.Go(func() error { return nil })
	_ = g.Wait()
}
