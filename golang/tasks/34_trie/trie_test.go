package trie

import (
	"reflect"
	"testing"
)

func build(keys ...string) *Trie[int] {
	t := New[int]()
	for i, k := range keys {
		t.Put(k, i)
	}
	return t
}

func TestPutGetHasLen(t *testing.T) {
	tr := build("car", "cart", "cat")
	if tr.Len() != 3 {
		t.Fatalf("Len = %d", tr.Len())
	}
	if v, ok := tr.Get("cart"); !ok || v != 1 {
		t.Fatalf("Get(cart) = %v, %v", v, ok)
	}
	if tr.Has("ca") || tr.Has("carts") || tr.Has("") {
		t.Fatal("prefixes and extensions must not count as keys")
	}
	tr.Put("car", 99)
	if v, _ := tr.Get("car"); v != 99 || tr.Len() != 3 {
		t.Fatalf("overwrite: v = %d, Len = %d", v, tr.Len())
	}
}

func TestEmptyKey(t *testing.T) {
	tr := New[string]()
	tr.Put("", "root")
	if v, ok := tr.Get(""); !ok || v != "root" || tr.Len() != 1 {
		t.Fatalf("got %v %v len %d", v, ok, tr.Len())
	}
	if got := tr.WithPrefix("", 0); !reflect.DeepEqual(got, []string{""}) {
		t.Fatalf("got %q", got)
	}
	if !tr.Delete("") || tr.Len() != 0 || tr.Has("") {
		t.Fatal("delete of the empty key failed")
	}
}

func TestWithPrefixIsSortedAndLimited(t *testing.T) {
	tr := build("tea", "ten", "to", "tear", "team", "a", "ted")
	got := tr.WithPrefix("te", 0)
	want := []string{"tea", "team", "tear", "ted", "ten"}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
	if got := tr.WithPrefix("te", 2); !reflect.DeepEqual(got, []string{"tea", "team"}) {
		t.Fatalf("limit 2: %v", got)
	}
	if got := tr.WithPrefix("", 0); len(got) != 7 || got[0] != "a" {
		t.Fatalf("all: %v", got)
	}
	got = tr.WithPrefix("zzz", 0)
	if got == nil || len(got) != 0 {
		t.Fatalf("missing prefix must give empty non-nil slice, got %#v", got)
	}
}

func TestUnicode(t *testing.T) {
	tr := build("я", "яблоко", "яблони", "😀x", "😀")
	if got := tr.WithPrefix("ябло", 0); !reflect.DeepEqual(got, []string{"яблоко", "яблони"}) && !reflect.DeepEqual(got, []string{"яблони", "яблоко"}) {
		t.Fatalf("got %v", got)
	}
	if got := tr.WithPrefix("ябл", 0); !reflect.DeepEqual(got, []string{"яблоко", "яблони"}) {
		t.Fatalf("rune order: %v", got)
	}
	if got := tr.WithPrefix("😀", 0); !reflect.DeepEqual(got, []string{"😀", "😀x"}) {
		t.Fatalf("emoji: %v", got)
	}
	if s, ok := tr.Longest("яблокообразный"); !ok || s != "яблоко" {
		t.Fatalf("Longest = %q %v", s, ok)
	}
}

func TestDeleteKeepsPrefixesAndPrunes(t *testing.T) {
	tr := build("car", "cart")
	before := tr.Nodes()
	if !tr.Delete("cart") {
		t.Fatal("delete must succeed")
	}
	if !tr.Has("car") || tr.Has("cart") || tr.Len() != 1 {
		t.Fatal("car must survive")
	}
	if tr.Nodes() != before-1 {
		t.Fatalf("nodes = %d, want %d", tr.Nodes(), before-1)
	}
	if !tr.Delete("car") || tr.Nodes() != 1 {
		t.Fatalf("empty trie must have only the root, nodes = %d", tr.Nodes())
	}
	if tr.Delete("car") || tr.Delete("zzz") || tr.Delete("c") {
		t.Fatal("deleting missing keys must return false")
	}
}

func TestDeleteInnerKeyKeepsBranch(t *testing.T) {
	tr := build("car", "cart", "cat")
	nodes := tr.Nodes()
	if !tr.Delete("car") {
		t.Fatal("delete failed")
	}
	if tr.Nodes() != nodes {
		t.Fatalf("nodes changed from %d to %d: the branch to cart is still needed", nodes, tr.Nodes())
	}
	if !tr.Has("cart") || !tr.Has("cat") {
		t.Fatal("other keys lost")
	}
}

func TestDeleteClearsValue(t *testing.T) {
	tr := New[*int]()
	x := 1
	tr.Put("a", &x)
	tr.Put("ab", &x)
	tr.Delete("a")
	if v, ok := tr.Get("a"); ok || v != nil {
		t.Fatalf("got %v %v", v, ok)
	}
	tr.Put("a", nil)
	if _, ok := tr.Get("a"); !ok {
		t.Fatal("nil value is still a present key")
	}
}

func TestLongest(t *testing.T) {
	tr := build("/api", "/api/users", "/")
	cases := map[string]string{
		"/api/users/42": "/api/users",
		"/api/orders":   "/api",
		"/health":       "/",
	}
	for in, want := range cases {
		if got, ok := tr.Longest(in); !ok || got != want {
			t.Errorf("Longest(%q) = %q, %v; want %q", in, got, ok, want)
		}
	}
	if _, ok := tr.Longest("x"); ok {
		t.Fatal("no key is a prefix of x")
	}
	tr.Put("", 0)
	if got, ok := tr.Longest("x"); !ok || got != "" {
		t.Fatalf("empty key matches everything: %q %v", got, ok)
	}
}

func TestManyKeys(t *testing.T) {
	tr := New[int]()
	for i := 0; i < 5000; i++ {
		tr.Put(string(rune('a'+i%26))+string(rune('a'+i/26%26))+string(rune('a'+i/676)), i)
	}
	if tr.Len() != 5000 {
		t.Fatalf("Len = %d", tr.Len())
	}
	for i := 0; i < 5000; i++ {
		if !tr.Delete(string(rune('a'+i%26)) + string(rune('a'+i/26%26)) + string(rune('a'+i/676))) {
			t.Fatalf("delete %d failed", i)
		}
	}
	if tr.Len() != 0 || tr.Nodes() != 1 {
		t.Fatalf("Len = %d, Nodes = %d", tr.Len(), tr.Nodes())
	}
}
