package funcs

import (
	"reflect"
	"testing"
)

func TestCounter(t *testing.T) {
	c1, c2 := Counter(), Counter()
	if c1() != 1 || c1() != 2 || c1() != 3 {
		t.Fatal("c1 should count 1, 2, 3")
	}
	if c2() != 1 { // независимый счётчик
		t.Fatal("c2 must start from 1")
	}
}

func TestCompose(t *testing.T) {
	inc := func(x int) int { return x + 1 }
	dbl := func(x int) int { return x * 2 }
	if got := Compose(inc, dbl)(5); got != 12 { // (5+1)*2
		t.Fatalf("Compose(inc, dbl)(5) = %d, want 12", got)
	}
	if got := Compose(dbl, inc)(5); got != 11 { // 5*2+1
		t.Fatalf("Compose(dbl, inc)(5) = %d, want 11", got)
	}
	if got := Compose()(7); got != 7 {
		t.Fatalf("Compose()(7) = %d, want 7", got)
	}
}

func TestSum(t *testing.T) {
	if Sum() != 0 || Sum(1, 2, 3) != 6 {
		t.Fatal("Sum wrong")
	}
	nums := []int{10, 20, 30}
	if Sum(nums...) != 60 {
		t.Fatal("Sum(nums...) wrong")
	}
}

func TestNewServer(t *testing.T) {
	if got := *NewServer(); got != (Server{Host: "localhost", Port: 8080}) {
		t.Fatalf("defaults = %+v", got)
	}
	got := *NewServer(WithPort(9000), WithTLS(), WithHost("example.com"))
	if got != (Server{Host: "example.com", Port: 9000, TLS: true}) {
		t.Fatalf("got %+v", got)
	}
	got = *NewServer(WithPort(1), WithPort(2)) // поздняя опция побеждает
	if got.Port != 2 {
		t.Fatalf("later option must win, port = %d", got.Port)
	}
	if NewServer() == NewServer() {
		t.Fatal("each call must return a new server")
	}
}

func TestMemoize(t *testing.T) {
	calls := 0
	slowSquare := func(x int) int {
		calls++
		return x * x
	}
	f := Memoize(slowSquare)
	for i := 0; i < 3; i++ {
		if f(4) != 16 {
			t.Fatal("wrong result")
		}
	}
	if f(5) != 25 || calls != 2 {
		t.Fatalf("calls = %d, want 2 (one per distinct argument)", calls)
	}
	zeroCalls := 0
	g := Memoize(func(x int) int { zeroCalls++; return 0 }) // результат 0 тоже кэшируется
	g(1)
	g(1)
	if zeroCalls != 1 {
		t.Fatalf("zero result must be cached, calls = %d", zeroCalls)
	}
}

func TestDeferredOrder(t *testing.T) {
	want := []string{"start", "end", "c", "b", "a"}
	if got := DeferredOrder(); !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}
