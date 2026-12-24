package pointers

// Config — настройки с вложенными срезом и картой.
type Config struct {
	Name   string
	Tags   []string
	Limits map[string]int
}

// Item — товар.
type Item struct {
	Name  string
	Price int
}
