//! Примеры к уроку 16. Запуск: `cargo test l16_parse_io::demo -- --nocapture`
use std::fmt;
use std::fs;
use std::io::{self, BufRead, BufReader, BufWriter, Cursor, Read, Write};
use std::str::FromStr;

#[derive(Debug, PartialEq)]
struct Point {
    x: i32,
    y: i32,
}

impl FromStr for Point {
    type Err = String;
    fn from_str(s: &str) -> Result<Self, String> {
        let (x, y) = s.split_once(',').ok_or("нет запятой")?;
        Ok(Point {
            x: x.trim().parse().map_err(|_| "x не число")?,
            y: y.trim().parse().map_err(|_| "y не число")?,
        })
    }
}

impl fmt::Display for Point {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        write!(f, "({}; {})", self.x, self.y)
    }
}

#[test]
fn demo_from_str_and_display() {
    let p: Point = "3, -4".parse().unwrap();
    assert_eq!(p, Point { x: 3, y: -4 });
    assert_eq!(p.to_string(), "(3; -4)");
    assert_eq!("3".parse::<Point>(), Err("нет запятой".to_string()));
    assert!("a,1".parse::<Point>().is_err());
}

#[test]
fn demo_format_specs() {
    assert_eq!(format!("{:5}|", 42), "   42|");
    assert_eq!(format!("{:<5}|", 42), "42   |");
    assert_eq!(format!("{:^5}|", 42), " 42  |");
    assert_eq!(format!("{:05}", 42), "00042");
    assert_eq!(format!("{:+}", 5), "+5");
    assert_eq!(format!("{:.2}", 3.14159), "3.14");
    assert_eq!(
        format!("{:x} {:X} {:b} {:#x}", 255, 255, 5, 255),
        "ff FF 101 0xff"
    );
    assert_eq!(format!("{:02x}{:02x}", 1, 171), "01ab");
    let w = 6;
    assert_eq!(format!("{:>w$}", "ab"), "    ab");
    assert_eq!(format!("{:?}", "q\"s"), "\"q\\\"s\""); // Debug экранирует
}

#[test]
fn demo_read_lines_from_memory() {
    let data = "first\nsecond\n\nfourth";
    let reader = Cursor::new(data); // вместо файла
    let lines: Vec<String> = reader.lines().collect::<io::Result<_>>().unwrap();
    assert_eq!(lines, ["first", "second", "", "fourth"]);

    let mut s = String::new();
    let mut slice: &[u8] = b"bytes"; // &[u8] тоже Read
    slice.read_to_string(&mut s).unwrap();
    assert_eq!(s, "bytes");
}

#[test]
fn demo_write_to_vec() {
    fn render(w: &mut impl Write, name: &str) -> io::Result<()> {
        writeln!(w, "hello, {name}")?;
        write!(w, "bye")
    }
    let mut buf: Vec<u8> = Vec::new();
    render(&mut buf, "ann").unwrap();
    assert_eq!(String::from_utf8(buf).unwrap(), "hello, ann\nbye");
}

#[test]
fn demo_files() {
    let path = std::env::temp_dir().join("interview_rust_l16_demo.txt");
    fs::write(&path, "a\nb\n").unwrap();
    assert_eq!(fs::read_to_string(&path).unwrap(), "a\nb\n");

    {
        let mut w = BufWriter::new(fs::OpenOptions::new().append(true).open(&path).unwrap());
        writeln!(w, "c").unwrap();
        w.flush().unwrap();
    } // файл закрыт при выходе из области
    let count = BufReader::new(fs::File::open(&path).unwrap())
        .lines()
        .count();
    assert_eq!(count, 3);

    let missing = fs::read_to_string(path.with_extension("nope"));
    assert_eq!(missing.unwrap_err().kind(), io::ErrorKind::NotFound);
    fs::remove_file(&path).unwrap();
}

#[test]
fn demo_custom_io_error() {
    let e = io::Error::new(io::ErrorKind::InvalidData, "плохой формат");
    assert_eq!(e.kind(), io::ErrorKind::InvalidData);
    assert_eq!(e.to_string(), "плохой формат");
}
