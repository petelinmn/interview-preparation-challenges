# Урок 17. Ввод-вывод: io, bufio, os

Время: ~45 минут. `go test -v -run Example ./tutorial/17_io`, затем [stub.go](stub.go).

## C# → Go

| C# | Go |
|---|---|
| `Stream` | интерфейсы `io.Reader` и `io.Writer` (по одному методу) |
| `StreamReader.ReadLine()` | `bufio.Scanner` (`for sc.Scan() { sc.Text() }`) или `bufio.Reader.ReadString('\n')` |
| `File.ReadAllText(path)` | `os.ReadFile(path)` возвращает `[]byte` |
| `File.WriteAllText` | `os.WriteFile(path, data, 0o644)` |
| `using var f = File.OpenRead(..)` | `f, err := os.Open(..); defer f.Close()` |
| `MemoryStream` | `bytes.Buffer`, `strings.Reader` |
| `Stream.CopyTo` | `io.Copy(dst, src)` |
| `Path.Combine` | `filepath.Join` |
| `Console.In/Out/Error` | `os.Stdin`, `os.Stdout`, `os.Stderr` |

## Главное

**Два интерфейса решают всё.** `io.Reader` (`Read(p []byte) (n int, err error)`) и `io.Writer` (`Write(p []byte) (n int, err error)`). Файл, сетевое соединение, HTTP-тело, `bytes.Buffer`, `strings.Reader`, gzip, шифрование — всё это Reader/Writer, и они компонуются друг с другом. Пиши функции, которые принимают `io.Reader`/`io.Writer`, а не имя файла: их легко тестировать (`strings.NewReader("...")`).

**Контракт `Read`:** может вернуть `n > 0` вместе с `err != nil`; конец данных — `io.EOF`, это не ошибка, а сигнал. Сначала обработай `n` байт, потом смотри на `err`. Поэтому читать «вручную» не нужно: используй `io.ReadAll`, `io.Copy`, `bufio`.

**`bufio`.** `Scanner` читает по строкам (или словам); по умолчанию строка не длиннее **64 КБ**, иначе `Scan` останавливается с `bufio.ErrTooLong`: увеличивай буфер `sc.Buffer(make([]byte, 0, 64*1024), 1<<20)`. После цикла всегда проверяй `sc.Err()`. `bufio.Writer` буферизует запись: **не забудь `Flush`**.

**Закрытие.** `defer f.Close()` сразу после проверки ошибки открытия. Для файлов, в которые пишешь, проверяй ошибку `Close`.

**Защита от больших входов.** `io.LimitReader(r, n)` читает не больше `n` байт: так ограничивают размер загрузки.

**Файлы и пути.** Права `0o644` (файл) и `0o755` (каталог) — восьмеричные литералы. `os.MkdirAll` создаёт вложенные каталоги. `os.ErrNotExist` проверяй через `errors.Is`.

**Для тестов:** `t.TempDir()`, `strings.NewReader`, `bytes.Buffer`, `testing/iotest` (читатели с ошибками и порциями по 1 байту).

## Упражнения

Пять функций в [stub.go](stub.go). Запуск: `go test ./tutorial/17_io`.
