package iolesson

import (
	"bytes"
	"errors"
	"io"
	"os"
	"path/filepath"
	"reflect"
	"strings"
	"testing"
	"testing/iotest"
)

func TestCountLines(t *testing.T) {
	tests := []struct {
		name string
		in   string
		want int
	}{
		{"empty", "", 0},
		{"one line no newline", "abc", 1},
		{"one line with newline", "abc\n", 1},
		{"three lines", "a\nb\nc\n", 3},
		{"last without newline", "a\nb\nc", 3},
		{"blank lines count", "\n\n", 2},
		{"very long line", strings.Repeat("x", 200_000) + "\nshort", 2},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			got, err := CountLines(strings.NewReader(tt.in))
			if err != nil || got != tt.want {
				t.Fatalf("got %d, %v; want %d", got, err, tt.want)
			}
		})
	}

	boom := errors.New("disk error")
	_, err := CountLines(io.MultiReader(strings.NewReader("a\nb"), iotest.ErrReader(boom)))
	if !errors.Is(err, boom) {
		t.Fatalf("reader error must be returned, got %v", err)
	}
}

func TestUpperCopy(t *testing.T) {
	var out bytes.Buffer
	if err := UpperCopy(&out, strings.NewReader("hello, мир!\nline2")); err != nil {
		t.Fatal(err)
	}
	if out.String() != "HELLO, МИР!\nLINE2" {
		t.Fatalf("got %q", out.String())
	}

	out.Reset()
	// Читатель, отдающий по одному байту: многобайтовые руны приходят по частям.
	if err := UpperCopy(&out, iotest.OneByteReader(strings.NewReader("привет"))); err != nil {
		t.Fatal(err)
	}
	if out.String() != "ПРИВЕТ" {
		t.Fatalf("one-byte reader: got %q", out.String())
	}

	boom := errors.New("net down")
	if err := UpperCopy(io.Discard, iotest.ErrReader(boom)); !errors.Is(err, boom) {
		t.Fatalf("read error must be returned, got %v", err)
	}
}

func TestParseEnv(t *testing.T) {
	in := "# comment\nA=1\n\n  B = two words \nC=x=y\n  # indented comment\nA=3\n"
	got, err := ParseEnv(strings.NewReader(in))
	want := map[string]string{"A": "3", "B": "two words", "C": "x=y"}
	if err != nil || !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, %v; want %v", got, err, want)
	}

	if got, err := ParseEnv(strings.NewReader("")); err != nil || got == nil || len(got) != 0 {
		t.Fatalf("empty: %#v, %v; want empty non-nil map", got, err)
	}

	_, err = ParseEnv(strings.NewReader("A=1\n\nbroken\nB=2"))
	if err == nil || err.Error() != "line 3: missing '='" {
		t.Fatalf("err = %v", err)
	}
}

func TestSaveAndLoad(t *testing.T) {
	path := filepath.Join(t.TempDir(), "deep", "nested", "file.txt")
	got, err := SaveAndLoad(path, []byte("hello"))
	if err != nil || string(got) != "hello" {
		t.Fatalf("got %q, %v", got, err)
	}
	if _, err := os.Stat(path); err != nil {
		t.Fatalf("file must exist: %v", err)
	}
	// перезапись существующего файла
	if got, err := SaveAndLoad(path, []byte("v2")); err != nil || string(got) != "v2" {
		t.Fatalf("overwrite: %q, %v", got, err)
	}
}

func TestReadAllLimited(t *testing.T) {
	data, err := ReadAllLimited(strings.NewReader("12345"), 5) // ровно лимит: допустимо
	if err != nil || string(data) != "12345" {
		t.Fatalf("at limit: %q, %v", data, err)
	}
	data, err = ReadAllLimited(strings.NewReader("123456"), 5)
	if !errors.Is(err, ErrTooLarge) || data != nil {
		t.Fatalf("over limit: %q, %v", data, err)
	}
	data, err = ReadAllLimited(strings.NewReader(""), 5)
	if err != nil || len(data) != 0 {
		t.Fatalf("empty: %q, %v", data, err)
	}
	boom := errors.New("boom")
	if _, err := ReadAllLimited(iotest.ErrReader(boom), 10); !errors.Is(err, boom) {
		t.Fatalf("reader error: %v", err)
	}
}
