//go:build solution

package decodejson

import (
	"bytes"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"strings"
)

// ============================================================================
// РЕШЕНИЕ задачи 5. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Максимальный размер зависит от эндпоинта: для заказа хватит десятков КБ.
//   - Строгость к неизвестным полям — часть контракта API. Для публичного API
//     с обратной совместимостью их часто игнорируют, для внутреннего —
//     запрещают, чтобы ловить опечатки.
//
// Разбор.
//   - Ограничение размера до разбора. Читаем maxBytes+1: лишний байт говорит,
//     что тело больше лимита, и при этом мы никогда не держим в памяти больше
//     лимита. В реальном обработчике то же делает http.MaxBytesReader, который
//     ещё и закрывает соединение.
//   - Decoder + DisallowUnknownFields. Unmarshal молча пропускает неизвестные
//     поля, и опечатка "custmer_id" давала бы нулевой id.
//   - Мусор после значения. Decoder читает одно значение и останавливается, не
//     замечая остатка. Поэтому вторым вызовом Decode проверяем, что дальше
//     только конец данных.
//   - Тип ошибки определяет статус ответа. Поэтому есть sentinel-ошибки:
//     вызывающий делает 413 для ErrTooLarge и 400 для остальных.
//   - Указатель для coupon отличает «не прислали» от «прислали пустую строку».
//
// Что обычно спрашивают дальше:
//   - Как отдать клиенту список всех ошибок валидации, а не первую?
//   - Как разбирать большой массив потоком, не загружая его целиком?
// ============================================================================

const (
	maxItems = 100
	maxQty   = 1000
)

func DecodeCreateOrder(r io.Reader, maxBytes int64) (CreateOrderRequest, error) {
	var req CreateOrderRequest

	data, err := io.ReadAll(io.LimitReader(r, maxBytes+1))
	if err != nil {
		return req, fmt.Errorf("read body: %w", err)
	}
	if int64(len(data)) > maxBytes {
		return req, ErrTooLarge
	}

	dec := json.NewDecoder(bytes.NewReader(data))
	dec.DisallowUnknownFields()
	if err := dec.Decode(&req); err != nil {
		return CreateOrderRequest{}, classify(err)
	}
	if err := dec.Decode(&struct{}{}); !errors.Is(err, io.EOF) {
		return CreateOrderRequest{}, ErrTrailingData
	}

	if err := validate(req); err != nil {
		return CreateOrderRequest{}, err
	}
	return req, nil
}

func classify(err error) error {
	var typeErr *json.UnmarshalTypeError
	switch {
	case errors.As(err, &typeErr):
		return fmt.Errorf("%w: %s has wrong type", ErrInvalid, typeErr.Field)
	case strings.HasPrefix(err.Error(), "json: unknown field"):
		return fmt.Errorf("%w: %s", ErrUnknownField, strings.TrimPrefix(err.Error(), "json: "))
	default:
		return fmt.Errorf("%w: %v", ErrSyntax, err)
	}
}

func validate(req CreateOrderRequest) error {
	if req.CustomerID <= 0 {
		return fmt.Errorf("%w: customer_id must be positive", ErrInvalid)
	}
	if len(req.Items) == 0 || len(req.Items) > maxItems {
		return fmt.Errorf("%w: items must contain 1..%d entries", ErrInvalid, maxItems)
	}
	for i, item := range req.Items {
		if strings.TrimSpace(item.SKU) == "" {
			return fmt.Errorf("%w: items[%d].sku must not be empty", ErrInvalid, i)
		}
		if item.Qty < 1 || item.Qty > maxQty {
			return fmt.Errorf("%w: items[%d].qty must be 1..%d", ErrInvalid, i, maxQty)
		}
	}
	return nil
}
