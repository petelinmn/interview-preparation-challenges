package errorsx

import (
	"errors"
	"fmt"
	"testing"
)

func TestFind(t *testing.T) {
	users := map[string]int{"ann": 30}
	if age, err := Find(users, "ann"); err != nil || age != 30 {
		t.Fatalf("Find(ann) = %d, %v", age, err)
	}
	age, err := Find(users, "bob")
	if age != 0 || err == nil {
		t.Fatalf("Find(bob) = %d, %v", age, err)
	}
	if err.Error() != `find "bob": not found` {
		t.Fatalf("message = %q", err.Error())
	}
	if !errors.Is(err, ErrNotFound) {
		t.Fatal("error must wrap ErrNotFound")
	}
}

func TestIsNotFound(t *testing.T) {
	wrapped := fmt.Errorf("layer 2: %w", fmt.Errorf("layer 1: %w", ErrNotFound))
	if !IsNotFound(ErrNotFound) || !IsNotFound(wrapped) {
		t.Fatal("must find ErrNotFound in chain")
	}
	if IsNotFound(nil) || IsNotFound(errors.New("not found")) { // другое значение с тем же текстом
		t.Fatal("false positive")
	}
	if IsNotFound(fmt.Errorf("lost: %v", ErrNotFound)) { // %v рвёт цепочку
		t.Fatal("verb v does not wrap the error")
	}
}

func TestValidate(t *testing.T) {
	good := User{Name: "Ann", Age: 30, Email: "a@b.c"}
	if err := Validate(good); err != nil {
		t.Fatalf("valid user: %v", err)
	}

	tests := []struct {
		name  string
		user  User
		field string
		msg   string
	}{
		{"no name", User{Age: 30, Email: "a@b.c"}, "name", "required"},
		{"negative age", User{Name: "A", Age: -1, Email: "a@b.c"}, "age", "out of range"},
		{"too old", User{Name: "A", Age: 151, Email: "a@b.c"}, "age", "out of range"},
		{"bad email", User{Name: "A", Age: 1, Email: "abc"}, "email", "invalid"},
		{"first problem wins", User{Age: -5, Email: "x"}, "name", "required"},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			var ve *ValidationError
			err := Validate(tt.user)
			if !errors.As(err, &ve) || ve.Field != tt.field || ve.Msg != tt.msg {
				t.Fatalf("err = %v, want field %q msg %q", err, tt.field, tt.msg)
			}
		})
	}
}

func TestValidateAll(t *testing.T) {
	if err := ValidateAll(User{Name: "Ann", Age: 30, Email: "a@b.c"}); err != nil {
		t.Fatalf("valid user: %v", err)
	}
	err := ValidateAll(User{Age: 200, Email: "bad"})
	if err == nil {
		t.Fatal("expected error")
	}
	if got, want := err.Error(), "name: required\nage: out of range\nemail: invalid"; got != want {
		t.Fatalf("message:\n%s\nwant:\n%s", got, want)
	}
	if field, ok := FieldOf(err); !ok || field != "name" {
		t.Fatalf("FieldOf(joined) = %q, %v", field, ok)
	}
}

func TestFieldOf(t *testing.T) {
	ve := &ValidationError{Field: "age", Msg: "x"}
	if f, ok := FieldOf(fmt.Errorf("while saving: %w", ve)); !ok || f != "age" {
		t.Fatalf("wrapped: %q, %v", f, ok)
	}
	if _, ok := FieldOf(ErrNotFound); ok {
		t.Fatal("ErrNotFound has no field")
	}
	if _, ok := FieldOf(nil); ok {
		t.Fatal("nil has no field")
	}
}
