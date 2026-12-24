package envconfig

import "time"

// Config — настройки сервиса из переменных окружения.
type Config struct {
	Addr        string
	Port        int
	Timeout     time.Duration
	Debug       bool
	Hosts       []string
	DatabaseURL string
}
