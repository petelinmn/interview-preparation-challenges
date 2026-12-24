//go:build !solution

package iolesson

import (
	"errors"
	"io"
)

// ============================================================================
// Урок 17: ввод-вывод. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/17_io
//           go test -tags solution ./tutorial/17_io   (против решения)
//
// ============================================================================

// ErrTooLarge возвращает ReadAllLimited, если данных больше лимита.
var ErrTooLarge = errors.New("input too large")

// CountLines считает строки в r. Последняя строка без завершающего '\n'
// тоже считается; пустой ввод даёт 0. Строки длиннее 64 КБ (лимит
// Scanner по умолчанию) должны обрабатываться. Ошибки чтения возвращаются.
//
// Подсказка: bufio.Scanner, sc.Buffer(...) для длинных строк, sc.Err().
func CountLines(r io.Reader) (int, error) {
	panic("not implemented")
}

// UpperCopy копирует r в w, переводя буквы в верхний регистр
// (с поддержкой Unicode). Данные должны обрабатываться потоком, без
// чтения всего ввода в память.
//
// Подсказка: bufio.NewReader(r).ReadRune(), unicode.ToUpper, bufio.Writer
// с WriteRune и обязательным Flush.
func UpperCopy(w io.Writer, r io.Reader) error {
	panic("not implemented")
}

// ParseEnv разбирает файл в формате .env: строки "KEY=VALUE". Пустые
// строки и строки, начинающиеся с '#' (после пробелов), пропускаются.
// Пробелы по краям ключа и значения отбрасываются; значение может
// содержать '='. Строка без '=' — ошибка с текстом "line N: missing '='"
// (N с единицы, считая и пропущенные строки). Повтор ключа перезаписывает
// предыдущее значение.
func ParseEnv(r io.Reader) (map[string]string, error) {
	panic("not implemented")
}

// SaveAndLoad записывает data в файл path (создавая недостающие каталоги
// пути, права 0o755 для каталогов и 0o644 для файла), затем читает файл
// обратно и возвращает прочитанное.
//
// Подсказка: os.MkdirAll(filepath.Dir(path), ...), os.WriteFile, os.ReadFile.
func SaveAndLoad(path string, data []byte) ([]byte, error) {
	panic("not implemented")
}

// ReadAllLimited читает r целиком, но не больше limit байт. Если данных
// больше limit, возвращает nil и ErrTooLarge. Ровно limit байт допустимо.
//
// Подсказка: io.LimitReader(r, limit+1) и проверка длины.
func ReadAllLimited(r io.Reader, limit int64) ([]byte, error) {
	panic("not implemented")
}
