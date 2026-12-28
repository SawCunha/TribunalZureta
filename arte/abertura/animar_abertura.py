#!/usr/bin/env python3
"""Monta abertura.anicraft com o anicraft-cli e exporta o vídeo. Rode gerar_svg.py antes.
Uso: animar_abertura.py [--sem-video | --so-webm]
--so-webm só converte de novo o abertura.mp4 que já existe para o vídeo do jogo."""
import json, math, random, subprocess, sys, tempfile
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
POS = json.loads((AQUI / "posicoes.json").read_text())
FPS, FIM, BATE = 60, 216, 108
FPS_DO_JOGO = 30                                     # o mesmo de RitmoDeQuadros.cs
VIDEO = AQUI / "abertura.mp4"


def gravar_webm():
    """VP8: o formato que a Unity toca tanto no Windows quanto no Linux.
    Fica só com os quadros pares: a animação continua feita em 60, e a duração e a hora da batida, que o som segue, não mudam."""
    webm = AQUI.parents[1] / "jogo/Assets/TribunalZureta/Jogo/Menu/Arte/abertura.webm"
    passo = FPS // FPS_DO_JOGO
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", VIDEO, "-an", "-vf", f"select='not(mod(n,{passo}))',setpts=N/{FPS_DO_JOGO}/TB", "-r", str(FPS_DO_JOGO),
                    "-c:v", "libvpx", "-b:v", "9M", "-crf", "8", "-qmin", "2", "-qmax", "30",
                    "-cpu-used", "2", "-threads", "4", "-auto-alt-ref", "0", "-pix_fmt", "yuv420p", webm], check=True)
    print("gravado", webm)


if "--so-webm" in sys.argv:
    gravar_webm()
    sys.exit()
TMP = Path(tempfile.mkdtemp())


def cli(*a):
    r = subprocess.run(["anicraft-cli", *map(str, a)], capture_output=True, text=True)
    if r.returncode:
        sys.exit(f"anicraft-cli {a[0]}: {r.stderr or r.stdout}")
    return r.stdout


# ---- Camadas, de trás para a frente: (nome, svg, posição) ----
cx, cy, w, h, giro = POS["martelo"]
BRACO = h / 2 - 20                                   # do centro do martelo à ponta do cabo
def no_arco(ang):                                    # centro do martelo girando em volta da ponta do cabo
    a = math.radians(ang)
    return PIVO[0] + BRACO * math.sin(a), PIVO[1] - BRACO * math.cos(a)
PIVO = (cx - BRACO * math.sin(math.radians(giro)), cy + BRACO * math.cos(math.radians(giro)))
GOLPE = -58
IMPACTO = (no_arco(GOLPE)[0] - 150, no_arco(GOLPE)[1] - 60)

(AQUI / "svg/branco.svg").write_text('<svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080"><rect width="1920" height="1080" fill="#FFF1D0"/></svg>')
(AQUI / "svg/preto.svg").write_text('<svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080"><rect width="1920" height="1080" fill="#1F0A1C"/></svg>')

camadas = [(n, n, POS[n][:2]) for n in ("fundo", "raios", "vulto-0", "vulto-1", "vulto-2", "cortina-esq", "cortina-dir", "balcao")]
N_ESTRELAS = 14
camadas += [(f"estrela{k}", ("estrela-ouro", "estrela-menta", "estrela-creme")[k % 3], IMPACTO) for k in range(N_ESTRELAS)]
camadas += [("tribunal", "tribunal", POS["tribunal"][:2])] + [(f"zureta-{i}", f"zureta-{i}", POS[f"zureta-{i}"][:2]) for i in range(6)]
camadas += [("martelo-serio", "martelo-serio", (cx, cy)), ("martelo-zureta", "martelo-zureta", (cx, cy))]
camadas += [("branco", "branco", (960, 540)), ("preto", "preto", (960, 540))]

# ---- Pistas: {camada: [(quadro, {propriedade: valor}, suavização até o próximo)]}. x e y são deslocamentos. ----
P = {}
P["preto"] = [(0, {"alpha": 100}, "Linear"), (34, {"alpha": 0}, "Linear")]
P["branco"] = [(0, {"alpha": 0}, "Linear"), (BATE - 1, {"alpha": 0}, "Linear"), (BATE, {"alpha": 45}, "QuadOut"), (BATE + 12, {"alpha": 0}, "Linear")]
P["raios"] = [(0, {"alpha": 0, "rotation": -30}, "Linear"), (BATE, {"alpha": 0, "rotation": -30}, "QuadOut"), (BATE + 10, {"alpha": 100}, "Linear"), (FIM - 8, {"rotation": 0}, "Linear")]
P["tribunal"] = [(0, {"y": 190, "alpha": 0}, "Linear"), (18, {"y": 190, "alpha": 0}, "QuadOut"), (50, {"y": 170, "alpha": 100}, "Linear"),
                 (BATE, {"y": 170, "scale_x": 100, "scale_y": 100, "rotation": 0}, "QuadOut"), (BATE + 3, {"y": 200, "scale_x": 112, "scale_y": 72, "rotation": 3}, "QuadOut"),
                 (BATE + 14, {"y": -26, "scale_x": 94, "scale_y": 110, "rotation": -3}, "QuadInOut"), (BATE + 24, {"y": 6, "scale_x": 103, "scale_y": 95, "rotation": 1}, "QuadInOut"),
                 (BATE + 32, {"y": 0, "scale_x": 100, "scale_y": 100, "rotation": 0}, "Linear")]
for i in range(6):
    x, y = POS[f"zureta-{i}"][:2]
    t, lado = BATE + 6 + (5 - i) * 4, 1 if i % 2 else -1     # nasce do golpe: a letra mais perto sai primeiro
    P[f"zureta-{i}"] = [(0, {"x": IMPACTO[0] - x, "y": IMPACTO[1] - y, "scale_x": 5, "scale_y": 5, "rotation": lado * 200, "alpha": 0}, "Linear"),
        (t - 1, {"x": IMPACTO[0] - x, "y": IMPACTO[1] - y, "scale_x": 5, "scale_y": 5, "rotation": lado * 200, "alpha": 0}, "Linear"), (t, {"alpha": 100}, "Linear"),
        (t + 14, {"x": 0, "y": -46, "scale_x": 122, "scale_y": 122, "rotation": -lado * 12}, "QuadInOut"),
        (t + 22, {"y": 12, "scale_x": 108, "scale_y": 86, "rotation": lado * 5}, "QuadInOut"),
        (t + 30, {"y": -6, "scale_x": 97, "scale_y": 105, "rotation": -lado * 2}, "QuadInOut"), (t + 38, {"y": 0, "scale_x": 100, "scale_y": 100, "rotation": 0}, "Linear")]
for i, (atraso, sobe) in enumerate([(44, 200), (54, 180), (62, 230)]):
    t = BATE + atraso
    P[f"vulto-{i}"] = [(0, {"y": sobe}, "Linear"), (t, {"y": sobe}, "QuadOut"), (t + 10, {"y": -18}, "QuadInOut"), (t + 18, {"y": 0}, "Linear")]
for n, forca in (("balcao", 16), ("cortina-esq", 10), ("cortina-dir", 10)):   # tremor do golpe
    P[n] = [(0, {"y": 0}, "Linear"), (BATE, {"y": 0}, "Linear")] + [(BATE + 3 * k, {"y": forca * (-1) ** k * (1 - k / 6)}, "Linear") for k in range(1, 7)]
sorteio = random.Random(7)
for k in range(N_ESTRELAS):
    a, dist, esc = 2 * math.pi * k / N_ESTRELAS + sorteio.uniform(-.2, .2), sorteio.uniform(420, 820), sorteio.uniform(55, 110)
    P[f"estrela{k}"] = [(0, {"x": 0, "y": 0, "alpha": 0, "scale_x": 20, "scale_y": 20, "rotation": 0}, "Linear"), (BATE - 1, {"x": 0, "y": 0, "alpha": 0, "scale_x": 20, "scale_y": 20, "rotation": 0}, "Linear"),
        (BATE, {"alpha": 100, "x": 0, "y": 0}, "QuadOut"), (BATE + 14, {"scale_x": esc, "scale_y": esc}, "Linear"), (BATE + 26, {"alpha": 100}, "Linear"),
        (BATE + 44, {"x": dist * math.cos(a), "y": dist * math.sin(a) + 90, "alpha": 0, "rotation": sorteio.choice((-1, 1)) * 260}, "Linear")]


def angulo(q):
    """Giro do martelo: entra, ergue o braço, bate, ricocheteia e assenta."""
    if q < 84: return 10
    if q < 98: return 10 + 44 * math.sin((q - 84) / 14 * math.pi / 2)
    if q < BATE: return 54 + (GOLPE - 54) * ((q - 98) / (BATE - 98)) ** 2
    t = (q - BATE) / 60
    return giro + (GOLPE - giro) * math.exp(-5.5 * t) * math.cos(17 * t)

for nome, visivel in (("martelo-serio", lambda q: q < BATE), ("martelo-zureta", lambda q: q >= BATE)):
    P[nome] = []
    for q in [0, 54] + list(range(56, 198, 2)) + [198]:
        ang = giro if q >= 196 else angulo(q)
        mx, my = no_arco(ang)
        entra = 1000 * max(0, 1 - max(0, q - 54) / 26) ** 3
        P[nome].append((q, {"x": mx - cx + entra, "y": my - cy, "rotation": ang}, "Linear"))
    P[nome] += [(0, {"alpha": 100 if visivel(0) else 0}, "Linear"), (BATE - 1, {"alpha": 100 if visivel(0) else 0}, "Linear"), (BATE, {"alpha": 100 if visivel(BATE) else 0}, "Linear")]

# ---- Fase 1: importar e descobrir o ponto de registro de cada peça ----
passos = [{"cmd": "doc.set_stage", "params": {"background": "#1F0A1C"}}]
for nome, arq, (x, y) in camadas:
    passos += [{"cmd": "timeline.goto", "params": {"frame": 0}}, {"cmd": "file.import", "params": {"path": str(AQUI / f"svg/{arq}.svg"), "cx": x, "cy": y}},
               {"cmd": "layer.rename", "params": {"name": nome}}, {"cmd": "modify.convert_to_symbol", "params": {"name": nome}}]
    if nome == camadas[0][0]:   # as camadas seguintes já nascem com a duração do filme
        passos.append({"cmd": "timeline.insert_frame", "params": {"frame": FIM - 1}})
    if nome in P:
        passos.append({"cmd": "timeline.create_motion_tween", "params": {"frame": 0}})
        passos.append({"cmd": "motion.info", "params": {"frame": 0}})
base, meio = TMP / "vazio.anicraft", TMP / "meio.anicraft"
cli("new", "--out", base, "--width", 1920, "--height", 1080, "--fps", FPS)
(TMP / "1.json").write_text(json.dumps(passos))
saida = cli("run", base, TMP / "1.json", "--save", meio)
resp = json.loads(saida[saida.index("[\n"):])
registro = {}
nomes = iter([n for n, *_ in camadas if n in P])
for r in resp:
    if isinstance(r, dict) and "tracks" in r:
        registro[next(nomes)] = (r["layer"], r["values"]["x"], r["values"]["y"])

# ---- Fase 2: quadros-chave e suavizações ----
passos = []
for nome, chaves in P.items():
    camada, bx, by = registro[nome]
    for q, props, _ in chaves:
        for p, v in props.items():
            v += {"x": bx, "y": by}.get(p, 0)
            passos.append({"cmd": "motion.set_key", "params": {"layer": camada, "frame": q, "property": p, "value": round(v, 3)}})
    for q, props, ease in chaves:
        if ease != "Linear":
            passos += [{"cmd": "motion.set_ease", "params": {"layer": camada, "frame": q, "property": p, "easing": ease}} for p in props
                       if any(q2 > q and p in props2 for q2, props2, _ in chaves)]
(TMP / "2.json").write_text(json.dumps(passos))
final = AQUI / "abertura.anicraft"
final.unlink(missing_ok=True)
cli("run", meio, TMP / "2.json", "--save", final)
print("gravado", final, len(passos), "chaves")
if "--sem-video" not in sys.argv:
    cli("export", final, "--format", "video", "--out", VIDEO, "--overwrite")
    print("gravado", VIDEO)
    gravar_webm()
