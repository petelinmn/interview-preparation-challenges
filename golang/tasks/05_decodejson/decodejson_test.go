package decodejson

import (
	"errors"
	"strings"
	"testing"
)

const valid = `{"customer_id": 7, "items": [{"sku": "A-1", "qty": 2}, {"sku": "B-2", "qty": 1}], "note": "hi", "coupon": "SALE"}`

func decode(body string) (CreateOrderRequest, error) {
	return DecodeCreateOrder(strings.NewReader(body), 1<<20)
}

func TestDecode_Valid(t *testing.T) {
	req, err := decode(valid)
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if req.CustomerID != 7 || len(req.Items) != 2 || req.Items[1].SKU != "B-2" || req.Note != "hi" {
		t.Fatalf("got %+v", req)
	}
	if req.Coupon == nil || *req.Coupon != "SALE" {
		t.Fatalf("coupon = %v", req.Coupon)
	}
}

func TestDecode_CouponOptional(t *testing.T) {
	for _, body := range []string{
		`{"customer_id":1,"items":[{"sku":"a","qty":1}]}`,
		`{"customer_id":1,"items":[{"sku":"a","qty":1}],"coupon":null}`,
	} {
		req, err := decode(body)
		if err != nil || req.Coupon != nil {
			t.Fatalf("body %s: coupon=%v err=%v", body, req.Coupon, err)
		}
	}
}

func TestDecode_SizeLimit(t *testing.T) {
	body := valid
	if _, err := DecodeCreateOrder(strings.NewReader(body), int64(len(body))); err != nil {
		t.Fatalf("body exactly at the limit must pass: %v", err)
	}
	_, err := DecodeCreateOrder(strings.NewReader(body), int64(len(body))-1)
	if !errors.Is(err, ErrTooLarge) {
		t.Fatalf("one byte over the limit: got %v", err)
	}
}

type endlessReader struct{ read int64 }

func (e *endlessReader) Read(p []byte) (int, error) {
	for i := range p {
		p[i] = ' '
	}
	e.read += int64(len(p))
	return len(p), nil
}

func TestDecode_DoesNotReadUnboundedBody(t *testing.T) {
	src := &endlessReader{}

	_, err := DecodeCreateOrder(src, 1024)

	if !errors.Is(err, ErrTooLarge) {
		t.Fatalf("got %v", err)
	}
	if src.read > 64*1024 {
		t.Fatalf("read %d bytes of an endless body", src.read)
	}
}

func TestDecode_UnknownField(t *testing.T) {
	_, err := decode(`{"customer_id":1,"custmer":2,"items":[{"sku":"a","qty":1}]}`)
	if !errors.Is(err, ErrUnknownField) {
		t.Fatalf("got %v", err)
	}
}

func TestDecode_SyntaxErrors(t *testing.T) {
	for _, body := range []string{``, `   `, `{`, `{"customer_id":`, `not json`, `{"customer_id":1,}`} {
		_, err := decode(body)
		if !errors.Is(err, ErrSyntax) {
			t.Errorf("body %q: got %v, want ErrSyntax", body, err)
		}
	}
}

func TestDecode_WrongType(t *testing.T) {
	_, err := decode(`{"customer_id":1,"items":[{"sku":"a","qty":"many"}]}`)
	if !errors.Is(err, ErrInvalid) {
		t.Fatalf("got %v", err)
	}
}

func TestDecode_TrailingData(t *testing.T) {
	if _, err := decode(valid + " \n\t "); err != nil {
		t.Fatalf("trailing whitespace must be fine: %v", err)
	}
	for _, tail := range []string{valid, "garbage", `{}`, `1`} {
		_, err := decode(valid + " " + tail)
		if !errors.Is(err, ErrTrailingData) {
			t.Errorf("tail %q: got %v, want ErrTrailingData", tail, err)
		}
	}
}

func TestDecode_Validation(t *testing.T) {
	items := func(n int) string {
		parts := make([]string, n)
		for i := range parts {
			parts[i] = `{"sku":"a","qty":1}`
		}
		return "[" + strings.Join(parts, ",") + "]"
	}
	cases := []struct {
		name, body, wantText string
	}{
		{"null body", `null`, "customer_id"},
		{"zero customer", `{"customer_id":0,"items":[{"sku":"a","qty":1}]}`, "customer_id"},
		{"negative customer", `{"customer_id":-3,"items":[{"sku":"a","qty":1}]}`, "customer_id"},
		{"no items", `{"customer_id":1,"items":[]}`, "items"},
		{"missing items", `{"customer_id":1}`, "items"},
		{"too many items", `{"customer_id":1,"items":` + items(101) + `}`, "items"},
		{"empty sku", `{"customer_id":1,"items":[{"sku":"a","qty":1},{"sku":" ","qty":1}]}`, "items[1].sku"},
		{"zero qty", `{"customer_id":1,"items":[{"sku":"a","qty":0}]}`, "items[0].qty"},
		{"huge qty", `{"customer_id":1,"items":[{"sku":"a","qty":1},{"sku":"b","qty":1001}]}`, "items[1].qty"},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			_, err := decode(tc.body)
			if !errors.Is(err, ErrInvalid) {
				t.Fatalf("got %v, want ErrInvalid", err)
			}
			if !strings.Contains(err.Error(), tc.wantText) {
				t.Fatalf("message %q does not mention %q", err, tc.wantText)
			}
		})
	}
}

func TestDecode_MaxItemsAllowed(t *testing.T) {
	parts := make([]string, 100)
	for i := range parts {
		parts[i] = `{"sku":"a","qty":1000}`
	}
	if _, err := decode(`{"customer_id":1,"items":[` + strings.Join(parts, ",") + `]}`); err != nil {
		t.Fatalf("100 items with qty 1000 must pass: %v", err)
	}
}
