# Урок 16. Разбор и ввод-вывод: `FromStr`, `Display`, `Read`/`Write`, файлы

Время: ~45 минут. Примеры: `cargo test l16_parse_io::demo -- --nocapture`, упражнения: [stub.rs](stub.rs), тип `Rgb` в [types.rs](types.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `int.Parse(s)`, `Color.Parse(s)` | `s.parse::<T>()` работает для любого `T: FromStr` |
| `ToString()` | `impl Display` → `to_string()` |
| `Stream`, `TextReader`, `TextWriter` | трейты `Read`, `BufRead`, `Write` из `std::io` |
| `File.ReadAllText(path)` | `std::fs::read_to_string(path)?` |
| `File.WriteAllText(path, text)` | `std::fs::write(path, text)?` |
| `using var r = new StreamReader(..)`; `ReadLine()` | `BufReader::new(File::open(p)?).lines()` — файл закроется при `Drop` |
| `MemoryStream`, `StringReader/Writer` | `Cursor<Vec<u8>>`, `&[u8]` (читает), `Vec<u8>` (пишет) |
| `Console.ReadLine()` | `std::io::stdin().read_line(&mut buf)?` |
| `IOException` | `std::io::Error` (+ `ErrorKind`), в сигнатурах `io::Result<T>` |
| `string.Format("{0:X2}")` | `format!("{:02X}", x)`; ещё `{:>8}`, `{:<8}`, `{:^8}`, `{:.2}`, `{:08.3}`, `{:#?}` |

## Главное

**Пиши функции над трейтами, а не над файлами.** `fn count(r: impl BufRead)` принимает файл, stdin, сеть и в тестах `Cursor`/`&[u8]`; `fn render(w: &mut impl Write)` пишет куда угодно, в тестах — в `Vec<u8>`. Это и есть способ тестировать ввод-вывод без файловой системы.

**Построчное чтение.** `reader.lines()` возвращает `io::Result<String>` на каждую строку: ошибку нужно обработать (`?` внутри цикла или `collect::<io::Result<Vec<_>>>()`).

**`FromStr`.** Реализуешь `fn from_str(s: &str) -> Result<Self, Self::Err>`, после чего `"..".parse::<Rgb>()` работает так же, как для чисел. `Display` работает в обратную сторону.

**Форматирование.** `{}` — Display, `{:?}` — Debug, `{:x}`/`{:X}`/`{:b}`/`{:o}` — числа в других системах, `{:05}` — нули слева, `{:+}` — знак. Ширина и точность могут быть аргументами: `{:>w$}`, `{:.*}`.

**Ошибки ввода-вывода** создаются так: `io::Error::new(io::ErrorKind::InvalidData, "сообщение")`. Тип `ErrorKind` позволяет различать `NotFound`, `PermissionDenied`, `UnexpectedEof` и т. д.

**Буферизация.** `File` не буферизован: оберни в `BufReader`/`BufWriter` для частых мелких операций. У `BufWriter` вызови `flush()` (или дай ему выйти из области, но тогда ошибки сброса теряются).

## Упражнения

В [stub.rs](stub.rs): `FromStr` и `Display` для `Rgb`, `parse_duration`, `count_lines_words`, `write_table`, `read_numbers`. Эталон: `cargo test --features solution l16_parse_io`.
