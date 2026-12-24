package intervals

import "errors"

// Interval — полуоткрытый промежуток [Start, End).
type Interval struct {
	Start, End int
}

// ErrInvalid возвращается для интервалов с Start >= End и некорректных границ.
var ErrInvalid = errors.New("invalid interval")
