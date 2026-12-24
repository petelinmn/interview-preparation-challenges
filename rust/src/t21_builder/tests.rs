use super::*;
use std::time::Duration;

fn ok() -> RequestBuilder {
    RequestBuilder::new(Method::Get).url("https://example.com/x")
}

#[test]
fn defaults() {
    let r = ok().build().unwrap();
    assert_eq!(r.method, Method::Get);
    assert_eq!(r.url, "https://example.com/x");
    assert_eq!(r.timeout, Duration::from_secs(30));
    assert_eq!(r.retries, 0);
    assert_eq!(r.body, None);
    assert!(r.headers.is_empty());
}

#[test]
fn full_chain_accepts_str_and_string() {
    let r = RequestBuilder::new(Method::Post)
        .url(String::from("http://api.local/items"))
        .header("Content-Type", "application/json")
        .header(String::from("X-Trace"), String::from("  abc  "))
        .body("{\"a\":1}")
        .timeout(Duration::from_millis(500))
        .retries(3)
        .build()
        .unwrap();
    assert_eq!(r.header("content-type"), Some("application/json"));
    assert_eq!(r.header("X-TRACE"), Some("abc"));
    assert_eq!(r.body.as_deref(), Some(b"{\"a\":1}".as_slice()));
    assert_eq!(r.timeout, Duration::from_millis(500));
    assert_eq!(r.retries, 3);
    assert_eq!(r.header("missing"), None);
}

#[test]
fn header_names_are_stored_lowercase() {
    let r = ok().header("Accept-Language", "en").build().unwrap();
    assert_eq!(r.headers[0].0, "accept-language");
}

#[test]
fn content_length_is_added_but_not_overwritten() {
    let r = RequestBuilder::new(Method::Put)
        .url("https://x.io/a")
        .body(vec![1u8, 2, 3])
        .build()
        .unwrap();
    assert_eq!(r.header("Content-Length"), Some("3"));

    let r = RequestBuilder::new(Method::Put)
        .url("https://x.io/a")
        .header("Content-Length", "99")
        .body(vec![1u8, 2, 3])
        .build()
        .unwrap();
    assert_eq!(r.header("content-length"), Some("99"));
    assert_eq!(r.headers.len(), 1);

    assert_eq!(ok().build().unwrap().header("content-length"), None);
}

#[test]
fn url_validation() {
    assert_eq!(
        RequestBuilder::new(Method::Get).build(),
        Err(BuildError::MissingUrl)
    );
    for bad in ["ftp://x", "example.com", "http://", "https://", ""] {
        assert_eq!(
            RequestBuilder::new(Method::Get).url(bad).build(),
            Err(BuildError::InvalidUrl(bad.to_string())),
            "{bad:?}"
        );
    }
}

#[test]
fn header_validation() {
    assert_eq!(
        ok().header("  ", "v").build(),
        Err(BuildError::EmptyHeaderName)
    );
    assert_eq!(
        ok().header("Accept", "a").header("ACCEPT", "b").build(),
        Err(BuildError::DuplicateHeader("accept".into()))
    );
}

#[test]
fn body_rules_per_method() {
    for m in [Method::Get, Method::Delete] {
        assert_eq!(
            RequestBuilder::new(m)
                .url("http://x/y")
                .body("data")
                .build(),
            Err(BuildError::BodyNotAllowed(m))
        );
    }
    for m in [Method::Post, Method::Put] {
        assert!(
            RequestBuilder::new(m)
                .url("http://x/y")
                .body("data")
                .build()
                .is_ok()
        );
    }
}

#[test]
fn retries_limit() {
    assert!(ok().retries(5).build().is_ok());
    assert_eq!(ok().retries(6).build(), Err(BuildError::TooManyRetries(6)));
}

#[test]
fn errors_are_reported_in_the_documented_order() {
    // и URL, и заголовок, и тело, и retries неверны — побеждает URL
    let all_bad = RequestBuilder::new(Method::Get)
        .url("nope")
        .header("", "x")
        .body("b")
        .retries(9);
    assert_eq!(all_bad.build(), Err(BuildError::InvalidUrl("nope".into())));

    let rest_bad = ok().header("", "x").body("b").retries(9);
    assert_eq!(rest_bad.build(), Err(BuildError::EmptyHeaderName));

    let two_left = ok().body("b").retries(9);
    assert_eq!(
        two_left.build(),
        Err(BuildError::BodyNotAllowed(Method::Get))
    );
}
