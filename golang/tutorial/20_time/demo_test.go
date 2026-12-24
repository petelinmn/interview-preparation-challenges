package timelesson

import (
	"fmt"
	"time"
)

func Example_referenceDateLayout() {
	t := time.Date(2024, time.February, 9, 15, 4, 5, 0, time.UTC)
	fmt.Println(t.Format("2006-01-02"))
	fmt.Println(t.Format("02.01.2006 15:04"))
	fmt.Println(t.Format(time.RFC3339), t.Format(time.Kitchen))
	// Output:
	// 2024-02-09
	// 09.02.2024 15:04
	// 2024-02-09T15:04:05Z 3:04PM
}

func Example_durations() {
	d := 90*time.Minute + 30*time.Second
	fmt.Println(d, d.Hours(), d.Truncate(time.Hour), time.Duration(3)*time.Second)
	// Output: 1h30m30s 1.5083333333333333 1h0m0s 3s
}

func Example_addDateNormalizes() {
	jan31 := time.Date(2023, time.January, 31, 0, 0, 0, 0, time.UTC)
	fmt.Println(jan31.AddDate(0, 1, 0).Format(time.DateOnly)) // 31 января + 1 месяц
	fmt.Println(jan31.Add(24 * time.Hour).Format(time.DateOnly))
	// Output:
	// 2023-03-03
	// 2023-02-01
}

func Example_equalNotDoubleEquals() {
	utc := time.Date(2024, 1, 1, 12, 0, 0, 0, time.UTC)
	moscow := utc.In(time.FixedZone("MSK", 3*3600)) // тот же момент, другой пояс
	fmt.Println(utc == moscow, utc.Equal(moscow))
	fmt.Println(moscow.Format("15:04 MST"))
	// Output:
	// false true
	// 15:00 MSK
}

func Example_compareAndSub() {
	a := time.Date(2024, 1, 1, 0, 0, 0, 0, time.UTC)
	b := a.Add(36 * time.Hour)
	fmt.Println(a.Before(b), b.After(a), b.Sub(a), b.Weekday())
	// Output: true true 36h0m0s Tuesday
}

func Example_parseError() {
	_, err := time.Parse("2006-01-02", "2024-02-31")
	fmt.Println(err)
	// Output: parsing time "2024-02-31": day out of range
}

func Example_unix() {
	t := time.Unix(1_700_000_000, 0).UTC()
	fmt.Println(t.Format(time.RFC3339), t.Unix())
	// Output: 2023-11-14T22:13:20Z 1700000000
}
