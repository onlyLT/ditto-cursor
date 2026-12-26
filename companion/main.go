package main

import (
	"fmt"
	"image"
	"os"
	"path/filepath"
	"runtime"
)

func init() { runtime.LockOSThread() }

func findAssets() (string, error) {
	exe, err := os.Executable()
	if err != nil {
		return "", err
	}
	dir := filepath.Dir(exe)
	for _, p := range []string{filepath.Join(dir, "assets"), filepath.Join(dir, "..", "Resources"), "build/assets"} {
		if _, err := os.Stat(filepath.Join(p, "s0.png")); err == nil {
			return filepath.Abs(p)
		}
	}
	return "", fmt.Errorf("找不到图集，请完整解压下载包，或在 companion 目录运行 python3 build.py --assets")
}

func selfTest(root string) error {
	a := newApp(root, "")
	for i := range 3 {
		for n := range names {
			a.opt.Style, a.opt.Form = i, n
			for p := range clips {
				m := &a.motion
				m.action = pose(p)
				m.formBefore = n
				in := Input{Scale: 1, Screen: image.Rect(0, 0, 1000, 800)}
				s := a.selectSprite(in, 640)
				img, err := a.art.render(s)
				if err != nil {
					return err
				}
				visible := false
				for j := 3; j < len(img.Pix); j += 4 {
					if img.Pix[j] > 30 {
						visible = true
						break
					}
				}
				if !visible {
					return fmt.Errorf("empty tile: %+v", s)
				}
			}
		}
	}
	fmt.Println("Ditto Cursor: 3 styles, 10 forms, 30 atlases OK")
	return nil
}

func start() error {
	command := "settings"
	if len(os.Args) > 1 {
		switch os.Args[1] {
		case "--self-test":
			assets, err := findAssets()
			if err != nil {
				return err
			}
			return selfTest(assets)
		case "--help", "-h":
			fmt.Println("DittoCursor [--settings | --pause | --quit | --self-test]")
			return nil
		case "--quit":
			command = "quit"
		case "--pause":
			command = "pause"
		case "--settings":
		default:
			if runtime.GOOS != "darwin" {
				return fmt.Errorf("unknown option %s", os.Args[1])
			}
		}
	}
	dir, err := os.UserConfigDir()
	if err != nil {
		return err
	}
	dir = filepath.Join(dir, "DittoCursor")
	if err := os.MkdirAll(dir, 0700); err != nil {
		return err
	}
	a := newApp("", filepath.Join(dir, "options.json"))
	closeInstance, err := singleInstance(a, dir, command)
	if err != nil || closeInstance == nil {
		return err
	}
	defer closeInstance()
	if command == "quit" || command == "pause" {
		return nil
	}
	root, err := findAssets()
	if err != nil {
		return err
	}
	a.assets, a.art.root = root, root
	a.show = len(os.Args) > 1 && os.Args[1] == "--settings"
	return runHost(a)
}
func main() {
	if err := start(); err != nil {
		fmt.Fprintln(os.Stderr, "Ditto Cursor:", err)
		os.Exit(1)
	}
}
