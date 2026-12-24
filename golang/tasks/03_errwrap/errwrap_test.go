package errwrap

import (
	"context"
	"errors"
	"fmt"
	"strings"
	"testing"
)

type fakeRepo struct {
	user  User
	err   error
	calls int
}

func (r *fakeRepo) Get(ctx context.Context, id int) (User, error) {
	r.calls++
	return r.user, r.err
}

type tempErr struct{ temp bool }

func (e tempErr) Error() string   { return "temp" }
func (e tempErr) Temporary() bool { return e.temp }

func TestGetUser_Success(t *testing.T) {
	repo := &fakeRepo{user: User{ID: 7, Name: "Ann", Email: "a@x.io"}}

	got, err := GetUser(context.Background(), repo, 7)

	if err != nil || got.Name != "Ann" {
		t.Fatalf("got %+v, %v", got, err)
	}
}

func TestGetUser_InvalidID_DoesNotCallRepo(t *testing.T) {
	repo := &fakeRepo{}

	for _, id := range []int{0, -5} {
		_, err := GetUser(context.Background(), repo, id)
		var v *ValidationError
		if !errors.As(err, &v) || v.Field != "id" {
			t.Fatalf("id=%d: want ValidationError{id}, got %v", id, err)
		}
	}
	if repo.calls != 0 {
		t.Fatalf("repo called %d times", repo.calls)
	}
}

func TestGetUser_NotFound_IsAndMessage(t *testing.T) {
	// Хранилище вернуло уже обёрнутую ошибку: не == ErrNotFound.
	repo := &fakeRepo{err: fmt.Errorf("sql: no rows: %w", ErrNotFound)}

	_, err := GetUser(context.Background(), repo, 42)

	if !errors.Is(err, ErrNotFound) {
		t.Fatalf("errors.Is(ErrNotFound) = false for %v", err)
	}
	if err == ErrNotFound {
		t.Fatal("error must be wrapped with context, not the bare sentinel")
	}
	if !strings.Contains(err.Error(), "42") {
		t.Fatalf("message %q has no id", err)
	}
}

func TestGetUser_OtherErrors_KeepOriginalChain(t *testing.T) {
	boom := errors.New("connection reset")
	repo := &fakeRepo{err: boom}

	_, err := GetUser(context.Background(), repo, 5)

	if !errors.Is(err, boom) {
		t.Fatalf("original error lost: %v", err)
	}
	if errors.Is(err, ErrNotFound) {
		t.Fatal("must not look like NotFound")
	}
	if !strings.Contains(err.Error(), "5") {
		t.Fatalf("message %q has no id", err)
	}
}

func TestGetUser_ContextErrorsSurvive(t *testing.T) {
	for _, base := range []error{context.Canceled, context.DeadlineExceeded} {
		repo := &fakeRepo{err: fmt.Errorf("query: %w", base)}
		_, err := GetUser(context.Background(), repo, 1)
		if !errors.Is(err, base) {
			t.Fatalf("lost %v in %v", base, err)
		}
	}
}

func TestGetUser_EmptyEmail_IsValidationError(t *testing.T) {
	repo := &fakeRepo{user: User{ID: 9, Name: "NoMail"}}

	_, err := GetUser(context.Background(), repo, 9)

	var v *ValidationError
	if !errors.As(err, &v) || v.Field != "email" {
		t.Fatalf("want ValidationError{email}, got %v", err)
	}
	if !strings.Contains(err.Error(), "9") {
		t.Fatalf("message %q has no id", err)
	}
}

func TestIsRetryable(t *testing.T) {
	cases := []struct {
		name string
		err  error
		want bool
	}{
		{"nil", nil, false},
		{"not found", ErrNotFound, false},
		{"wrapped not found", fmt.Errorf("x: %w", ErrNotFound), false},
		{"validation", &ValidationError{Field: "f"}, false},
		{"wrapped validation", fmt.Errorf("x: %w", &ValidationError{Field: "f"}), false},
		{"deadline", context.DeadlineExceeded, true},
		{"wrapped deadline", fmt.Errorf("x: %w", context.DeadlineExceeded), true},
		{"canceled", context.Canceled, false},
		{"temporary", tempErr{temp: true}, true},
		{"wrapped temporary", fmt.Errorf("x: %w", tempErr{temp: true}), true},
		{"not temporary", tempErr{temp: false}, false},
		{"plain", errors.New("boom"), false},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			if got := IsRetryable(tc.err); got != tc.want {
				t.Fatalf("IsRetryable(%v) = %v, want %v", tc.err, got, tc.want)
			}
		})
	}
}
