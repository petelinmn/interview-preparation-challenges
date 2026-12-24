package jsonlesson

import (
	"encoding/json"
	"fmt"
	"os"
	"strings"
	"time"
)

func Example_marshalBasics() {
	b, _ := json.Marshal(map[string]any{"b": 1, "a": []int{1, 2}, "c": nil})
	fmt.Println(string(b)) // ключи карты сортируются
	// Output: {"a":[1,2],"b":1,"c":null}
}

func Example_nilSliceVersusEmpty() {
	type resp struct {
		Items []int `json:"items"`
	}
	a, _ := json.Marshal(resp{})
	b, _ := json.Marshal(resp{Items: []int{}})
	fmt.Println(string(a), string(b))
	// Output: {"items":null} {"items":[]}
}

func Example_numbersBecomeFloat64() {
	var v map[string]any
	_ = json.Unmarshal([]byte(`{"n": 42, "big": 12345678901234567890}`), &v)
	fmt.Printf("%T %v %v\n", v["n"], v["n"], v["big"])
	// Output: float64 42 1.2345678901234567e+19
}

func Example_unexportedFieldsSkipped() {
	type t struct {
		Public  int
		private int
	}
	b, _ := json.Marshal(t{1, 2})
	fmt.Println(string(b))
	// Output: {"Public":1}
}

func Example_timeIsRFC3339() {
	type event struct {
		At time.Time `json:"at"`
	}
	b, _ := json.Marshal(event{time.Date(2024, 2, 29, 12, 30, 0, 0, time.UTC)})
	fmt.Println(string(b))
	// Output: {"at":"2024-02-29T12:30:00Z"}
}

func Example_decoderStream() {
	dec := json.NewDecoder(strings.NewReader(`{"n":1} {"n":2} {"n":3}`))
	for dec.More() {
		var v struct{ N int }
		if err := dec.Decode(&v); err != nil {
			break
		}
		fmt.Print(v.N, " ")
	}
	fmt.Println()
	// Output: 1 2 3
}

func Example_indent() {
	enc := json.NewEncoder(os.Stdout)
	enc.SetIndent("", "  ")
	_ = enc.Encode(map[string]int{"a": 1})
	// Output:
	// {
	//   "a": 1
	// }
}

func Example_rawMessage() {
	var env struct {
		Type string          `json:"type"`
		Data json.RawMessage `json:"data"` // разберём позже по типу
	}
	_ = json.Unmarshal([]byte(`{"type":"point","data":{"x":1,"y":2}}`), &env)
	var p struct{ X, Y int }
	_ = json.Unmarshal(env.Data, &p)
	fmt.Println(env.Type, p.X, p.Y)
	// Output: point 1 2
}
