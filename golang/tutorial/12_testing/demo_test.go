package testingx

import (
	"os"
	"path/filepath"
	"testing"
)

// Хелпер: t.Helper() заставляет сообщение указывать на строку вызова.
func assertEqual(t *testing.T, got, want string) {
	t.Helper()
	if got != want {
		t.Errorf("got %q, want %q", got, want)
	}
}

func TestDemo_helperAndSubtests(t *testing.T) {
	for _, name := range []string{"a", "b"} {
		t.Run(name, func(t *testing.T) {
			t.Parallel() // подтесты выполняются параллельно
			assertEqual(t, name+name, name+name)
		})
	}
}

func TestDemo_tempDirAndCleanup(t *testing.T) {
	dir := t.TempDir() // удалится автоматически
	path := filepath.Join(dir, "note.txt")
	if err := os.WriteFile(path, []byte("hi"), 0o644); err != nil {
		t.Fatal(err) // Fatal: дальше проверять нечего
	}
	cleaned := false
	t.Cleanup(func() { cleaned = true })
	data, err := os.ReadFile(path)
	if err != nil || string(data) != "hi" {
		t.Fatalf("ReadFile = %q, %v", data, err)
	}
	_ = cleaned // Cleanup выполнится после завершения теста
}

func TestDemo_setenv(t *testing.T) {
	t.Setenv("LESSON_DEMO", "42") // восстановится после теста
	if os.Getenv("LESSON_DEMO") != "42" {
		t.Fatal("env not set")
	}
}
