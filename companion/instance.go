//go:build linux || darwin

package main

import (
	"errors"
	"os"
	"path/filepath"
	"syscall"
)

// One process per user. An advisory lock automatically disappears after a
// crash. Other launches can only signal three fixed commands, never paths,
// shell commands or user input. Nothing listens on the network.
func singleInstance(a *App, dir, command string) (func(), error) {
	f, err := os.OpenFile(filepath.Join(dir, "instance.lock"), os.O_CREATE|os.O_RDWR, 0600)
	if err != nil {
		return nil, err
	}
	signal := filepath.Join(dir, "command")
	if err := syscall.Flock(int(f.Fd()), syscall.LOCK_EX|syscall.LOCK_NB); err != nil {
		f.Close()
		if !errors.Is(err, syscall.EWOULDBLOCK) {
			return nil, err
		}
		return nil, writeFile(signal, []byte(command))
	}
	os.Remove(signal)
	a.poll = func() string {
		b, err := os.ReadFile(signal)
		if err != nil {
			return ""
		}
		os.Remove(signal)
		switch string(b) {
		case "settings", "pause", "quit":
			return string(b)
		}
		return ""
	}
	return func() { f.Close() }, nil
}
