//go:build solution

package funcs

// Разбор. Переменная n живёт, пока на неё ссылается замыкание; каждый вызов
// Counter создаёт новую n, поэтому счётчики независимы.
func Counter() func() int {
	n := 0
	return func() int {
		n++
		return n
	}
}

func Compose(fs ...func(int) int) func(int) int {
	return func(x int) int {
		for _, f := range fs {
			x = f(x)
		}
		return x
	}
}

func Sum(nums ...int) int {
	total := 0
	for _, n := range nums {
		total += n
	}
	return total
}

func WithHost(host string) Option {
	return func(s *Server) { s.Host = host }
}

func WithPort(port int) Option {
	return func(s *Server) { s.Port = port }
}

func WithTLS() Option {
	return func(s *Server) { s.TLS = true }
}

func NewServer(opts ...Option) *Server {
	s := &Server{Host: "localhost", Port: 8080}
	for _, opt := range opts {
		opt(s)
	}
	return s
}

func Memoize(f func(int) int) func(int) int {
	cache := make(map[int]int)
	return func(x int) int {
		if v, ok := cache[x]; ok {
			return v
		}
		v := f(x)
		cache[x] = v
		return v
	}
}

// Разбор. defer-функции выполняются после вычисления return-выражения, но
// до фактического выхода; именованный результат log они видят и меняют.
// Порядок обратный регистрации (стек): зарегистрированы a, b, c, выполнятся
// c, b, a.
func DeferredOrder() (log []string) {
	log = append(log, "start")
	defer func() { log = append(log, "a") }()
	defer func() { log = append(log, "b") }()
	defer func() { log = append(log, "c") }()
	log = append(log, "end")
	return log
}
