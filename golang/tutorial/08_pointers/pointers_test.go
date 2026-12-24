package pointers

import (
	"reflect"
	"testing"
)

func TestIncrementSwapCoalesce(t *testing.T) {
	n := 5
	Increment(&n)
	Increment(&n)
	if n != 7 {
		t.Fatalf("n = %d", n)
	}

	a, b := 1, 2
	Swap(&a, &b)
	if a != 2 || b != 1 {
		t.Fatalf("a=%d b=%d", a, b)
	}

	x := 10
	if Coalesce(&x, 99) != 10 || Coalesce(nil, 99) != 99 {
		t.Fatal("Coalesce wrong")
	}
	zero := 0
	if Coalesce(&zero, 99) != 0 { // «ноль» это не «нет значения»
		t.Fatal("pointer to zero must be returned as 0")
	}
}

func TestDeepCopy(t *testing.T) {
	orig := Config{Name: "a", Tags: []string{"x", "y"}, Limits: map[string]int{"cpu": 2}}
	cp := DeepCopy(orig)
	if !reflect.DeepEqual(orig, cp) {
		t.Fatalf("copy differs: %v vs %v", orig, cp)
	}

	cp.Tags[0] = "changed"
	cp.Limits["cpu"] = 100
	cp.Name = "b"
	if orig.Tags[0] != "x" || orig.Limits["cpu"] != 2 || orig.Name != "a" {
		t.Fatalf("original changed: %v", orig)
	}

	orig.Tags[1] = "changed-too"
	if cp.Tags[1] != "y" {
		t.Fatalf("copy shares tags with original: %v", cp.Tags)
	}

	empty := DeepCopy(Config{})
	if empty.Tags != nil || empty.Limits != nil {
		t.Fatalf("nil must stay nil: %#v", empty)
	}
}

func TestApplyDiscount(t *testing.T) {
	items := []Item{{"a", 100}, {"b", 250}, {"c", 9}}
	ApplyDiscount(items, 10)
	want := []Item{{"a", 90}, {"b", 225}, {"c", 9}} // 9*10/100 = 0
	if !reflect.DeepEqual(items, want) {
		t.Fatalf("items = %v, want %v", items, want)
	}
}

func TestFindItem(t *testing.T) {
	items := []Item{{"a", 1}, {"b", 2}}
	p := FindItem(items, "b")
	if p == nil {
		t.Fatal("not found")
	}
	p.Price = 50
	if items[1].Price != 50 {
		t.Fatalf("pointer must point into the slice, items = %v", items)
	}
	if FindItem(items, "zzz") != nil {
		t.Fatal("missing item must give nil")
	}
	if FindItem(nil, "a") != nil {
		t.Fatal("nil slice must give nil")
	}
}
