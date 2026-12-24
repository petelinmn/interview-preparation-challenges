package iolesson

import (
	"bufio"
	"bytes"
	"fmt"
	"io"
	"os"
	"path/filepath"
	"strings"
)

func Example_readerWriterCompose() {
	var buf bytes.Buffer
	n, _ := io.Copy(&buf, strings.NewReader("stream"))
	fmt.Println(n, buf.String())
	// Output: 6 stream
}

func Example_readAll() {
	data, err := io.ReadAll(strings.NewReader("hello"))
	fmt.Println(string(data), err)
	// Output: hello <nil>
}

func Example_scannerLines() {
	sc := bufio.NewScanner(strings.NewReader("one\ntwo\nthree"))
	for sc.Scan() {
		fmt.Print(sc.Text(), "|")
	}
	fmt.Println(sc.Err())
	// Output: one|two|three|<nil>
}

func Example_scannerWords() {
	sc := bufio.NewScanner(strings.NewReader("go is  fun"))
	sc.Split(bufio.ScanWords)
	words := 0
	for sc.Scan() {
		words++
	}
	fmt.Println(words)
	// Output: 3
}

func Example_scannerTooLong() {
	sc := bufio.NewScanner(strings.NewReader(strings.Repeat("x", 70_000)))
	for sc.Scan() {
	}
	fmt.Println(sc.Err()) // длиннее 64 КБ
	// Output: bufio.Scanner: token too long
}

func Example_bufferedWriterNeedsFlush() {
	var out bytes.Buffer
	w := bufio.NewWriter(&out)
	w.WriteString("data")
	fmt.Println(out.Len()) // пока в буфере bufio
	w.Flush()
	fmt.Println(out.Len())
	// Output:
	// 0
	// 4
}

func Example_files() {
	dir, _ := os.MkdirTemp("", "lesson")
	defer os.RemoveAll(dir)
	path := filepath.Join(dir, "a.txt")
	_ = os.WriteFile(path, []byte("hi"), 0o644)
	data, _ := os.ReadFile(path)
	_, err := os.ReadFile(filepath.Join(dir, "missing.txt"))
	fmt.Println(string(data), os.IsNotExist(err))
	// Output: hi true
}
