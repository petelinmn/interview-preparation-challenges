package middleware

import "net/http"

// Middleware оборачивает обработчик, добавляя поведение до и после него.
type Middleware func(http.Handler) http.Handler
