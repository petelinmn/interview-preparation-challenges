package testingx

import (
	"strings"
	"testing"
	"unicode/utf8"
)

// Table-driven тест: случаи описаны данными, цикл один.
func TestSlugify(t *testing.T) {
	tests := []struct {
		name string
		in   string
		want string
	}{
		{"empty", "", ""},
		{"simple", "Hello World", "hello-world"},
		{"punctuation and spaces", "  Hello,   World!  ", "hello-world"},
		{"digits kept", "Go 1.25 released", "go-1-25-released"},
		{"cyrillic", "Привет, Мир", "привет-мир"},
		{"only punctuation", "---!!!", ""},
		{"no separators needed", "abc", "abc"},
		{"tabs and newlines", "a\tb\nc", "a-b-c"},
		// TODO: добавь свои случаи (юникод, цифры, только знаки препинания).
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			if got := Slugify(tt.in); got != tt.want {
				t.Errorf("Slugify(%q) = %q, want %q", tt.in, got, tt.want)
			}
		})
	}
}

// Свойства, которые должны выполняться для ЛЮБОЙ строки. При обычном
// go test проверяются только строки из f.Add; с -fuzz Go генерирует новые.
func FuzzSlugify(f *testing.F) {
	for _, seed := range []string{"", "Hello World", "  a--b  ", "Привет, Мир", "x\x00y", "\xff"} {
		f.Add(seed)
	}
	f.Fuzz(func(t *testing.T, s string) {
		got := Slugify(s)
		if strings.HasPrefix(got, "-") || strings.HasSuffix(got, "-") || strings.Contains(got, "--") {
			t.Fatalf("Slugify(%q) = %q: bad dashes", s, got)
		}
		if got != strings.ToLower(got) {
			t.Fatalf("Slugify(%q) = %q: not lowercase", s, got)
		}
		if again := Slugify(got); again != got { // идемпотентность
			t.Fatalf("Slugify not idempotent: %q -> %q -> %q", s, got, again)
		}
		if !utf8.ValidString(got) {
			t.Fatalf("Slugify(%q) = %q: invalid UTF-8", s, got)
		}
	})
}

func BenchmarkSlugify(b *testing.B) {
	title := "  The Quick, Brown Fox -- jumps over 13 lazy dogs!  "
	b.ReportAllocs()
	for b.Loop() { // Go 1.24+: b.Loop вместо for i := 0; i < b.N; i++
		Slugify(title)
	}
}
