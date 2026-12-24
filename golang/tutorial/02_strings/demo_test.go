package stringsx

import (
	"fmt"
	"strings"
	"unicode/utf8"
)

func Example_stringIsBytes() {
	s := "привет"
	fmt.Println(len(s), utf8.RuneCountInString(s), len([]rune(s)))
	fmt.Println(s[0], string([]rune(s)[0])) // s[0] — байт, не буква
	// Output:
	// 12 6 6
	// 208 п
}

func Example_rangeYieldsRunes() {
	for i, r := range "aя" {
		fmt.Println(i, string(r), r)
	}
	// Output:
	// 0 a 97
	// 1 я 1103
}

func Example_builder() {
	var b strings.Builder
	for i := 0; i < 3; i++ {
		fmt.Fprintf(&b, "[%d]", i) // Builder реализует io.Writer
	}
	b.WriteString("!")
	fmt.Println(b.String(), b.Len())
	// Output: [0][1][2]! 10
}

type point struct {
	X, Y int
}

func Example_verbs() {
	p := point{1, 2}
	fmt.Printf("%v | %+v | %#v | %T\n", p, p, p, p)
	fmt.Printf("%d %5d|%-5d| %x %q %.3f %s%%\n", 42, 42, 42, 255, "hi", 3.14159, "100")
	// Output:
	// {1 2} | {X:1 Y:2} | stringsx.point{X:1, Y:2} | stringsx.point
	// 42    42|42   | ff "hi" 3.142 100%
}

func Example_stringsPackage() {
	fmt.Println(strings.Split("a,b,c", ","), strings.Contains("hello", "ell"))
	fmt.Println(strings.ToUpper("héllo"), strings.TrimSpace("  x \n"), strings.Repeat("ab", 3))
	before, after, found := strings.Cut("key=value=x", "=")
	fmt.Println(before, after, found)
	// Output:
	// [a b c] true
	// HÉLLO x ababab
	// key value=x true
}
