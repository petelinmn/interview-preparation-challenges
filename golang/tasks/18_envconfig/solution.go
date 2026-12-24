//go:build solution

package envconfig

import (
	"errors"
	"fmt"
	"net/url"
	"strconv"
	"strings"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 18. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Источники и приоритеты: обычно флаги > окружение > файл > умолчания.
//   - Нужна ли перезагрузка на лету? Тогда конфиг неизменяемый и подменяется
//     целиком через atomic.Pointer.
//
// Разбор.
//   - getenv передаётся параметром: тест не должен менять глобальное окружение
//     процесса (это ломало бы параллельные тесты).
//   - Собираем ВСЕ ошибки. Если упасть на первой, оператор исправит одну
//     переменную, перезапустит, получит следующую ошибку, и так пять раз.
//   - Ошибки не содержат значение URL: оно с паролем, а сообщения идут в логи.
//     Для остальных переменных значение показываем, это безопасно и помогает.
//   - Пустое значение равно «не задано»: так ведут себя многие оболочки и
//     оркестраторы, и пустая строка не должна превращаться в ошибку разбора.
//   - String() с маскировкой: чтобы случайный log.Printf("%v", cfg) не
//     утёк пароль. url.URL.Redacted заменяет пароль на xxxxx.
//
// Что обычно спрашивают дальше:
//   - Как сделать то же через теги структуры и reflect (env, envDefault)?
//   - Как хранить секреты: переменные окружения видны в /proc и в дампах.
// ============================================================================

func Load(getenv func(string) string) (Config, error) {
	var errs []error
	get := func(name string) string { return strings.TrimSpace(getenv(name)) }

	cfg := Config{Addr: "0.0.0.0", Port: 8080, Timeout: 5 * time.Second, Hosts: []string{}}

	if v := get("APP_ADDR"); v != "" {
		cfg.Addr = v
	}

	if v := get("APP_PORT"); v != "" {
		port, err := strconv.Atoi(v)
		if err != nil || port < 1 || port > 65535 {
			errs = append(errs, fmt.Errorf("APP_PORT: %q is not a port in 1..65535", v))
		} else {
			cfg.Port = port
		}
	}

	if v := get("APP_TIMEOUT"); v != "" {
		d, err := time.ParseDuration(v)
		if err != nil || d <= 0 {
			errs = append(errs, fmt.Errorf("APP_TIMEOUT: %q is not a positive duration", v))
		} else {
			cfg.Timeout = d
		}
	}

	if v := get("APP_DEBUG"); v != "" {
		b, err := strconv.ParseBool(v)
		if err != nil {
			errs = append(errs, fmt.Errorf("APP_DEBUG: %q is not a boolean", v))
		} else {
			cfg.Debug = b
		}
	}

	for _, host := range strings.Split(get("APP_HOSTS"), ",") {
		if host = strings.TrimSpace(host); host != "" {
			cfg.Hosts = append(cfg.Hosts, host)
		}
	}

	switch raw := get("APP_DATABASE_URL"); {
	case raw == "":
		errs = append(errs, errors.New("APP_DATABASE_URL: required"))
	default:
		u, err := url.Parse(raw)
		if err != nil || (u.Scheme != "postgres" && u.Scheme != "postgresql") || u.Host == "" {
			// Значение не показываем: в нём может быть пароль.
			errs = append(errs, errors.New("APP_DATABASE_URL: must be a postgres:// URL with a host"))
		} else {
			cfg.DatabaseURL = raw
		}
	}

	if len(errs) > 0 {
		return Config{}, errors.Join(errs...)
	}
	return cfg, nil
}

func (c Config) String() string {
	dsn := c.DatabaseURL
	if u, err := url.Parse(dsn); err == nil {
		dsn = u.Redacted()
	}
	return fmt.Sprintf("addr=%s port=%d timeout=%v debug=%t hosts=%v database=%s",
		c.Addr, c.Port, c.Timeout, c.Debug, c.Hosts, dsn)
}
