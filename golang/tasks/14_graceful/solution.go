//go:build solution

package graceful

import (
	"context"
	"errors"
	"fmt"
	"net"
	"net/http"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 14. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Порядок в Kubernetes: сначала сервис перестаёт считаться готовым
//     (readiness), затем приходит SIGTERM, затем идёт Shutdown. Таймаут
//     Shutdown должен быть короче terminationGracePeriodSeconds, иначе
//     процесс убьют SIGKILL посреди остановки.
//   - Долгие соединения (websocket, SSE) Shutdown не закрывает сам: для них
//     нужен srv.RegisterOnShutdown и собственное закрытие.
//
// Разбор.
//   - Serve блокирует, поэтому идёт в горутине, а главная ждёт одно из двух
//     событий: Serve упал или ctx отменён. Тип события определяет, что
//     делать дальше.
//   - Shutdown: закрывает слушающие сокеты (новые подключения отвергаются),
//     затем ждёт, пока активные соединения станут простаивающими. Close обрывает
//     всё немедленно.
//   - Контекст для Shutdown — новый, с таймаутом: исходный ctx к этому моменту
//     уже отменён, и Shutdown с ним вернулся бы мгновенно, ничего не дождавшись.
//   - ErrServerClosed возвращает Serve после Shutdown или Close — это
//     нормальное завершение, а не сбой. Его нужно отфильтровать.
//   - Дожидаемся горутины Serve (чтением из канала ошибки), чтобы к моменту
//     возврата Run не осталось фоновой работы.
//
// Что обычно спрашивают дальше:
//   - signal.NotifyContext для получения ctx из SIGINT/SIGTERM.
//   - Как остановить несколько серверов и фоновых воркеров вместе (errgroup)?
// ============================================================================

func Run(ctx context.Context, srv *http.Server, ln net.Listener, shutdownTimeout time.Duration) error {
	serveErr := make(chan error, 1)
	go func() { serveErr <- srv.Serve(ln) }()

	select {
	case err := <-serveErr:
		if errors.Is(err, http.ErrServerClosed) {
			return nil
		}
		return err
	case <-ctx.Done():
	}

	shutdownCtx, cancel := context.WithTimeout(context.Background(), shutdownTimeout)
	defer cancel()

	result := srv.Shutdown(shutdownCtx)
	if errors.Is(result, context.DeadlineExceeded) {
		_ = srv.Close()
		result = fmt.Errorf("%w after %v", ErrShutdownTimeout, shutdownTimeout)
	}

	<-serveErr // дождаться завершения Serve
	return result
}
