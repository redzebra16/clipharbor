package main

import (
	"bufio"
	"context"
	"crypto/rand"
	_ "embed"
	"encoding/json"
	"fmt"
	"io"
	"net"
	"net/http"
	"os"
	"os/exec"
	"path/filepath"
	"runtime"
	"strconv"
	"strings"
	"sync/atomic"
	"time"
)

//go:embed index.html
var page string

type Job struct {
	Rate                   int
	Scan                   bool
	Tags                   map[string]string
	Src, Dst               string
	Profile, Quality, Size int
	Estimate               bool
}

var extensions = []string{"mp4", "mkv", "mov", "webm", "avi", "mp4"}

func run(ctx context.Context, j Job, emit func(string, int)) {
	if j.Rate < 0 || j.Rate > 100000 || j.Profile < 0 || j.Profile >= 6 || j.Size < 0 || j.Size > 6 || j.Quality < 0 || j.Quality > 2 || !filepath.IsAbs(j.Src) {
		emit("Quelle und Einstellungen prüfen", -1)
		return
	}
	for _, name := range []string{"ffmpeg", "ffprobe"} {
		if _, e := exec.LookPath(name); e != nil {
			emit("FFmpeg + ffprobe fehlen. macOS: brew install ffmpeg · Ubuntu: sudo apt install ffmpeg · Windows: winget install Gyan.FFmpeg", -1)
			return
		}
	}
	ext := extensions[j.Profile]
	info, e := os.Stat(j.Src)
	if e != nil {
		emit(e.Error(), -1)
		return
	}
	folder := j.Src
	files := []string{}
	if !info.IsDir() {
		folder = filepath.Dir(j.Src)
		files = append(files, j.Src)
	} else {
		entries, err := os.ReadDir(folder)
		if err != nil {
			emit(err.Error(), -1)
			return
		}
		for _, entry := range entries {
			if entry.Type().IsRegular() && strings.Contains(" .mov .mp4 .mkv .webm .avi .mxf .m4v .mpg .mpeg .vob .m2ts .mts .ts .wmv .asf .flv .f4v .3gp .3g2 .ogv .divx .dv .m2v .m2t .mod .tod .rm .rmvb .qt .mpegts .mk3d .mpeg4 .m1v .vro .ogm .amv ", " "+strings.ToLower(filepath.Ext(entry.Name()))+" ") {
				files = append(files, filepath.Join(folder, entry.Name()))
			}
		}
	}
	if len(files) == 0 {
		emit("Keine Videos gefunden", -1)
		return
	}
	if j.Dst == "" {
		j.Dst = filepath.Join(folder, strings.ToUpper(ext))
	}
	if !filepath.IsAbs(j.Dst) || filepath.Clean(folder) == filepath.Clean(j.Dst) {
		emit("Separaten Zielordner wählen", -1)
		return
	}
	if !j.Estimate && !j.Scan {
		if err := os.MkdirAll(j.Dst, 0755); err != nil {
			emit(err.Error(), -1)
			return
		}
	}
	reserved := map[string]bool{}
	var a, b int64
	done := 0
	for i, file := range files {
		name := filepath.Base(file)
		dst := filepath.Join(j.Dst, strings.TrimSuffix(name, filepath.Ext(name))+"."+ext)
		for n := 2; reserved[dst]; n++ {
			dst = filepath.Join(j.Dst, fmt.Sprintf("%s-%d.%s", name, n, ext))
		}
		reserved[dst] = true
		if _, e := os.Lstat(dst); !os.IsNotExist(e) {
			emit("Übersprungen · "+name, -1)
			continue
		}
		if j.Scan {
			if ctx.Err() != nil {
				return
			}
			data, err := exec.CommandContext(ctx, "ffprobe", "-v", "error", "-show_entries", "stream=codec_type:format=duration", "-of", "default=nw=1", file).Output()
			if err != nil {
				emit(name, -3)
				continue
			}
			d := 0.0
			for _, line := range strings.Fields(string(data)) {
				if strings.HasPrefix(line, "duration=") {
					d, _ = strconv.ParseFloat(line[9:], 64)
				}
			}
			rec, _ := json.Marshal([]any{name, d, strings.Contains(string(data), "codec_type=audio")})
			emit(string(rec), -2)
			continue
		}
		emit(fmt.Sprintf("%d / %d   %s", i+1, len(files), name), 100*i/len(files))
		start := time.Now()
		size, err := encode(ctx, j, file, dst, func(p float64) {
			left := ""
			if p > 0 && p < 1 {
				left = fmt.Sprintf(" · Datei noch ca. %.0f s", time.Since(start).Seconds()*(1-p)/p)
			}
			emit(left, int(100*(float64(i)+min(p, 1))/float64(len(files))))
		})
		if ctx.Err() != nil {
			return
		}
		if err != nil {
			emit("Fehler · "+err.Error(), -1)
			continue
		}
		st, err := os.Stat(file)
		if err != nil {
			continue
		}
		done++
		a += st.Size()
		b += size
		emit(name+" · "+sizes(st.Size(), size, j.Estimate), -1)
	}
	emit(fmt.Sprintf("%d / %d · %s", done, len(files), sizes(a, b, j.Estimate)), 100)
}
func sizes(a, b int64, est bool) string {
	prefix := ""
	if est {
		prefix = "≈ "
	}
	return fmt.Sprintf("%.2f MB → %s%.2f MB (%+.1f%%)", float64(a)/1e6, prefix, float64(b)/1e6, 100*float64(b)/float64(max(a, 1))-100)
}
func encode(ctx context.Context, j Job, file, dst string, progress func(float64)) (int64, error) {
	raw, e := exec.CommandContext(ctx, "ffprobe", "-v", "error", "-select_streams", "V:0", "-show_entries", "format=duration:stream=color_transfer", "-of", "default=nw=1", file).Output()
	if e != nil {
		return 0, e
	}
	meta := string(raw)
	d := 0.0
	for _, line := range strings.Fields(meta) {
		if strings.HasPrefix(line, "duration=") {
			d, _ = strconv.ParseFloat(line[9:], 64)
		}
	}
	vf := "pad=ceil(iw/2)*2:ceil(ih/2)*2"
	if j.Size > 0 {
		w := []int{0, 3840, 2560, 1920, 1280, 854, 640}[j.Size]
		h := []int{0, 2160, 1440, 1080, 720, 480, 360}[j.Size]
		vf = fmt.Sprintf("scale=w='min(iw,if(gte(iw,ih),%d,%d))':h='min(ih,if(gte(iw,ih),%d,%d))':force_original_aspect_ratio=decrease:force_divisible_by=2", w, h, h, w)
	}
	if strings.Contains(meta, "smpte2084") || strings.Contains(meta, "arib-std-b67") {
		vf += ",zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=tonemap=mobius:peak=10,zscale=t=bt709:m=bt709:r=tv,format=yuv420p,sidedata=mode=delete"
	}
	q := j.Quality
	codec := "-c:v libx264 -preset veryfast -crf " + []string{"18", "23", "28"}[q] + " -c:a aac"
	switch j.Profile {
	case 3:
		codec = "-c:v libvpx-vp9 -cpu-used 4 -b:v 0 -crf " + []string{"30", "35", "40"}[q] + " -c:a libopus -ac 2 -ar 48000"
	case 4:
		codec = "-c:v mpeg4 -q:v " + []string{"3", "6", "10"}[q] + " -c:a libmp3lame -ac 2 -ar 48000"
	case 5:
		codec = "-c:v libx265 -preset fast -crf " + []string{"23", "27", "31"}[q] + " -tag:v hvc1 -c:a aac"
	}
	if j.Rate > 0 {
		tokens := strings.Fields(codec)
		kept := []string{}
		for i := 0; i < len(tokens); i++ {
			switch tokens[i] {
			case "-crf", "-q:v", "-b:v":
				i++
			default:
				kept = append(kept, tokens[i])
			}
		}
		codec = strings.Join(kept, " ") + " -b:v " + strconv.Itoa(j.Rate) + "k"
	}
	dir := filepath.Dir(dst)
	count := 1
	if j.Estimate {
		dir = ""
		if d <= 0 {
			return 0, fmt.Errorf("Länge unbekannt")
		}
		if d > 9 {
			count = 3
		}
	}
	tmp, e := os.MkdirTemp(dir, ".clipharbor-")
	if e != nil {
		return 0, e
	}
	defer os.RemoveAll(tmp)
	var sum int64
	for k := 0; k < count; k++ {
		out := filepath.Join(tmp, fmt.Sprint(k)+filepath.Ext(dst))
		args := strings.Fields("-nostdin -v error -progress pipe:1 -n")
		if count == 3 {
			args = append(args, "-ss", fmt.Sprintf("%.4f", (float64(k)+0.5)*d/3-1.5))
		}
		args = append(args, "-i", file)
		if count == 3 {
			args = append(args, "-t", "3")
		}
		args = append(args, "-map", "0:V:0", "-map", "0:a:0?", "-vf", vf, "-pix_fmt", "yuv420p", "-fps_mode", "cfr")
		args = append(args, strings.Fields(codec)...)
		for _, key := range []string{"title", "artist", "description", "date", "album", "genre", "copyright"} {
			if v := strings.TrimSpace(j.Tags[key]); v != "" {
				v = strings.ReplaceAll(v, "{file}", strings.TrimSuffix(filepath.Base(file), filepath.Ext(file)))
				args = append(args, "-metadata", key+"="+v)
				if key == "description" {
					args = append(args, "-metadata", "comment="+v, "-metadata", "synopsis="+v)
				}
			}
		}
		args = append(args, "-b:a", "128k", out)
		cmd := exec.CommandContext(ctx, "ffmpeg", args...)
		var msg strings.Builder
		cmd.Stderr = &msg
		pipe, e := cmd.StdoutPipe()
		if e != nil {
			return 0, e
		}
		if e = cmd.Start(); e != nil {
			return 0, e
		}
		scan := bufio.NewScanner(pipe)
		for scan.Scan() {
			if s, ok := strings.CutPrefix(scan.Text(), "out_time_us="); ok && d > 0 {
				us, _ := strconv.ParseFloat(s, 64)
				p := us / 1e6 / d
				if count == 3 {
					p = (float64(k) + us/3e6) / 3
				}
				progress(max(0, p))
			}
		}
		if e = cmd.Wait(); e != nil {
			return 0, fmt.Errorf("%v %s", e, msg.String())
		}
		st, e := os.Stat(out)
		if e != nil {
			return 0, e
		}
		sum += st.Size()
		if !j.Estimate && !j.Scan {
			if e = publish(out, dst); e != nil {
				return 0, e
			}
		}
	}
	if count == 3 {
		sum = int64(float64(sum) * d / 9)
	}
	return sum, nil
}

var busy atomic.Bool

func main() {
	if runtime.GOOS == "darwin" {
		os.Setenv("PATH", "/opt/homebrew/bin:/usr/local/bin:"+os.Getenv("PATH"))
	}
	l, e := net.Listen("tcp", "127.0.0.1:0")
	if e != nil {
		panic(e)
	}
	base := "http://" + l.Addr().String()
	token := rand.Text()
	url := base + "/#" + token
	http.HandleFunc("/", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("X-Frame-Options", "DENY")
		w.Header().Set("Cache-Control", "no-store")
		if r.Host != l.Addr().String() {
			http.Error(w, "Forbidden", 403)
			return
		}
		if r.Method == "GET" && r.URL.Path == "/" {
			w.Header().Set("Content-Type", "text/html; charset=utf-8")
			fmt.Fprint(w, page)
			return
		}
		if r.Method != "POST" || r.Header.Get("Origin") != base || r.Header.Get("X-Clip") != token {
			http.Error(w, "Forbidden", 403)
			return
		}
		if r.URL.Path == "/quit" && !busy.Load() {
			os.Exit(0)
		}
		if r.URL.Path == "/pick" {
			cmd := exec.Command("zenity", "--file-selection", "--directory")
			if runtime.GOOS == "darwin" {
				cmd = exec.Command("osascript", "-e", "POSIX path of (choose folder)")
			}
			if runtime.GOOS == "windows" {
				cmd = exec.Command("powershell.exe", "-NoProfile", "-STA", "-Command", "Add-Type -AssemblyName System.Windows.Forms; $d=New-Object Windows.Forms.FolderBrowserDialog; if($d.ShowDialog() -eq 'OK'){$d.SelectedPath}")
			}
			data, err := cmd.Output()
			if err != nil {
				http.Error(w, "Pfad direkt eingeben", 400)
				return
			}
			fmt.Fprint(w, strings.TrimSpace(string(data)))
			return
		}
		var j Job
		if r.URL.Path != "/run" || json.NewDecoder(http.MaxBytesReader(w, r.Body, 65536)).Decode(&j) != nil || (!j.Scan && !busy.CompareAndSwap(false, true)) {
			http.Error(w, "Auftrag nicht verfügbar", 400)
			return
		}
		if !j.Scan {
			defer busy.Store(false)
		}
		run(r.Context(), j, func(s string, p int) { json.NewEncoder(w).Encode([]any{s, p}); w.(http.Flusher).Flush() })
	})
	fmt.Println(url)
	switch runtime.GOOS {
	case "darwin":
		exec.Command("open", url).Start()
	case "windows":
		exec.Command("rundll32", "url.dll,FileProtocolHandler", url).Start()
	default:
		exec.Command("xdg-open", url).Start()
	}
	http.Serve(l, nil)
}

func publish(src, dst string) error {
	if os.Link(src, dst) == nil {
		return nil
	}
	f, e := os.Open(src)
	if e != nil {
		return e
	}
	defer f.Close()
	out, e := os.OpenFile(dst, os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0644)
	if e != nil {
		return e
	}
	_, e = io.Copy(out, f)
	closeErr := out.Close()
	if e == nil {
		e = closeErr
	}
	if e != nil {
		os.Remove(dst)
	}
	return e
}
