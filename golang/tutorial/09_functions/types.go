package funcs

// Server — настройки сервера, создаются через функциональные опции.
type Server struct {
	Host string
	Port int
	TLS  bool
}

// Option изменяет Server при создании.
type Option func(*Server)
