use super::*;
use std::error::Error;

fn parse(s: &str) -> Result<Config, ConfigError> {
    s.parse()
}

#[test]
fn defaults() {
    let c = parse("example.com:8080").unwrap();
    assert_eq!(
        c,
        Config {
            host: "example.com".into(),
            port: Port(8080),
            timeout_secs: 30,
            retries: 3
        }
    );
}

#[test]
fn parameters() {
    let c = parse("h:1?timeout=5&retries=0").unwrap();
    assert_eq!((c.timeout_secs, c.retries), (5, 0));
    let c = parse("h:1?retries=9").unwrap();
    assert_eq!((c.timeout_secs, c.retries), (30, 9));
}

#[test]
fn host_and_port_errors() {
    assert_eq!(parse("localhost"), Err(ConfigError::MissingPort));
    assert_eq!(parse(":80"), Err(ConfigError::EmptyHost));
    assert_eq!(parse("h:0"), Err(ConfigError::PortRange(0)));
    assert_eq!(parse("h:65536"), Err(ConfigError::PortRange(65536)));
    assert!(matches!(parse("h:abc"), Err(ConfigError::BadNumber(_))));
    assert!(matches!(parse("h:"), Err(ConfigError::BadNumber(_))));
    assert!(parse("h:65535").is_ok());
}

#[test]
fn parameter_errors() {
    assert_eq!(
        parse("h:1?color=red"),
        Err(ConfigError::UnknownParam("color".into()))
    );
    assert_eq!(
        parse("h:1?retries=1&retries=2"),
        Err(ConfigError::DuplicateParam("retries".into()))
    );
    assert_eq!(
        parse("h:1?timeout"),
        Err(ConfigError::MalformedParam("timeout".into()))
    );
    assert!(matches!(
        parse("h:1?timeout=-5"),
        Err(ConfigError::BadNumber(_))
    ));
    assert!(matches!(
        parse("h:1?timeout="),
        Err(ConfigError::BadNumber(_))
    ));
}

#[test]
fn port_try_from() {
    assert_eq!(Port::try_from(443u32), Ok(Port(443)));
    assert_eq!(Port::try_from(70000u32), Err(ConfigError::PortRange(70000)));
    assert_eq!(Port(8080).to_string(), "8080");
}

#[test]
fn error_display_and_source() {
    assert_eq!(ConfigError::MissingPort.to_string(), "missing port");
    assert_eq!(
        ConfigError::PortRange(70000).to_string(),
        "port out of range: 70000"
    );
    assert_eq!(
        ConfigError::UnknownParam("x".into()).to_string(),
        "unknown parameter: x"
    );
    let err = parse("h:abc").unwrap_err();
    assert!(err.to_string().starts_with("bad number: "));
    assert!(err.source().is_some());
    assert!(ConfigError::EmptyHost.source().is_none());
}

#[test]
fn works_as_boxed_error() {
    fn run(s: &str) -> Result<u16, Box<dyn Error>> {
        let config: Config = s.parse()?;
        Ok(config.port.0)
    }
    assert_eq!(run("h:22").unwrap(), 22);
    assert!(run("h").unwrap_err().to_string().contains("missing port"));
}

#[test]
fn parse_all_reports_line_numbers() {
    let ok = parse_all("a:1\n\nb:2?retries=1\n").unwrap();
    assert_eq!(ok.len(), 2);
    assert_eq!(ok[1].retries, 1);
    assert_eq!(parse_all("a:1\n\nb\n"), Err((3, ConfigError::MissingPort)));
    assert_eq!(parse_all(""), Ok(vec![]));
}
