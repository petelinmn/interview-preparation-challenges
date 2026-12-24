package accesslog

import (
	"errors"
	"fmt"
	"io"
	"reflect"
	"strings"
	"testing"
	"testing/iotest"
	"time"
)

func line(path string, status int, latency string) string {
	return fmt.Sprintf("2024-05-01T12:00:00Z GET %s %d %s\n", path, status, latency)
}

func analyze(t *testing.T, input string, topN int) Report {
	t.Helper()
	r, err := Analyze(strings.NewReader(input), topN)
	if err != nil {
		t.Fatal(err)
	}
	return r
}

func TestAnalyze_Counts(t *testing.T) {
	input := line("/a", 200, "10ms") + line("/b", 201, "20ms") + line("/a", 404, "5ms") +
		line("/c", 500, "1s") + line("/a", 302, "7ms")

	r := analyze(t, input, 10)

	if r.Total != 5 || r.Malformed != 0 {
		t.Fatalf("total=%d malformed=%d", r.Total, r.Malformed)
	}
	want := map[string]int{"2xx": 2, "3xx": 1, "4xx": 1, "5xx": 1}
	if !reflect.DeepEqual(r.ByClass, want) {
		t.Fatalf("ByClass = %v", r.ByClass)
	}
}

func TestAnalyze_ClassesWithoutRequestsAreAbsent(t *testing.T) {
	r := analyze(t, line("/a", 200, "1ms"), 1)
	if _, ok := r.ByClass["5xx"]; ok || r.ByClass["2xx"] != 1 {
		t.Fatalf("ByClass = %v", r.ByClass)
	}
}

func TestAnalyze_TopPaths_QueryStrippedAndTieBreak(t *testing.T) {
	input := line("/users?page=1", 200, "1ms") + line("/users?page=2", 200, "1ms") + line("/users", 200, "1ms") +
		line("/zeta", 200, "1ms") + line("/alpha", 200, "1ms") + line("/rare", 200, "1ms")

	r := analyze(t, input, 3)

	want := []PathCount{{"/users", 3}, {"/alpha", 1}, {"/rare", 1}}
	if !reflect.DeepEqual(r.TopPaths, want) {
		t.Fatalf("TopPaths = %v, want %v", r.TopPaths, want)
	}
}

func TestAnalyze_TopNEdges(t *testing.T) {
	input := line("/a", 200, "1ms") + line("/b", 200, "1ms")

	if r := analyze(t, input, 0); r.TopPaths == nil || len(r.TopPaths) != 0 {
		t.Fatalf("topN=0: %#v", r.TopPaths)
	}
	if r := analyze(t, input, -3); len(r.TopPaths) != 0 {
		t.Fatalf("topN<0: %v", r.TopPaths)
	}
	if r := analyze(t, input, 100); len(r.TopPaths) != 2 {
		t.Fatalf("topN > distinct: %v", r.TopPaths)
	}
}

func TestAnalyze_MalformedLinesAreCountedAndSkipped(t *testing.T) {
	input := strings.Join([]string{
		"garbage",
		"2024-05-01T12:00:00Z GET /a 200",           // мало полей
		"2024-05-01T12:00:00Z GET /a 200 1ms extra", // много полей
		"yesterday GET /a 200 1ms",                  // время
		"2024-05-01T12:00:00Z GET /a OK 1ms",        // статус
		"2024-05-01T12:00:00Z GET /a 99 1ms",        // статус вне диапазона
		"2024-05-01T12:00:00Z GET /a 600 1ms",       // статус вне диапазона
		"2024-05-01T12:00:00Z GET /a 200 fast",      // задержка
		"2024-05-01T12:00:00Z GET /a 200 -5ms",      // отрицательная задержка
		strings.TrimSpace(line("/ok", 200, "3ms")),
	}, "\n") + "\n"

	r := analyze(t, input, 5)

	if r.Total != 1 || r.Malformed != 9 {
		t.Fatalf("total=%d malformed=%d, want 1 and 9", r.Total, r.Malformed)
	}
	if len(r.TopPaths) != 1 || r.TopPaths[0].Path != "/ok" {
		t.Fatalf("TopPaths = %v", r.TopPaths)
	}
}

func TestAnalyze_BlankLinesAreIgnored(t *testing.T) {
	r := analyze(t, "\n   \n"+line("/a", 200, "1ms")+"\n\t\n", 1)
	if r.Total != 1 || r.Malformed != 0 {
		t.Fatalf("total=%d malformed=%d", r.Total, r.Malformed)
	}
}

func TestAnalyze_LastLineWithoutNewline(t *testing.T) {
	r := analyze(t, strings.TrimSuffix(line("/a", 200, "1ms"), "\n"), 1)
	if r.Total != 1 {
		t.Fatalf("total=%d", r.Total)
	}
}

func TestAnalyze_Empty(t *testing.T) {
	r := analyze(t, "", 3)
	if r.Total != 0 || r.P95 != 0 || r.ByClass == nil || r.TopPaths == nil {
		t.Fatalf("%+v: want zero counters and non-nil collections", r)
	}
}

func TestAnalyze_P95NearestRank(t *testing.T) {
	var b strings.Builder
	for ms := 1; ms <= 100; ms++ {
		b.WriteString(line("/a", 200, fmt.Sprintf("%dms", ms)))
	}
	if r := analyze(t, b.String(), 1); r.P95 != 95*time.Millisecond {
		t.Fatalf("P95 of 1..100ms = %v, want 95ms", r.P95)
	}

	// 10 значений: ceil(0.95*10)=10 -> максимальное.
	b.Reset()
	for ms := 1; ms <= 10; ms++ {
		b.WriteString(line("/a", 200, fmt.Sprintf("%dms", ms)))
	}
	if r := analyze(t, b.String(), 1); r.P95 != 10*time.Millisecond {
		t.Fatalf("P95 of 1..10ms = %v, want 10ms", r.P95)
	}

	if r := analyze(t, line("/a", 200, "42ms"), 1); r.P95 != 42*time.Millisecond {
		t.Fatalf("single value: %v", r.P95)
	}
}

func TestAnalyze_UnsortedInputForP95(t *testing.T) {
	input := line("/a", 200, "500ms") + line("/a", 200, "1ms") + line("/a", 200, "100ms") + line("/a", 200, "2ms")
	if r := analyze(t, input, 1); r.P95 != 500*time.Millisecond {
		t.Fatalf("P95 = %v", r.P95)
	}
}

func TestAnalyze_VeryLongLine(t *testing.T) {
	long := "/p?" + strings.Repeat("x", 300_000)

	r := analyze(t, line(long, 200, "1ms")+line("/ok", 200, "1ms"), 5)

	if r.Total != 2 || r.Malformed != 0 {
		t.Fatalf("total=%d malformed=%d: very long lines must be handled", r.Total, r.Malformed)
	}
}

func TestAnalyze_ReadErrorIsReturned(t *testing.T) {
	boom := errors.New("disk failure")
	src := io.MultiReader(strings.NewReader(line("/a", 200, "1ms")), iotest.ErrReader(boom))

	r, err := Analyze(src, 3)

	if !errors.Is(err, boom) {
		t.Fatalf("err = %v", err)
	}
	if r.Total != 0 {
		t.Fatalf("a failed Analyze must return the zero Report, got %+v", r)
	}
}
