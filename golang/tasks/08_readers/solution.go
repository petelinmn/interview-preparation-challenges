//go:build solution

package readers

import (
	"bufio"
	"errors"
	"io"
	"strings"
)

// ============================================================================
// РЕШЕНИЕ задачи 8. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Максимальная длина строки? Неограниченная строка — риск памяти:
//     в продакшене ставят верхний предел и возвращают ошибку.
//   - Нужна ли отмена? Reader не знает о context; отмену делают закрытием
//     источника или обёрткой, проверяющей ctx.Err() перед каждым Read.
//
// Разбор.
//   - Read может вернуть n > 0 вместе с ошибкой: сначала обрабатывают n байт,
//     потом ошибку. Поэтому UpperReader преобразует p[:n] и отдаёт (n, err)
//     без изменений.
//   - Преобразование ASCII по байтам не портит UTF-8: байты многобайтовых
//     символов все >= 0x80 и в диапазон a-z не попадают.
//   - CountingWriter учитывает n нижнего writer'а, а не len(p): при
//     частичной записи иначе счётчик соврал бы.
//   - bufio.Scanner по умолчанию отказывается от строк длиннее 64 КБ
//     (ErrTooLong). bufio.Reader.ReadString растёт сколько нужно. Для
//     последней строки без \n ReadString возвращает данные и io.EOF вместе.
//   - Пустая строка в конце ("a\n") не порождает лишний вызов: после "\n"
//     следующее чтение сразу даёт EOF без данных.
//
// Что обычно спрашивают дальше:
//   - io.Copy, io.TeeReader, io.MultiReader, io.Pipe: когда что.
//   - Как реализовать сжатие «на лету» (gzip.Writer поверх http.ResponseWriter)?
// ============================================================================

type upperReader struct{ r io.Reader }

func NewUpperReader(r io.Reader) io.Reader { return &upperReader{r: r} }

func (u *upperReader) Read(p []byte) (int, error) {
	n, err := u.r.Read(p)
	for i := 0; i < n; i++ {
		if p[i] >= 'a' && p[i] <= 'z' {
			p[i] -= 'a' - 'A'
		}
	}
	return n, err
}

// CountingWriter считает байты, принятые нижним writer'ом.
type CountingWriter struct {
	w io.Writer
	n int64
}

func NewCountingWriter(w io.Writer) *CountingWriter { return &CountingWriter{w: w} }

func (c *CountingWriter) Write(p []byte) (int, error) {
	n, err := c.w.Write(p)
	c.n += int64(n)
	return n, err
}

func (c *CountingWriter) Count() int64 { return c.n }

func ReadLines(r io.Reader, fn func(line string) error) error {
	br := bufio.NewReader(r)
	for {
		line, err := br.ReadString('\n')
		if len(line) > 0 {
			line = strings.TrimSuffix(line, "\n")
			line = strings.TrimSuffix(line, "\r")
			if ferr := fn(line); ferr != nil {
				return ferr
			}
		}
		if err != nil {
			if errors.Is(err, io.EOF) {
				return nil
			}
			return err
		}
	}
}
