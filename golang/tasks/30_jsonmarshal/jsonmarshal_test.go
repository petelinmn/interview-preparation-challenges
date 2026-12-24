package jsonmarshal

import (
	"encoding/json"
	"strings"
	"testing"
	"time"
)

func TestDurationMarshal(t *testing.T) {
	b, err := json.Marshal(Duration(90 * time.Minute))
	if err != nil || string(b) != `"1h30m0s"` {
		t.Fatalf("got %s, %v", b, err)
	}
}

func TestDurationUnmarshal(t *testing.T) {
	cases := map[string]Duration{
		`"1h30m"`: Duration(90 * time.Minute),
		`"250ms"`: Duration(250 * time.Millisecond),
		`2`:       Duration(2 * time.Second),
		`1.5`:     Duration(1500 * time.Millisecond),
		`null`:    0,
	}
	for in, want := range cases {
		var d Duration
		if err := json.Unmarshal([]byte(in), &d); err != nil || d != want {
			t.Errorf("%s: got %v, %v; want %v", in, time.Duration(d), err, time.Duration(want))
		}
	}
	for _, bad := range []string{`"abc"`, `true`, `[]`, `{}`} {
		var d Duration
		if err := json.Unmarshal([]byte(bad), &d); err == nil {
			t.Errorf("%s: expected error", bad)
		}
	}
}

func TestMoneyMarshal(t *testing.T) {
	cases := map[Money]string{
		1250: `"12.50"`, 0: `"0.00"`, 5: `"0.05"`, -5: `"-0.05"`, -1999: `"-19.99"`, 100: `"1.00"`,
	}
	for m, want := range cases {
		b, err := json.Marshal(m)
		if err != nil || string(b) != want {
			t.Errorf("%d: got %s, %v; want %s", int64(m), b, err, want)
		}
	}
}

func TestMoneyUnmarshal(t *testing.T) {
	cases := map[string]Money{
		`"12.5"`: 1250, `"12"`: 1200, `"-0.05"`: -5, `"0.07"`: 7, `12.5`: 1250, `3`: 300, `"12.50"`: 1250, `0.1`: 10,
	}
	for in, want := range cases {
		var m Money
		if err := json.Unmarshal([]byte(in), &m); err != nil || m != want {
			t.Errorf("%s: got %d, %v; want %d", in, int64(m), err, int64(want))
		}
	}
	for _, bad := range []string{`"12.345"`, `"abc"`, `""`, `"1e2"`, `"--1"`, `"."`, `true`, `"1.2.3"`} {
		var m Money
		if err := json.Unmarshal([]byte(bad), &m); err == nil {
			t.Errorf("%s: expected error, got %d", bad, int64(m))
		}
	}
}

func TestMoneyRoundTrip(t *testing.T) {
	for _, v := range []Money{0, 1, -1, 99, 100, -100, 123456789, -987654321} {
		b, _ := json.Marshal(v)
		var back Money
		if err := json.Unmarshal(b, &back); err != nil || back != v {
			t.Errorf("%d -> %s -> %d (%v)", int64(v), b, int64(back), err)
		}
	}
}

func TestStatus(t *testing.T) {
	for s, name := range map[Status]string{Pending: "pending", Active: "active", Closed: "closed"} {
		b, err := json.Marshal(s)
		if err != nil || string(b) != `"`+name+`"` {
			t.Errorf("marshal %d: %s, %v", s, b, err)
		}
		var back Status
		if err := json.Unmarshal(b, &back); err != nil || back != s {
			t.Errorf("unmarshal %s: %v, %v", b, back, err)
		}
	}
	var s Status
	err := json.Unmarshal([]byte(`"xyz"`), &s)
	if err == nil || !strings.Contains(err.Error(), `unknown status "xyz"`) {
		t.Fatalf("err = %v", err)
	}
	if _, err := json.Marshal(Status(7)); err == nil {
		t.Fatal("invalid status must not marshal")
	}
}

func TestStatusAsMapKey(t *testing.T) {
	b, err := json.Marshal(map[Status]int{Active: 2, Closed: 1})
	if err != nil || string(b) != `{"active":2,"closed":1}` {
		t.Fatalf("got %s, %v", b, err)
	}
	var back map[Status]int
	if err := json.Unmarshal(b, &back); err != nil || back[Active] != 2 || back[Closed] != 1 {
		t.Fatalf("got %v, %v", back, err)
	}
}

func TestEventRoundTrip(t *testing.T) {
	note := "hello"
	e := Event{ID: 7, At: time.Date(2024, 5, 1, 12, 0, 0, 0, time.UTC), Timeout: Duration(time.Minute), Price: 1999, State: Active, Note: &note}
	b, err := json.Marshal(e)
	if err != nil {
		t.Fatal(err)
	}
	want := `{"id":7,"at":"2024-05-01T12:00:00Z","timeout":"1m0s","price":"19.99","state":"active","note":"hello"}`
	if string(b) != want {
		t.Fatalf("got  %s\nwant %s", b, want)
	}
	back, err := UnmarshalEvent(b)
	if err != nil || back.ID != 7 || back.Price != 1999 || back.State != Active || back.Note == nil || *back.Note != "hello" || !back.At.Equal(e.At) {
		t.Fatalf("got %+v, %v", back, err)
	}
}

func TestEventOmitsNilNoteButKeepsZeroPrice(t *testing.T) {
	b, err := json.Marshal(Event{ID: 1})
	if err != nil {
		t.Fatal(err)
	}
	if strings.Contains(string(b), "note") || !strings.Contains(string(b), `"price":"0.00"`) {
		t.Fatalf("got %s", b)
	}
}

func TestUnmarshalEventStrict(t *testing.T) {
	bad := []string{
		`{"id":1,"extra":true}`,
		`{"id":1} garbage`,
		`{"id":1}{"id":2}`,
		`{"id":1,"state":"nope"}`,
		`{"id":1,"price":"1.234"}`,
	}
	for _, in := range bad {
		if _, err := UnmarshalEvent([]byte(in)); err == nil {
			t.Errorf("%s: expected error", in)
		}
	}
	if _, err := UnmarshalEvent([]byte(`{"id":1} `)); err != nil {
		t.Errorf("trailing whitespace is fine: %v", err)
	}
}
