package jsonlesson

import (
	"encoding/json"
	"errors"
	"testing"
)

func TestEncodeUser(t *testing.T) {
	tests := []struct {
		name string
		in   User
		want string
	}{
		{"minimal", User{ID: 1, Name: "Ann"}, `{"id":1,"name":"Ann"}`},
		{"with email and tags", User{ID: 2, Name: "Bob", Email: "b@x.io", Tags: []string{"a", "b"}}, `{"id":2,"name":"Bob","email":"b@x.io","tags":["a","b"]}`},
		{"password hidden", User{ID: 3, Name: "C", Password: "secret"}, `{"id":3,"name":"C"}`},
		{"empty tags omitted", User{ID: 4, Name: "D", Tags: []string{}}, `{"id":4,"name":"D"}`},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			got, err := EncodeUser(tt.in)
			if err != nil || got != tt.want {
				t.Fatalf("got %s, %v; want %s", got, err, tt.want)
			}
		})
	}
}

func TestDecodeUser(t *testing.T) {
	u, err := DecodeUser(` {"id": 7, "name": "Ann", "tags": ["x"], "password": ""} `)
	if err == nil {
		// поле "password" в JSON отсутствует в API (json:"-"): это неизвестное поле
		t.Fatalf("password must be rejected as unknown field, got %+v", u)
	}

	u, err = DecodeUser(`{"id": 7, "name": "Ann", "email": "a@b.c", "tags": ["x", "y"]}`)
	if err != nil || u.ID != 7 || u.Name != "Ann" || u.Email != "a@b.c" || len(u.Tags) != 2 {
		t.Fatalf("got %+v, %v", u, err)
	}

	if _, err := DecodeUser(`{"id": 1, "nmae": "typo"}`); err == nil {
		t.Fatal("unknown field must be an error")
	}

	_, err = DecodeUser(`{"id": "1", "name": "A"}`)
	var typeErr *json.UnmarshalTypeError
	if !errors.As(err, &typeErr) || typeErr.Field != "id" {
		t.Fatalf("type mismatch: err = %v", err)
	}

	if _, err := DecodeUser(`{"id": 1, "name": "A"} {"id": 2}`); !errors.Is(err, ErrTrailingData) {
		t.Fatalf("trailing value: err = %v", err)
	}
	if _, err := DecodeUser(`{"id": 1, "name": "A"} garbage`); !errors.Is(err, ErrTrailingData) {
		t.Fatalf("trailing garbage: err = %v", err)
	}
	if _, err := DecodeUser(`{"id": 1,`); err == nil {
		t.Fatal("truncated JSON must be an error")
	}
	if _, err := DecodeUser(``); err == nil {
		t.Fatal("empty input must be an error")
	}
}

func TestNumberField(t *testing.T) {
	if f, ok := NumberField(`{"a": 1.5, "b": "x", "n": null}`, "a"); !ok || f != 1.5 {
		t.Fatalf("a = %v, %v", f, ok)
	}
	for _, tt := range []struct{ s, key string }{
		{`{"a": 1.5, "b": "x"}`, "b"}, // строка, не число
		{`{"a": 1.5}`, "missing"},     // нет ключа
		{`{"a": null}`, "a"},          // null
		{`not json`, "a"},             // битый JSON
		{`[1,2,3]`, "a"},              // не объект
		{`{"a": {"nested": 1}}`, "a"}, // вложенный объект
	} {
		if f, ok := NumberField(tt.s, tt.key); ok || f != 0 {
			t.Errorf("NumberField(%s, %q) = %v, %v; want 0, false", tt.s, tt.key, f, ok)
		}
	}
}

func TestCentsMarshal(t *testing.T) {
	for c, want := range map[Cents]string{1234: "12.34", 5: "0.05", -5: "-0.05", 200: "2.00", 0: "0.00", -1234: "-12.34"} {
		got, err := json.Marshal(c)
		if err != nil || string(got) != want {
			t.Errorf("Marshal(%d) = %s, %v; want %s", int(c), got, err, want)
		}
	}
	got, err := json.Marshal(Order{ID: 7, Total: 1234})
	if err != nil || string(got) != `{"id":7,"total":12.34}` {
		t.Fatalf("Order = %s, %v", got, err)
	}
}

func TestCentsUnmarshal(t *testing.T) {
	for in, want := range map[string]Cents{"12.34": 1234, "12": 1200, "-0.05": -5, "0.1": 10, "19.99": 1999, "1e2": 10000} {
		var c Cents
		if err := json.Unmarshal([]byte(in), &c); err != nil || c != want {
			t.Errorf("Unmarshal(%s) = %d, %v; want %d", in, int(c), err, int(want))
		}
	}
	var o Order
	if err := json.Unmarshal([]byte(`{"id": 3, "total": 0.99}`), &o); err != nil || o.Total != 99 || o.ID != 3 {
		t.Fatalf("Order = %+v, %v", o, err)
	}
	for _, bad := range []string{`"12.34"`, `true`, `[1]`, `{}`} {
		var c Cents
		if err := json.Unmarshal([]byte(bad), &c); err == nil {
			t.Errorf("Unmarshal(%s) must fail", bad)
		}
	}
	c := Cents(77)
	if err := json.Unmarshal([]byte("null"), &c); err != nil || c != 77 {
		t.Fatalf("null must be no-op: %d, %v", int(c), err)
	}
}
