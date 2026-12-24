package sliceutil

import "errors"

// ErrIndex — индекс вне границ среза.
var ErrIndex = errors.New("index out of range")
