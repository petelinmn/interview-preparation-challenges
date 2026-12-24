package decodejson

import "errors"

// Ошибки разбора запроса. Проверять через errors.Is.
var (
	ErrTooLarge     = errors.New("body too large")
	ErrSyntax       = errors.New("malformed json")
	ErrUnknownField = errors.New("unknown field")
	ErrTrailingData = errors.New("unexpected data after json value")
	ErrInvalid      = errors.New("invalid request")
)

// OrderItem — позиция заказа.
type OrderItem struct {
	SKU string `json:"sku"`
	Qty int    `json:"qty"`
}

// CreateOrderRequest — тело запроса «создать заказ».
type CreateOrderRequest struct {
	CustomerID int         `json:"customer_id"`
	Items      []OrderItem `json:"items"`
	Note       string      `json:"note,omitempty"`
	Coupon     *string     `json:"coupon"`
}
