package runes

import "testing"

func TestReverse(t *testing.T) {
	cases := map[string]string{"": "", "abc": "cba", "привет": "тевирп", "a": "a", "日本語": "語本日"}
	for in, want := range cases {
		if got := Reverse(in); got != want {
			t.Errorf("Reverse(%q) = %q, want %q", in, got, want)
		}
	}
}

func TestReverse_InvalidUTF8BecomesReplacementRune(t *testing.T) {
	got := Reverse("a\xffb")
	if got != "b\uFFFDa" {
		t.Fatalf("got %q", got)
	}
}

func TestTruncate(t *testing.T) {
	cases := []struct {
		in   string
		max  int
		want string
	}{
		{"hello", 10, "hello"},
		{"hello", 5, "hello"},
		{"hello", 4, "hel…"},
		{"привет мир", 6, "приве…"},
		{"привет", 6, "привет"},
		{"hello", 1, "…"},
		{"a", 1, "a"},
		{"hello", 0, ""},
		{"hello", -3, ""},
		{"", 3, ""},
	}
	for _, c := range cases {
		if got := Truncate(c.in, c.max); got != c.want {
			t.Errorf("Truncate(%q, %d) = %q, want %q", c.in, c.max, got, c.want)
		}
	}
}

func TestTruncate_NeverSplitsARune(t *testing.T) {
	got := Truncate("日本語のテキスト", 4)
	if got != "日本語…" {
		t.Fatalf("got %q", got)
	}
}

func TestIsPalindrome(t *testing.T) {
	yes := []string{"", "a", "А роза упала на лапу Азора", "A man, a plan, a canal: Panama", "12321", "Madam"}
	no := []string{"ab", "hello", "Привет", "12345"}
	for _, s := range yes {
		if !IsPalindrome(s) {
			t.Errorf("IsPalindrome(%q) = false", s)
		}
	}
	for _, s := range no {
		if IsPalindrome(s) {
			t.Errorf("IsPalindrome(%q) = true", s)
		}
	}
}

func TestInitials(t *testing.T) {
	cases := map[string]string{
		"ivan petrov":              "IP",
		"  ivan   petrov-sidorov ": "IPS",
		"":                         "",
		"анна мария":               "АМ",
		"x":                        "X",
	}
	for in, want := range cases {
		if got := Initials(in); got != want {
			t.Errorf("Initials(%q) = %q, want %q", in, got, want)
		}
	}
}

func TestLengths(t *testing.T) {
	if ByteLen("привет") != 12 || RuneLen("привет") != 6 {
		t.Fatalf("got %d bytes, %d runes", ByteLen("привет"), RuneLen("привет"))
	}
	if ByteLen("abc") != 3 || RuneLen("") != 0 {
		t.Fatal("ascii/empty lengths are wrong")
	}
}
