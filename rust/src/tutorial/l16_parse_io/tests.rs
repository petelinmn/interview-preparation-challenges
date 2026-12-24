use super::*;
use std::io::Cursor;

#[test]
fn rgb_parse_ok() {
    assert_eq!(
        "#ff8000".parse::<Rgb>(),
        Ok(Rgb {
            r: 255,
            g: 128,
            b: 0
        })
    );
    assert_eq!(
        "#FFFFFF".parse::<Rgb>(),
        Ok(Rgb {
            r: 255,
            g: 255,
            b: 255
        })
    );
    assert_eq!("#000000".parse::<Rgb>(), Ok(Rgb { r: 0, g: 0, b: 0 }));
    assert_eq!(
        "#0a0B0c".parse::<Rgb>(),
        Ok(Rgb {
            r: 10,
            g: 11,
            b: 12
        })
    );
}

#[test]
fn rgb_parse_errors() {
    for bad in [
        "", "ff8000", "#ff80", "#ff80001", "#gg0000", "#ff 000", "#+f0000",
    ] {
        assert!(bad.parse::<Rgb>().is_err(), "{bad:?} должна быть ошибкой");
    }
}

#[test]
fn rgb_parse_non_ascii_does_not_panic() {
    assert!("#ффф".parse::<Rgb>().is_err());
    assert!("#éééé".parse::<Rgb>().is_err());
}

#[test]
fn rgb_display_roundtrip() {
    let c = Rgb {
        r: 1,
        g: 171,
        b: 255,
    };
    assert_eq!(c.to_string(), "#01abff");
    assert_eq!(c.to_string().parse::<Rgb>(), Ok(c));
}

#[test]
fn duration_ok() {
    assert_eq!(parse_duration("1h30m15s"), Ok(5415));
    assert_eq!(parse_duration("90s"), Ok(90));
    assert_eq!(parse_duration("2m1h"), Ok(3720));
    assert_eq!(parse_duration("1s1s"), Ok(2));
    assert_eq!(parse_duration("0s"), Ok(0));
}

#[test]
fn duration_errors() {
    for bad in ["", "15", "h", "1x", "1h2", "m5", "1 h", "-1s"] {
        assert!(parse_duration(bad).is_err(), "{bad:?} должна быть ошибкой");
    }
}

#[test]
fn count_lines_words_cases() {
    assert_eq!(count_lines_words(Cursor::new("a b\nc\n")).unwrap(), (2, 3));
    assert_eq!(count_lines_words(Cursor::new("one two")).unwrap(), (1, 2)); // без '\n' в конце
    assert_eq!(count_lines_words(Cursor::new("")).unwrap(), (0, 0));
    assert_eq!(count_lines_words(Cursor::new("\n\n")).unwrap(), (2, 0));
    assert_eq!(count_lines_words("x  y\t z\n".as_bytes()).unwrap(), (1, 3));
}

#[test]
fn write_table_cases() {
    let mut buf = Vec::new();
    write_table(&mut buf, &[("a".to_string(), 1), ("b".to_string(), -2)]).unwrap();
    assert_eq!(String::from_utf8(buf).unwrap(), "a\t1\nb\t-2\n");
    let mut empty = Vec::new();
    write_table(&mut empty, &[]).unwrap();
    assert!(empty.is_empty());
}

#[test]
fn read_numbers_cases() {
    let data = "1\n\n# comment\n  -5 \n 7\n";
    assert_eq!(read_numbers(Cursor::new(data)).unwrap(), [1, -5, 7]);
    assert!(read_numbers(Cursor::new("")).unwrap().is_empty());
}

#[test]
fn read_numbers_bad_line_is_invalid_data() {
    let err = read_numbers(Cursor::new("1\nabc\n3")).unwrap_err();
    assert_eq!(err.kind(), std::io::ErrorKind::InvalidData);
}
