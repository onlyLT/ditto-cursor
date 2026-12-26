//go:build !linux && !darwin

package main

import "errors"

// The Windows app lives in desktop/. Portable renderer tests run everywhere.
func singleInstance(*App, string, string) (func(), error) { return func() {}, nil }
func runHost(*App) error                                  { return errors.New("use desktop/build.ps1 for Windows") }
