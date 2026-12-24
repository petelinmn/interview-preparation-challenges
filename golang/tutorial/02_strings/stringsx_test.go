package stringsx

import (
	"errors"
	"reflect"
	"strconv"
	"strings"
	"testing"
)

func TestReverse(t *testing.T) {
	for in, want := range map[string]string{
		"":       "",
		"a":      "a",
		"abc":    "cba",
		"привет": "тевирп",
		"a世界":    "界世a",
	} {
		if got := Reverse(in); got != want {
			t.Errorf("Reverse(%q) = %q, want %q", in, got, want)
		}
	}
}

func TestInitials(t *testing.T) {
	for in, want := range map[string]string{
		"":    "",
		"ann": "A",
		"иван петрович сидоров": "ИПС",
		"  ann \t lee  ": "AL",
	} {
		if got := Initials(in); got != want {
			t.Errorf("Initials(%q) = %q, want %q", in, got, want)
		}
	}
}

func TestJoinNonEmpty(t *testing.T) {
	if got := JoinNonEmpty("-", "a", "", "b"); got != "a-b" {
		t.Fatalf("got %q", got)
	}
	if got := JoinNonEmpty(", "); got != "" {
		t.Fatalf("no parts: got %q", got)
	}
	if got := JoinNonEmpty("/", "", ""); got != "" {
		t.Fatalf("only empty: got %q", got)
	}
	if got := JoinNonEmpty("/", "x"); got != "x" {
		t.Fatalf("single: got %q", got)
	}
}

func TestParseKeyValues(t *testing.T) {
	got, err := ParseKeyValues("a=1, b = 2,c=-3")
	if err != nil || !reflect.DeepEqual(got, map[string]int{"a": 1, "b": 2, "c": -3}) {
		t.Fatalf("got %v, %v", got, err)
	}

	got, err = ParseKeyValues("")
	if err != nil || got == nil || len(got) != 0 {
		t.Fatalf("empty input: got %#v, %v; want empty non-nil map", got, err)
	}

	if _, err := ParseKeyValues("a=1,b"); err == nil || !strings.Contains(err.Error(), `bad pair "b"`) {
		t.Fatalf("missing '=': err = %v", err)
	}

	_, err = ParseKeyValues("a=1,b=x")
	if !errors.Is(err, strconv.ErrSyntax) || !strings.Contains(err.Error(), "b=x") {
		t.Fatalf("bad number: err = %v", err)
	}
}

func TestDescribe(t *testing.T) {
	if got, want := Describe("Ann", 30, 1234.5), `name="Ann" age=30 balance=1234.50`; got != want {
		t.Fatalf("got %s, want %s", got, want)
	}
	if got, want := Describe(`A"b`, 0, 0), `name="A\"b" age=0 balance=0.00`; got != want {
		t.Fatalf("got %s, want %s", got, want)
	}
}
