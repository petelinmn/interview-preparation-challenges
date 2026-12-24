package envconfig

import (
	"reflect"
	"strings"
	"testing"
	"time"
)

func env(m map[string]string) func(string) string {
	return func(k string) string { return m[k] }
}

const goodDSN = "postgres://app:s3cret@db.internal:5432/shop"

func TestLoad_Defaults(t *testing.T) {
	cfg, err := Load(env(map[string]string{"APP_DATABASE_URL": goodDSN}))
	if err != nil {
		t.Fatal(err)
	}
	want := Config{
		Addr: "0.0.0.0", Port: 8080, Timeout: 5 * time.Second,
		Debug: false, Hosts: []string{}, DatabaseURL: goodDSN,
	}
	if !reflect.DeepEqual(cfg, want) {
		t.Fatalf("got %+v\nwant %+v", cfg, want)
	}
	if cfg.Hosts == nil {
		t.Fatal("Hosts must be an empty non-nil slice by default")
	}
}

func TestLoad_AllValues(t *testing.T) {
	cfg, err := Load(env(map[string]string{
		"APP_ADDR":         "127.0.0.1",
		"APP_PORT":         "9090",
		"APP_TIMEOUT":      "250ms",
		"APP_DEBUG":        "true",
		"APP_HOSTS":        "a.example.com, b.example.com ,, c.example.com",
		"APP_DATABASE_URL": "postgresql://u@h/db",
	}))
	if err != nil {
		t.Fatal(err)
	}
	if cfg.Addr != "127.0.0.1" || cfg.Port != 9090 || cfg.Timeout != 250*time.Millisecond || !cfg.Debug {
		t.Fatalf("got %+v", cfg)
	}
	if !reflect.DeepEqual(cfg.Hosts, []string{"a.example.com", "b.example.com", "c.example.com"}) {
		t.Fatalf("hosts = %q", cfg.Hosts)
	}
}

func TestLoad_BlankMeansUnset(t *testing.T) {
	cfg, err := Load(env(map[string]string{
		"APP_ADDR": "   ", "APP_PORT": "", "APP_TIMEOUT": " ", "APP_DEBUG": "\t",
		"APP_DATABASE_URL": "  " + goodDSN + "  ",
	}))
	if err != nil {
		t.Fatal(err)
	}
	if cfg.Port != 8080 || cfg.Addr != "0.0.0.0" || cfg.DatabaseURL != goodDSN {
		t.Fatalf("got %+v", cfg)
	}
}

func TestLoad_RequiredDatabaseURL(t *testing.T) {
	_, err := Load(env(nil))
	if err == nil || !strings.Contains(err.Error(), "APP_DATABASE_URL") {
		t.Fatalf("err = %v", err)
	}
}

func TestLoad_InvalidValues(t *testing.T) {
	cases := []struct{ name, key, value string }{
		{"port text", "APP_PORT", "http"},
		{"port zero", "APP_PORT", "0"},
		{"port too big", "APP_PORT", "70000"},
		{"timeout garbage", "APP_TIMEOUT", "soon"},
		{"timeout zero", "APP_TIMEOUT", "0s"},
		{"timeout negative", "APP_TIMEOUT", "-1s"},
		{"timeout no unit", "APP_TIMEOUT", "5"},
		{"debug garbage", "APP_DEBUG", "maybe"},
		{"db scheme", "APP_DATABASE_URL", "mysql://u@h/db"},
		{"db no host", "APP_DATABASE_URL", "postgres:///db"},
		{"db not a url", "APP_DATABASE_URL", "::::"},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			vars := map[string]string{"APP_DATABASE_URL": goodDSN}
			vars[tc.key] = tc.value

			cfg, err := Load(env(vars))

			if err == nil || !strings.Contains(err.Error(), tc.key) {
				t.Fatalf("err = %v, want an error naming %s", err, tc.key)
			}
			if !reflect.DeepEqual(cfg, Config{}) {
				t.Fatalf("a failed Load must return the zero Config, got %+v", cfg)
			}
		})
	}
}

func TestLoad_ReportsAllProblemsAtOnce(t *testing.T) {
	_, err := Load(env(map[string]string{
		"APP_PORT": "x", "APP_TIMEOUT": "never", "APP_DEBUG": "perhaps",
	}))
	if err == nil {
		t.Fatal("expected errors")
	}
	for _, name := range []string{"APP_PORT", "APP_TIMEOUT", "APP_DEBUG", "APP_DATABASE_URL"} {
		if !strings.Contains(err.Error(), name) {
			t.Errorf("the error must mention %s: %v", name, err)
		}
	}
}

func TestLoad_SecretsNeverAppearInErrors(t *testing.T) {
	_, err := Load(env(map[string]string{
		"APP_DATABASE_URL": "mysql://admin:hunter2@db:3306/x",
	}))
	if err == nil {
		t.Fatal("expected an error")
	}
	if strings.Contains(err.Error(), "hunter2") || strings.Contains(err.Error(), "mysql://admin") {
		t.Fatalf("the error leaks the connection string: %v", err)
	}
}

func TestConfigString_MasksPassword(t *testing.T) {
	cfg, err := Load(env(map[string]string{"APP_DATABASE_URL": goodDSN, "APP_PORT": "9000"}))
	if err != nil {
		t.Fatal(err)
	}

	s := cfg.String()

	if strings.Contains(s, "s3cret") {
		t.Fatalf("password leaked: %s", s)
	}
	if !strings.Contains(s, "xxxxx") || !strings.Contains(s, "db.internal") || !strings.Contains(s, "9000") {
		t.Fatalf("unexpected output: %s", s)
	}
}
