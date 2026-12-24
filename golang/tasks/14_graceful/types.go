package graceful

import "errors"

// ErrShutdownTimeout — серверу не хватило отведённого времени завершить
// активные запросы, и он был остановлен принудительно.
var ErrShutdownTimeout = errors.New("graceful shutdown timed out")
