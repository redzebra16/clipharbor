package main

import (
	"context"
	"os"
	"os/exec"
	"path/filepath"
	"testing"
)

func TestBatch(t *testing.T) {
	dir := t.TempDir()
	src := filepath.Join(dir, "video.mov")
	if err := exec.Command("ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc2=s=720x480", "-t", "0.5", src).Run(); err != nil {
		t.Fatal(err)
	}
	for i, ext := range extensions {
		dst := t.TempDir()
		j := Job{Src: src, Dst: dst, Profile: i, Quality: 1, Size: 6, Estimate: true, Rate: 1000, Tags: map[string]string{"title": "Test"}}
		log := func(s string, p int) { t.Log(s) }
		run(context.Background(), j, log)
		out := filepath.Join(dst, "video."+ext)
		if _, err := os.Stat(out); !os.IsNotExist(err) {
			t.Fatal("estimate wrote file")
		}
		j.Estimate = false
		run(context.Background(), j, log)
		st, err := os.Stat(out)
		if err != nil || st.Size() == 0 {
			t.Fatal(i, err)
		}
	}
}
