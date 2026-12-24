package ctxlesson

import (
	"context"
	"errors"
	"fmt"
	"time"
)

func Example_withCancel() {
	ctx, cancel := context.WithCancel(context.Background())
	fmt.Println(ctx.Err())
	cancel()
	<-ctx.Done() // закрыт после отмены
	fmt.Println(ctx.Err(), errors.Is(ctx.Err(), context.Canceled))
	// Output:
	// <nil>
	// context canceled true
}

func Example_withTimeout() {
	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Millisecond)
	defer cancel() // всегда вызывай cancel
	<-ctx.Done()
	fmt.Println(ctx.Err(), errors.Is(ctx.Err(), context.DeadlineExceeded))
	// Output: context deadline exceeded true
}

func Example_cancellationPropagatesToChildren() {
	parent, cancelParent := context.WithCancel(context.Background())
	child, cancelChild := context.WithTimeout(parent, time.Hour)
	defer cancelChild()
	cancelParent()
	<-child.Done()
	fmt.Println(child.Err())
	// Output: context canceled
}

type requestIDKey struct{}

func Example_values() {
	ctx := context.WithValue(context.Background(), requestIDKey{}, "req-1")
	fmt.Println(ctx.Value(requestIDKey{}), ctx.Value("other"))
	// Output: req-1 <nil>
}

func Example_afterFuncAndCause() {
	ctx, cancel := context.WithCancelCause(context.Background())
	cancel(errors.New("shutting down"))
	fmt.Println(ctx.Err(), "|", context.Cause(ctx))
	// Output: context canceled | shutting down
}
