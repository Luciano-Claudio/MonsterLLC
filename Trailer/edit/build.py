# Monta o trailer a partir de um storyboard JSON (Trailer/edit/<nome>.json) usando só FFmpeg.
# Uso: python Trailer/edit/build.py Trailer/edit/storyboard-poc.json
# - Cortes caem no compasso da música (bpm + fase do JSON); cada tomada dura "bars" compassos.
# - Transição curta (xfade "fade", alguns quadros) entre tomadas; "cut": true = corte seco.
# - Som: música + som do jogo por baixo (gameVolume). Logo: recorte da tela inicial ampliado sem suavizar (neighbor).
# - Saída: H.264 High, yuv420p, 1920x1080, 60 fps, AAC estéreo 48 kHz — formato aceito pela Steam.
import json, os, subprocess, sys

def main(path):
    sb = json.load(open(path, encoding="utf-8"))
    root = os.path.dirname(os.path.abspath(path))
    rec = os.path.normpath(os.path.join(root, "..", "Recordings"))
    out = os.path.normpath(os.path.join(root, "..", "Output", sb["output"]))
    os.makedirs(os.path.dirname(out), exist_ok=True)
    bar = 4 * 60.0 / sb["bpm"]
    xf = sb.get("xfadeFrames", 8) / 60.0
    shots = sb["shots"]

    args = ["ffmpeg", "-y", "-v", "error"]
    v, a = [], []
    durs = []
    for i, s in enumerate(shots):
        d = s["bars"] * bar + (xf if i < len(shots) - 1 else 0.0)  # sobra p/ a transição
        durs.append(d)
        args += ["-ss", str(s.get("in", 0.0)), "-t", f"{d:.4f}", "-i", os.path.join(rec, s["clip"] + ".mp4")]
        crop = s.get("crop")  # [w, h, x, y] -> ampliado pra 1920x1080 sem suavizar
        vf = f"crop={crop[0]}:{crop[1]}:{crop[2]}:{crop[3]},scale=1920:1080:flags=neighbor," if crop else ""
        vf += "fps=60,format=yuv420p,setsar=1,settb=AVTB,setpts=PTS-STARTPTS"
        if s.get("fadeOut"): vf += f",fade=t=out:st={d - s['fadeOut']:.4f}:d={s['fadeOut']}"
        v.append(f"[{i}:v]{vf}[v{i}]")
        gv = s.get("gameVolume", sb.get("gameVolume", 0.35))
        a.append(f"[{i}:a]aresample=48000,aformat=channel_layouts=stereo,asetpts=PTS-STARTPTS,volume={gv},"
                 f"afade=t=in:d=0.05,afade=t=out:st={max(0, d - 0.08):.4f}:d=0.08[a{i}]")
    music = len(shots)
    args += ["-ss", str(sb.get("musicIn", 0.0)), "-i", os.path.normpath(os.path.join(root, "..", "..", sb["music"]))]

    # vídeo: cadeia de xfade (ou corte seco) — offset acumulado
    chain, last, t = [], "v0", durs[0]
    for i in range(1, len(shots)):
        lab = f"vx{i}"
        if shots[i].get("cut"):
            chain.append(f"[{last}][v{i}]concat=n=2:v=1:a=0[{lab}]")
            t += durs[i]
        else:
            chain.append(f"[{last}][v{i}]xfade=transition=fade:duration={xf:.4f}:offset={t - xf:.4f}[{lab}]")
            t += durs[i] - xf
        last = lab
    total = t
    # áudio do jogo: acrossfade igual ao vídeo
    achain, alast = [], "a0"
    for i in range(1, len(shots)):
        lab = f"ax{i}"
        if shots[i].get("cut"): achain.append(f"[{alast}][a{i}]concat=n=2:v=0:a=1[{lab}]")
        else: achain.append(f"[{alast}][a{i}]acrossfade=d={xf:.4f}[{lab}]")
        alast = lab
    mfade = sb.get("musicFadeOut", 2.0)
    mix = (f"[{music}:a]aresample=48000,aformat=channel_layouts=stereo,atrim=0:{total:.4f},asetpts=PTS-STARTPTS,"
           f"volume={sb.get('musicVolume', 1.0)},afade=t=in:d=0.3,afade=t=out:st={total - mfade:.4f}:d={mfade}[m];"
           f"[{alast}][m]amix=inputs=2:normalize=0,alimiter=limit=0.95[aout]")
    graph = ";".join(v + a + chain + achain + [mix])
    graph_file = out + ".filtergraph.txt"
    open(graph_file, "w", encoding="utf-8").write(graph)
    args += ["-/filter_complex", graph_file, "-map", f"[{last}]", "-map", "[aout]",
             "-c:v", "libx264", "-profile:v", "high", "-preset", "slow", "-crf", str(sb.get("crf", 16)),
             "-pix_fmt", "yuv420p", "-r", "60", "-g", "60",
             "-c:a", "aac", "-b:a", "320k", "-ar", "48000", "-ac", "2", "-movflags", "+faststart",
             "-t", f"{total:.4f}", out]
    print(f"{len(shots)} tomadas, compasso {bar:.3f}s, total {total:.2f}s -> {out}")
    subprocess.run(args, check=True)

if __name__ == "__main__":
    main(sys.argv[1])
