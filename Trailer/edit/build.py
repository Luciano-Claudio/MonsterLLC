# Monta o trailer a partir de um storyboard JSON (Trailer/edit/<nome>.json) usando FFmpeg (+ Pillow só pros textos).
# Uso: python Trailer/edit/build.py Trailer/edit/storyboard.json
# - Cortes caem no compasso da música (bpm do JSON; musicIn = fase do 1º tempo); cada tomada dura "bars" compassos.
# - Transição curta (xfade "fade", alguns quadros) entre tomadas; "cut": true = corte seco.
# - Textos ("text") e o logo ("logo": true) na fonte do logo (Thaleah), desenhados em 640x360 sem suavização e
#   ampliados 3x (neighbor) — o mesmo pixel do jogo. Logo = "HEROSHATTER" no meio, sobre a tomada escurecida.
# - Som: música + som do jogo por baixo (gameVolume), loudness final -14 LUFS.
# - Saída: H.264 High, yuv420p, 1920x1080, 60 fps, AAC estéreo 48 kHz — formato aceito pela Steam.
#   + cópia "-previa-vscode.mp4" com áudio Opus (o player do VS Code não toca AAC e fica mudo).
import json, os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
FONT = os.path.join(PROJECT, "Assets", "Thaleah_PixelFont", "Materials", "ThaleahFat_TTF.ttf")
GOLD, INK = (255, 209, 102, 255), (0, 0, 0, 255)  # cores do logo da tela inicial

def draw_line(d, text, size, cy, color):
    font = ImageFont.truetype(FONT, size)
    stroke = max(1, size // 24)
    l, t, r, b = d.textbbox((0, 0), text, font=font, stroke_width=stroke)
    d.text(((640 - (r - l)) // 2 - l, cy - (b - t) // 2 - t), text, font=font, fill=color, stroke_width=stroke, stroke_fill=INK)

def text_png(path, lines, band=None, shade=0):
    # lines: [(texto, tamanho, centro_y em 360, cor)]; band = (y0, y1) faixa escura atrás; shade = escurece a tela toda
    im = Image.new("RGBA", (640, 360), (0, 0, 0, shade))
    d = ImageDraw.Draw(im)
    if band: d.rectangle([0, band[0], 639, band[1]], fill=(0, 0, 0, 150))
    d.fontmode = "1"  # sem antialias: pixel duro
    for text, size, cy, color in lines:
        if text: draw_line(d, text, size, cy, color)
    im.resize((1920, 1080), Image.NEAREST).save(path)

def main(path):
    sb = json.load(open(path, encoding="utf-8"))
    rec = os.path.join(HERE, "..", "Recordings")
    out = os.path.normpath(os.path.join(HERE, "..", "Output", sb["output"]))
    ovdir = os.path.splitext(out)[0] + "-textos"
    os.makedirs(ovdir, exist_ok=True)
    bar = 4 * 60.0 / sb["bpm"]
    xf = sb.get("xfadeFrames", 8) / 60.0
    shots = sb["shots"]

    args = ["ffmpeg", "-y", "-v", "error"]
    durs = []
    for i, s in enumerate(shots):
        d = s["bars"] * bar + (xf if i < len(shots) - 1 else 0.0)  # sobra p/ a transição
        durs.append(d)
        args += ["-ss", str(s.get("in", 0.0)), "-t", f"{d:.4f}", "-i", os.path.normpath(os.path.join(rec, s["clip"] + ".mp4"))]
    music = len(shots)
    args += ["-ss", str(sb.get("musicIn", 0.0)), "-i", os.path.join(PROJECT, sb["music"])]

    # textos/logo: um PNG por tomada que tiver
    overlays, nxt = {}, music + 1
    for i, s in enumerate(shots):
        lines, band, shade = [], None, 0
        if s.get("logo"):
            shade = sb.get("logoShade", 150)
            lines.append(("HEROSHATTER", sb.get("logoSize", 64), 172, GOLD))
            if s.get("subtitle"): lines.append((s["subtitle"], 16, 222, (255, 255, 255, 255)))
        elif s.get("text"):
            ty = s.get("textY", 64)
            lines.append((s["text"], s.get("textSize", 32), ty, GOLD))
            band = (ty - 22, ty + (40 if s.get("subtext") else 22))
            if s.get("subtext"): lines.append((s["subtext"], 16, s.get("textY", 64) + 28, (255, 255, 255, 255)))
        if lines:
            png = os.path.join(ovdir, f"{i:02d}.png")
            text_png(png, lines, band, shade)
            args += ["-loop", "1", "-framerate", "60", "-t", f"{durs[i]:.4f}", "-i", png]
            overlays[i] = nxt; nxt += 1

    v, a = [], []
    for i, s in enumerate(shots):
        d = durs[i]
        vf = "fps=60,format=yuv420p,setsar=1,settb=AVTB,setpts=PTS-STARTPTS"
        if s.get("logo"): vf += ",eq=brightness=-0.18:saturation=0.55"  # gameplay escurecido atrás do logo
        if i in overlays:
            fin, fout = s.get("textIn", 0.15), s.get("textOut", 0.35)
            ov = f"[{overlays[i]}:v]format=rgba,setpts=PTS-STARTPTS,fade=t=in:st={fin}:d=0.25:alpha=1"
            if not s.get("logo"): ov += f",fade=t=out:st={max(0.0, d - xf - fout):.4f}:d={fout}:alpha=1"
            v.append(ov + f"[o{i}]")
            v.append(f"[{i}:v]{vf}[b{i}]")
            post = f",fade=t=out:st={d - s['fadeOut']:.4f}:d={s['fadeOut']}" if s.get("fadeOut") else ""
            v.append(f"[b{i}][o{i}]overlay=0:0:shortest=1,format=yuv420p{post}[v{i}]")
        else:
            if s.get("fadeOut"): vf += f",fade=t=out:st={d - s['fadeOut']:.4f}:d={s['fadeOut']}"
            v.append(f"[{i}:v]{vf}[v{i}]")
        gv = s.get("gameVolume", sb.get("gameVolume", 0.6))
        a.append(f"[{i}:a]aresample=48000,aformat=channel_layouts=stereo,asetpts=PTS-STARTPTS,volume={gv},"
                 f"afade=t=in:d=0.05,afade=t=out:st={max(0, d - 0.08):.4f}:d=0.08[a{i}]")

    # vídeo: cadeia de xfade (ou corte seco) — offset acumulado
    chain, last, t = [], "v0", durs[0]
    for i in range(1, len(shots)):
        lab = f"vx{i}"
        if shots[i].get("cut"):
            chain.append(f"[{last}][v{i}]concat=n=2:v=1:a=0[{lab}]"); t += durs[i]
        else:
            chain.append(f"[{last}][v{i}]xfade=transition=fade:duration={xf:.4f}:offset={t - xf:.4f}[{lab}]"); t += durs[i] - xf
        last = lab
    total = t
    achain, alast = [], "a0"
    for i in range(1, len(shots)):
        lab = f"ax{i}"
        if shots[i].get("cut"): achain.append(f"[{alast}][a{i}]concat=n=2:v=0:a=1[{lab}]")
        else: achain.append(f"[{alast}][a{i}]acrossfade=d={xf:.4f}[{lab}]")
        alast = lab
    mfade = sb.get("musicFadeOut", 2.0)
    mix = (f"[{music}:a]aresample=48000,aformat=channel_layouts=stereo,atrim=0:{total:.4f},asetpts=PTS-STARTPTS,"
           f"volume={sb.get('musicVolume', 1.0)},afade=t=in:d=0.3,afade=t=out:st={total - mfade:.4f}:d={mfade}[m];"
           f"[{alast}][m]amix=inputs=2:normalize=0,loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000[aout]")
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
    # Prévia pro player do VS Code (o Chromium dele não toca AAC): mesmo vídeo, áudio Opus. O final da Steam é o AAC.
    preview = os.path.splitext(out)[0] + "-previa-vscode.mp4"
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", out, "-c:v", "copy", "-c:a", "libopus", "-b:a", "192k", preview], check=True)
    print("prévia (VS Code):", preview)

if __name__ == "__main__":
    main(sys.argv[1])
