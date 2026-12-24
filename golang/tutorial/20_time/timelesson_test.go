package timelesson

import (
	"testing"
	"time"
)

func date(y int, m time.Month, d, hh, mm int) time.Time {
	return time.Date(y, m, d, hh, mm, 0, 0, time.UTC)
}

func TestParseDate(t *testing.T) {
	got, err := ParseDate("2024-02-29")
	if err != nil || !got.Equal(date(2024, 2, 29, 0, 0)) || got.Location() != time.UTC {
		t.Fatalf("got %v, %v", got, err)
	}
	for _, bad := range []string{"", "2023-02-29", "2024-13-01", "29-02-2024", "2024-02-29T10:00:00Z", "2024-2-9x"} {
		if _, err := ParseDate(bad); err == nil {
			t.Errorf("ParseDate(%q) must fail", bad)
		}
	}
}

func TestDaysBetween(t *testing.T) {
	tests := []struct {
		a, b string
		want int
	}{
		{"2024-01-01", "2024-03-01", 60},
		{"2023-01-01", "2023-03-01", 59},
		{"2024-03-01", "2024-01-01", -60},
		{"2024-05-05", "2024-05-05", 0},
		{"2023-12-31", "2024-01-01", 1},
	}
	for _, tt := range tests {
		if got, err := DaysBetween(tt.a, tt.b); err != nil || got != tt.want {
			t.Errorf("DaysBetween(%s, %s) = %d, %v; want %d", tt.a, tt.b, got, err, tt.want)
		}
	}
	if _, err := DaysBetween("bad", "2024-01-01"); err == nil {
		t.Error("bad first date must fail")
	}
	if _, err := DaysBetween("2024-01-01", "2024-02-30"); err == nil {
		t.Error("bad second date must fail")
	}
}

func TestFormatDuration(t *testing.T) {
	tests := map[time.Duration]string{
		0:                              "0s",
		45 * time.Second:               "45s",
		3723 * time.Second:             "1h 2m 3s",
		90 * time.Minute:               "1h 30m",
		25 * time.Hour:                 "25h",
		1500 * time.Millisecond:        "1s",
		999 * time.Millisecond:         "0s",
		-90 * time.Second:              "-1m 30s",
		-1500 * time.Millisecond:       "-1s",
		time.Hour + 5*time.Second:      "1h 5s",
		2*time.Minute + 59*time.Second: "2m 59s",
	}
	for d, want := range tests {
		if got := FormatDuration(d); got != want {
			t.Errorf("FormatDuration(%v) = %q, want %q", d, got, want)
		}
	}
}

func TestNextWeekday(t *testing.T) {
	monday := date(2024, 1, 1, 12, 30) // 2024-01-01 — понедельник
	tests := []struct {
		wd   time.Weekday
		want time.Time
	}{
		{time.Monday, date(2024, 1, 8, 12, 30)}, // тот же день недели: через неделю
		{time.Tuesday, date(2024, 1, 2, 12, 30)},
		{time.Wednesday, date(2024, 1, 3, 12, 30)},
		{time.Sunday, date(2024, 1, 7, 12, 30)},
	}
	for _, tt := range tests {
		if got := NextWeekday(monday, tt.wd); !got.Equal(tt.want) {
			t.Errorf("NextWeekday(Mon, %v) = %v, want %v", tt.wd, got, tt.want)
		}
	}
	// через границу месяца и года
	if got := NextWeekday(date(2023, 12, 31, 9, 0), time.Monday); !got.Equal(date(2024, 1, 1, 9, 0)) {
		t.Errorf("year boundary: %v", got)
	}
}

func TestAddWorkdays(t *testing.T) {
	friday := date(2024, 1, 5, 10, 15)
	saturday := date(2024, 1, 6, 10, 15)
	tests := []struct {
		name string
		from time.Time
		n    int
		want time.Time
	}{
		{"friday +1", friday, 1, date(2024, 1, 8, 10, 15)},
		{"friday +5", friday, 5, date(2024, 1, 12, 10, 15)},
		{"friday +6", friday, 6, date(2024, 1, 15, 10, 15)},
		{"saturday +1", saturday, 1, date(2024, 1, 8, 10, 15)},
		{"monday -1", date(2024, 1, 8, 10, 15), -1, date(2024, 1, 5, 10, 15)},
		{"wednesday +2", date(2024, 1, 3, 10, 15), 2, date(2024, 1, 5, 10, 15)},
		{"zero keeps weekend", saturday, 0, saturday},
		{"month boundary", date(2024, 1, 31, 8, 0), 1, date(2024, 2, 1, 8, 0)},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			if got := AddWorkdays(tt.from, tt.n); !got.Equal(tt.want) {
				t.Fatalf("got %v, want %v", got, tt.want)
			}
		})
	}
}
