//go:build !solution

package funcs

// ============================================================================
// Урок 9: функции и замыкания. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/09_functions
//           go test -tags solution ./tutorial/09_functions   (против решения)
//
// ============================================================================

// Counter возвращает функцию-счётчик: первый вызов даёт 1, второй 2 и т. д.
// Каждый вызов Counter создаёт независимый счётчик.
func Counter() func() int {
	panic("not implemented")
}

// Compose возвращает функцию, применяющую fs слева направо:
// Compose(f, g)(x) == g(f(x)). Без аргументов — тождественная функция.
func Compose(fs ...func(int) int) func(int) int {
	panic("not implemented")
}

// Sum складывает числа. Sum() == 0. Вызов Sum(nums...) распаковывает срез.
func Sum(nums ...int) int {
	panic("not implemented")
}

// WithHost, WithPort и WithTLS — опции для NewServer.
// WithTLS включает TLS.
func WithHost(host string) Option {
	panic("not implemented")
}

func WithPort(port int) Option {
	panic("not implemented")
}

func WithTLS() Option {
	panic("not implemented")
}

// NewServer создаёт сервер со значениями по умолчанию (Host "localhost",
// Port 8080, TLS выключен) и применяет опции по порядку (поздние
// перекрывают ранние).
func NewServer(opts ...Option) *Server {
	panic("not implemented")
}

// Memoize оборачивает f так, что для каждого аргумента f вызывается не более
// одного раза, повторные вызовы берут результат из кэша.
// (Потокобезопасность не требуется.)
func Memoize(f func(int) int) func(int) int {
	panic("not implemented")
}

// DeferredOrder показывает порядок выполнения defer. Реализуй так, чтобы
// функция возвращала ["start", "end", "c", "b", "a"]:
//   - в начале добавь "start";
//   - зарегистрируй три defer, которые добавляют "a", "b", "c"
//     (именно в таком порядке регистрации);
//   - перед return добавь "end".
//
// Подсказка: результат должен быть именованным (log []string), иначе
// отложенные функции не смогут его изменить после return.
func DeferredOrder() (log []string) {
	panic("not implemented")
}
