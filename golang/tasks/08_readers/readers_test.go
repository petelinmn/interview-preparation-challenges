package readers

import (
	"bytes"
	"errors"
	"io"
	"reflect"
	"strings"
	"testing"
	"testing/iotest"
)

func TestUpperReader_ReadAll(t *testing.T) {
	got, err := io.ReadAll(NewUpperReader(strings.NewReader("Hello, world 123!")))
	if err != nil || string(got) != "HELLO, WORLD 123!" {
		t.Fatalf("got %q, %v", got, err)
	}
}

func TestUpperReader_UTF8Untouched(t *testing.T) {
	in := "ñandú привет 日本 abc"
	got, _ := io.ReadAll(NewUpperReader(strings.NewReader(in)))
	if string(got) != "ñANDú привет 日本 ABC" {
		t.Fatalf("got %q", got)
	}
}

func TestUpperReader_AnyBufferSize(t *testing.T) {
	r := NewUpperReader(iotest.OneByteReader(strings.NewReader("abc DEF xyz")))
	got, err := io.ReadAll(r)
	if err != nil || string(got) != "ABC DEF XYZ" {
		t.Fatalf("got %q, %v", got, err)
	}
	if err := iotest.TestReader(NewUpperReader(strings.NewReader("abc")), []byte("ABC")); err != nil {
		t.Fatalf("iotest.TestReader: %v", err)
	}
}

func TestUpperReader_PropagatesErrors(t *testing.T) {
	boom := errors.New("boom")
	r := NewUpperReader(iotest.ErrReader(boom))

	_, err := io.ReadAll(r)

	if !errors.Is(err, boom) {
		t.Fatalf("got %v", err)
	}
}

func TestUpperReader_DataWithErrorTogether(t *testing.T) {
	r := NewUpperReader(iotest.DataErrReader(strings.NewReader("abc")))
	got, err := io.ReadAll(r)
	if err != nil || string(got) != "ABC" {
		t.Fatalf("got %q, %v", got, err)
	}
}

func TestCountingWriter(t *testing.T) {
	var buf bytes.Buffer
	cw := NewCountingWriter(&buf)

	_, _ = io.WriteString(cw, "hello")
	_, _ = io.WriteString(cw, " world")

	if cw.Count() != 11 || buf.String() != "hello world" {
		t.Fatalf("count=%d buf=%q", cw.Count(), buf.String())
	}
	if NewCountingWriter(io.Discard).Count() != 0 {
		t.Fatal("fresh writer must report zero")
	}
}

type shortWriter struct{ limit int }

func (s shortWriter) Write(p []byte) (int, error) {
	if len(p) > s.limit {
		return s.limit, io.ErrShortWrite
	}
	return len(p), nil
}

func TestCountingWriter_CountsOnlyAcceptedBytes(t *testing.T) {
	cw := NewCountingWriter(shortWriter{limit: 3})

	n, err := cw.Write([]byte("abcdef"))

	if n != 3 || !errors.Is(err, io.ErrShortWrite) {
		t.Fatalf("n=%d err=%v", n, err)
	}
	if cw.Count() != 3 {
		t.Fatalf("Count = %d, want 3", cw.Count())
	}
}

func TestCountingWriter_WorksWithIOCopy(t *testing.T) {
	cw := NewCountingWriter(io.Discard)
	n, err := io.Copy(cw, strings.NewReader(strings.Repeat("x", 100_000)))
	if err != nil || n != 100_000 || cw.Count() != 100_000 {
		t.Fatalf("n=%d count=%d err=%v", n, cw.Count(), err)
	}
}

func collect(t *testing.T, input string) []string {
	t.Helper()
	lines := []string{}
	err := ReadLines(strings.NewReader(input), func(line string) error {
		lines = append(lines, line)
		return nil
	})
	if err != nil {
		t.Fatalf("ReadLines(%q): %v", input, err)
	}
	return lines
}

func TestReadLines(t *testing.T) {
	cases := []struct {
		name, in string
		want     []string
	}{
		{"empty", "", []string{}},
		{"single no newline", "abc", []string{"abc"}},
		{"single with newline", "abc\n", []string{"abc"}},
		{"several", "a\nb\nc\n", []string{"a", "b", "c"}},
		{"last without newline", "a\nb", []string{"a", "b"}},
		{"crlf", "a\r\nb\r\n", []string{"a", "b"}},
		{"empty lines kept", "a\n\nb\n\n", []string{"a", "", "b", ""}},
		{"only newline", "\n", []string{""}},
		{"cr inside kept", "a\rb\n", []string{"a\rb"}},
		{"unicode", "привет\n日本\n", []string{"привет", "日本"}},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			if got := collect(t, tc.in); !reflect.DeepEqual(got, tc.want) {
				t.Fatalf("got %q, want %q", got, tc.want)
			}
		})
	}
}

func TestReadLines_VeryLongLine(t *testing.T) {
	long := strings.Repeat("x", 300_000)

	got := collect(t, long+"\nshort\n")

	if len(got) != 2 || len(got[0]) != 300_000 || got[1] != "short" {
		t.Fatalf("got %d lines, first len %d", len(got), len(got[0]))
	}
}

func TestReadLines_SlowReader(t *testing.T) {
	r := iotest.OneByteReader(strings.NewReader("ab\ncd\r\nef"))
	var got []string
	if err := ReadLines(r, func(l string) error { got = append(got, l); return nil }); err != nil {
		t.Fatal(err)
	}
	if !reflect.DeepEqual(got, []string{"ab", "cd", "ef"}) {
		t.Fatalf("got %q", got)
	}
}

func TestReadLines_CallbackErrorStopsReading(t *testing.T) {
	stop := errors.New("stop")
	calls := 0

	err := ReadLines(strings.NewReader("a\nb\nc\n"), func(string) error {
		calls++
		if calls == 2 {
			return stop
		}
		return nil
	})

	if !errors.Is(err, stop) || calls != 2 {
		t.Fatalf("err=%v calls=%d", err, calls)
	}
}

func TestReadLines_ReaderErrorIsReturned(t *testing.T) {
	boom := errors.New("disk failure")
	r := io.MultiReader(strings.NewReader("a\nb"), iotest.ErrReader(boom))
	var got []string

	err := ReadLines(r, func(l string) error { got = append(got, l); return nil })

	if !errors.Is(err, boom) {
		t.Fatalf("got %v", err)
	}
	if len(got) == 0 || got[0] != "a" {
		t.Fatalf("lines before the error must be delivered: %q", got)
	}
}
