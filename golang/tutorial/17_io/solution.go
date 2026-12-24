//go:build solution

package iolesson

import (
	"bufio"
	"errors"
	"fmt"
	"io"
	"os"
	"path/filepath"
	"strings"
	"unicode"
)

var ErrTooLarge = errors.New("input too large")

// Разбор. Scanner по умолчанию отвергает строки длиннее 64 КБ, поэтому
// увеличиваем максимум до 16 МБ. Проверка sc.Err() после цикла обязательна:
// Scan() возвращает false и при конце данных, и при ошибке.
func CountLines(r io.Reader) (int, error) {
	sc := bufio.NewScanner(r)
	sc.Buffer(make([]byte, 0, 64*1024), 16<<20)
	n := 0
	for sc.Scan() {
		n++
	}
	return n, sc.Err()
}

// Разбор. Читаем по руне, пишем через bufio.Writer. Flush в конце
// обязателен, иначе остаток буфера не дойдёт до w.
func UpperCopy(w io.Writer, r io.Reader) error {
	in := bufio.NewReader(r)
	out := bufio.NewWriter(w)
	for {
		ch, _, err := in.ReadRune()
		if err == io.EOF {
			break
		}
		if err != nil {
			return err
		}
		if _, err := out.WriteRune(unicode.ToUpper(ch)); err != nil {
			return err
		}
	}
	return out.Flush()
}

func ParseEnv(r io.Reader) (map[string]string, error) {
	env := make(map[string]string)
	sc := bufio.NewScanner(r)
	sc.Buffer(make([]byte, 0, 64*1024), 16<<20)
	lineNo := 0
	for sc.Scan() {
		lineNo++
		line := strings.TrimSpace(sc.Text())
		if line == "" || strings.HasPrefix(line, "#") {
			continue
		}
		key, val, ok := strings.Cut(line, "=")
		if !ok {
			return nil, fmt.Errorf("line %d: missing '='", lineNo)
		}
		env[strings.TrimSpace(key)] = strings.TrimSpace(val)
	}
	if err := sc.Err(); err != nil {
		return nil, err
	}
	return env, nil
}

func SaveAndLoad(path string, data []byte) ([]byte, error) {
	if err := os.MkdirAll(filepath.Dir(path), 0o755); err != nil {
		return nil, err
	}
	if err := os.WriteFile(path, data, 0o644); err != nil {
		return nil, err
	}
	return os.ReadFile(path)
}

// Разбор. Читаем на один байт больше лимита: если он нашёлся, данных
// больше допустимого. Так мы никогда не держим в памяти больше limit+1 байт.
func ReadAllLimited(r io.Reader, limit int64) ([]byte, error) {
	data, err := io.ReadAll(io.LimitReader(r, limit+1))
	if err != nil {
		return nil, err
	}
	if int64(len(data)) > limit {
		return nil, ErrTooLarge
	}
	return data, nil
}
