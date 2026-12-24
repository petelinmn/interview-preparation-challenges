package wordcount

import (
	"reflect"
	"testing"
)

func TestTopWords_Basic(t *testing.T) {
	got := TopWords("a b a c b a", 2)
	want := []WordCount{{"a", 3}, {"b", 2}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestTopWords_CaseInsensitive(t *testing.T) {
	got := TopWords("Go go GO gO", 5)
	want := []WordCount{{"go", 4}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestTopWords_Punctuation(t *testing.T) {
	got := TopWords("Hello, world! Hello... world? (hello)", 3)
	want := []WordCount{{"hello", 3}, {"world", 2}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestTopWords_Cyrillic(t *testing.T) {
	got := TopWords("Привет мир, привет ПРИВЕТ", 2)
	want := []WordCount{{"привет", 3}, {"мир", 1}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestTopWords_Digits(t *testing.T) {
	got := TopWords("http2 http2 v3 v3 v3 2024", 10)
	want := []WordCount{{"v3", 3}, {"http2", 2}, {"2024", 1}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestTopWords_TieBrokenByWord(t *testing.T) {
	// Запускаем несколько раз: порядок обхода map случайный.
	for i := 0; i < 20; i++ {
		got := TopWords("pear apple mango banana", 3)
		want := []WordCount{{"apple", 1}, {"banana", 1}, {"mango", 1}}
		if !reflect.DeepEqual(got, want) {
			t.Fatalf("run %d: got %v, want %v", i, got, want)
		}
	}
}

func TestTopWords_LimitsAndEmpty(t *testing.T) {
	if got := TopWords("a b c", 100); len(got) != 3 {
		t.Fatalf("n larger than distinct words: got %v", got)
	}
	for _, n := range []int{0, -1} {
		got := TopWords("a b c", n)
		if got == nil || len(got) != 0 {
			t.Fatalf("n=%d: want empty non-nil slice, got %#v", n, got)
		}
	}
	if got := TopWords("   ,,, !!! ", 5); got == nil || len(got) != 0 {
		t.Fatalf("no words: want empty non-nil slice, got %#v", got)
	}
}
