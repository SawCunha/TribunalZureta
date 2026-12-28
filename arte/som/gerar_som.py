#!/usr/bin/env python3
"""Compõe a trilha e os efeitos no SoundCraft (soundcraft-cli) e grava os WAV na Unity.

Cada instrumento é o Sampler do SoundCraft com uma nota gravada do FluidR3 GM (licença MIT).
As sessões .scraft ficam ao lado deste arquivo e abrem no SoundCraft para editar."""
import json, random, re, shutil, struct, subprocess, sys
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
AMOSTRAS = AQUI / "amostras"
UNITY = AQUI.parents[1] / "jogo/Assets/TribunalZureta/Jogo/Menu/Som"
SF2 = "/usr/share/sounds/sf2/FluidR3_GM.sf2"
PPQ = 960

# nome: (programa GM ou None para bateria, nota gravada, segundos)
INSTRUMENTOS = {
    "tuba": (58, 38, 2.5), "pizz-grave": (45, 50, 1.5), "pizz-agudo": (45, 65, 1.2), "fagote": (70, 53, 3), "clarinete": (71, 74, 3),
    "xilofone": (13, 79, 1.2), "orgao": (19, 57, 4), "timpano": (47, 45, 2.5),
    "bloco-agudo": (None, 76, .6), "bloco-grave": (None, 77, .6), "bumbo": (None, 35, 1.2), "caixa": (None, 38, .8), "prato": (None, 49, 2.5),
    "vozes": (53, 62, 3), "aplauso": (126, 60, 3.5),
    "triangulo": (None, 81, 1.5), "maraca": (None, 70, .4), "cuica": (None, 79, .8), "cuica-curta": (None, 78, .5), "vibraslap": (None, 58, 2),
}


def rodar(*a):
    r = subprocess.run([str(x) for x in a], capture_output=True, text=True)
    if r.returncode:
        sys.exit(f"{a[0]} falhou: {(r.stderr or r.stdout)[-800:]}")
    return r.stdout + r.stderr


def gravar_amostras():
    AMOSTRAS.mkdir(exist_ok=True)
    for nome, (prog, nota, seg) in INSTRUMENTOS.items():
        destino = AMOSTRAS / f"{nome}.wav"
        if destino.exists():
            continue
        canal = 9 if prog is None else 0
        ticks = int(seg * 960)                       # 120 bpm, 480 por batida
        var = lambda n: bytes([0x80 | n >> 7, n & 127]) if n > 127 else bytes([n])
        ev = (b"" if prog is None else b"\x00" + bytes([0xC0, prog])) + b"\x00" + bytes([0x90 | canal, nota, 112]) + var(ticks) + bytes([0x80 | canal, nota, 0]) + b"\x00\xff\x2f\x00"
        mid = AMOSTRAS / "nota.mid"
        mid.write_bytes(b"MThd" + struct.pack(">IHHH", 6, 0, 1, 480) + b"MTrk" + struct.pack(">I", len(ev)) + ev)
        rodar("fluidsynth", "-ni", "-q", "-R", 0, "-C", 0, "-g", 0.8, "-r", 48000, "-F", AMOSTRAS / "bruto.wav", SF2, mid)
        rodar("ffmpeg", "-v", "error", "-y", "-i", AMOSTRAS / "bruto.wav", "-t", seg + .3, "-af", f"silenceremove=start_periods=1:start_threshold=-60dB,afade=t=out:st={seg}:d=0.3", "-ar", 48000, destino)
    for f in ("nota.mid", "bruto.wav"):
        (AMOSTRAS / f).unlink(missing_ok=True)


class Sessao:
    """Notas em batidas: (instrumento, altura, início, duração, força)."""
    def __init__(self, nome, bpm, batidas):
        self.nome, self.bpm, self.batidas, self.notas, self.mesa = nome, bpm, batidas, {}, {}

    def nota(self, inst, altura, ini, dur=.45, forca=90):
        self.notas.setdefault(inst, []).append((altura, ini, dur, forca))

    def batuque(self, inst, ini, forca=90):
        self.nota(inst, 60, ini, .4, forca)

    def bounce(self, destino, mestre_db, inicio=0, fim=None, sala=18, decay=1.1):
        nomes = list(self.notas)
        seg = self.batidas * 60 / self.bpm
        cmds = [("session.new", {"name": self.nome, "sample_rate": 48000}), ("event.tempo", {"bpm": self.bpm}),
                ("track.new", {"rows": [{"kind": "instrument", "format": "stereo", "name": n, "timebase": "ticks"} for n in nomes] + [{"kind": "master", "format": "stereo", "name": "Mestre"}]})]
        for n in nomes:
            prog, raiz, _ = INSTRUMENTOS[n]
            sustenta = n in ("fagote", "clarinete", "tuba", "orgao", "vozes")
            par = {"root_note": raiz if prog is not None else 60, "key_track": 1 if prog is not None else 0, "velocity": 85,
                   "play_mode": 0 if sustenta else 1, "release": 90 if sustenta else 400, "attack": 4 if n == "clarinete" else 1}
            cmds.append(("mix.sampler_load", {"track": n, "path": str(AMOSTRAS / f"{n}.wav"), "params": par}))
            db, pan = self.mesa.get(n, (0, 0))
            cmds += [("mix.volume", {"tracks": [n], "db": db}), ("mix.pan", {"tracks": [n], "index": 0, "pan": max(-1, pan - .6)}), ("mix.pan", {"tracks": [n], "index": 1, "pan": min(1, pan + .6)})]
        primeiro = 2 * len(nomes) + 2                # os ids dos clipes seguem os das pistas e das amostras
        for k, n in enumerate(nomes):
            cmds.append(("midi.new_clip", {"track": n, "start": 0, "length": round(seg * 48000)}))  # número é em amostras
            for altura, ini, dur, forca in sorted(self.notas[n], key=lambda x: x[1]):
                cmds.append(("midi.note_add", {"clip": primeiro + k, "pitch": altura, "start_ticks": round(ini * PPQ), "length_ticks": max(30, round(dur * PPQ)), "velocity": max(1, min(127, round(forca)))}))
        cmds += [("mix.insert", {"track": "Mestre", "slot": 0, "plugin": "room_reverb", "params": {"mix": sala, "decay": decay, "size": 45, "low_cut": 180, "damping": 5000}}),
                 ("mix.insert", {"track": "Mestre", "slot": 1, "plugin": "gain", "params": {}}),
                 ("mix.insert", {"track": "Mestre", "slot": 2, "plugin": "maximizer", "params": {"threshold": 0, "ceiling": -1.5, "release": 80}}),
                 ("mix.volume", {"tracks": ["Mestre"], "db": mestre_db})]
        roteiro = AQUI / f"{self.nome}.txt"
        roteiro.write_text("\n".join(f"{c} {json.dumps(p)}" for c, p in cmds) + "\n")
        saida = rodar("soundcraft-cli", "script", roteiro, "--save", AQUI / f"{self.nome}.scraft", "--bounce", AQUI / destino.name, "--start", inicio, "--end", fim or seg)
        roteiro.unlink()
        shutil.move(AQUI / destino.name, destino)    # a Unity só vê o arquivo pronto
        clipes = [int(x) for x in re.findall(r'midi\.new_clip: \{"clip":(\d+)', saida)]
        if clipes and clipes != list(range(primeiro, primeiro + len(nomes))):
            sys.exit(f"Ids de clipe inesperados: {clipes}")


# ---------------------------------------------------------------- Música do menu: ré menor, 24 compassos em laço
def musica():
    s = Sessao("musica-menu", 112, 24 * 4 * 2 + 4)       # duas voltas: a segunda já traz a cauda da primeira
    s.mesa = {"tuba": (-7, 0), "pizz-grave": (-9, -.3), "pizz-agudo": (-9, .3), "fagote": (2, -.15), "clarinete": (-9.5, .2), "xilofone": (1, .35),
              "bloco-agudo": (-9, .4), "bloco-grave": (-7, -.4), "bumbo": (-5, 0), "triangulo": (-13, .3), "maraca": (-13, -.3), "cuica": (-12.5, .25), "cuica-curta": (-11, .25), "vibraslap": (-12, -.2)}
    Dm, A7, Gm, E7, F, C7, Bb = (62, 65, 69), (61, 64, 67), (62, 67, 70), (62, 64, 68), (60, 65, 69), (60, 64, 70), (62, 65, 70)
    acordes = [Dm, Dm, A7, A7, Gm, Dm, (E7, A7), Dm, F, C7, F, A7, Bb, Dm, E7, A7]
    baixo = [(38, 45), (38, 33), (45, 40), (33, 40), (43, 38), (38, 45), (40, 45), (38, 38), (41, 36), (36, 43), (41, 36), (33, 40), (34, 41), (38, 45), (40, 35), (33, 45)]
    A = [[(0, 50, .4), (.5, 49, .4), (1, 50, .4), (2, 57, .4), (2.5, 56, .4), (3, 57, .4)],
         [(0, 53, .4), (.5, 52, .4), (1, 53, .4), (2, 50, .9)],
         [(0, 52, .4), (.5, 51, .4), (1, 52, .4), (2, 61, .4), (2.5, 60, .4), (3, 61, .4)],
         [(0, 58, .4), (.5, 57, .4), (1, 55, .4), (1.5, 52, .4), (2, 49, .9)],
         [(0, 55, .4), (.5, 54, .4), (1, 55, .4), (2, 62, .4), (2.5, 61, .4), (3, 62, .4)],
         [(0, 57, .4), (.5, 56, .4), (1, 57, .4), (2, 53, .9)],
         [(0, 52, .4), (.5, 56, .4), (1, 59, .4), (1.5, 62, .4), (2, 61, .4), (2.5, 57, .4), (3, 55, .4), (3.5, 52, .4)],
         [(0, 50, .3), (1, 57, .3), (2, 50, .3)]]
    B = [[(0, 72, .95), (1, 69, .4), (1.5, 72, .4), (2, 77, 1.4), (3.5, 76, .4)], [(0, 74, .4), (.5, 72, .4), (1, 70, .4), (1.5, 67, .4), (2, 64, .9), (3, 67, .9)],
         [(0, 69, .95), (1, 65, .4), (1.5, 69, .4), (2, 72, 1.9)], [(0, 73, .4), (.5, 74, .4), (1, 76, .9), (2, 79, .4), (2.5, 77, .4), (3, 76, .9)],
         [(0, 77, .95), (1, 74, .4), (1.5, 77, .4), (2, 82, 1.4), (3.5, 81, .4)], [(0, 80, .4), (.5, 81, .4), (1, 77, .9), (2, 74, 1.9)],
         [(0, 76, .4), (.5, 74, .4), (1, 71, .4), (1.5, 68, .4), (2, 76, .4), (2.5, 74, .4), (3, 71, .4), (3.5, 68, .4)], [(0, 69, .4), (1, 67, .4), (2, 64, .4), (3, 61, .4)]]
    for volta in range(2):
        for c in range(24):
            t0, parte, h = (volta * 24 + c) * 4, c // 8, c % 16        # o terceiro trecho repete a harmonia do primeiro
            r, q = baixo[h]
            para = c % 8 == 7 and parte != 1                           # breque cômico no fim da frase
            s.nota("tuba", r, t0, .55, 96)
            s.nota("tuba", q, t0 + 2, .5, 84)
            s.batuque("bumbo", t0, 78)
            for b in (1, 3):
                if para and b == 3: continue
                ac = acordes[h]
                ac = ac if isinstance(ac[0], int) else ac[b // 2]
                for k, n in enumerate(ac):
                    s.nota("pizz-grave" if k == 0 else "pizz-agudo", n - (12 if k == 0 else 0), t0 + b + k * .012, .4, 82 - 6 * (b == 3))
            if para:
                s.batuque("cuica" if parte == 0 else "cuica-curta", t0 + 3, 100)
                s.batuque("vibraslap", t0 + 3.5, 78)
            else:
                s.batuque("bloco-agudo", t0 + 1.5, 70)
                s.batuque("bloco-grave", t0 + 3.5, 78)
            if parte:
                for k in range(8): s.batuque("maraca", t0 + k / 2, 88 if k % 2 else 56)
            if parte == 1:
                s.batuque("triangulo", t0 + 3, 72)
                for ini, n, d in B[c % 8]: s.nota("clarinete", n, t0 + ini, d, 88)
                s.nota("fagote", r + 12, t0, 1.6, 58)
            else:
                for ini, n, d in A[c % 8]: s.nota("fagote", n, t0 + ini, d, 98 if ini == 0 else 86)
            if parte == 2:                                             # o xilofone imita o fagote, uma oitava e meia acima
                for ini, n, d in A[c % 8]: s.nota("xilofone", n + 24, t0 + ini, d, 84)
                s.nota("clarinete", acordes[h][2] if isinstance(acordes[h][0], int) else 71, t0, 1.8, 46)
    for k in range(12):                                                # o martelo do menu bate aqui (MenuInicial.cs)
        for b in (14, 15): s.batuque("bloco-grave", k * 16 + b, 120)
    volta = 24 * 4 * 60 / 112
    s.bounce(UNITY / "musica-menu.wav", MESTRE["musica-menu"], volta, volta * 2)


# ---------------------------------------------------------------- Som da abertura: segundos = quadros / 60 da animação (o vídeo do jogo tem 30, com os mesmos tempos)
def abertura():
    s = Sessao("abertura", 60, 6)
    s.mesa = {"orgao": (-12, 0), "timpano": (-1, 0), "tuba": (-3, 0), "bumbo": (3, 0), "caixa": (-3, 0), "prato": (-4, .1), "bloco-grave": (0, .2), "xilofone": (1, .1),
              "cuica": (-8, .2), "cuica-curta": (-6, -.2), "pizz-agudo": (-7, 0), "pizz-grave": (-4, 0), "vibraslap": (-6, .3), "triangulo": (-12, 0), "fagote": (2, .3)}
    for n in (38, 45, 50, 53, 57): s.nota("orgao", n, .3, 1.3, 84)                       # TRIBUNAL surge, solene
    s.nota("timpano", 38, .3, 1, 70)
    for k, n in enumerate((41, 40, 38)): s.nota("fagote", n + 12, .95 + k * .13, .11, 92)  # o martelo chega de má vontade
    for k in range(9): s.nota("timpano", 45, 1.4 + k * .042, .04, 36 + k * 8)            # ergue o braço
    bate = 108 / 60
    for inst in ("bumbo", "bloco-grave", "caixa", "prato"): s.batuque(inst, bate, 124)
    s.nota("timpano", 38, bate, 1.5, 120)
    s.nota("tuba", 26 + 12, bate, .5, 118)
    s.batuque("cuica", bate + .16, 112)                                                  # a cabeça dele sai do lugar
    s.batuque("cuica-curta", bate + .42, 104)
    for k, n in enumerate((74, 77, 80, 81, 85, 86)): s.nota("xilofone", n, bate + (6 + 14 + k * 4) / 60, .3, 100 + k * 4)   # cada letra que chega
    for k, n in enumerate((74, 70, 79)): s.nota("pizz-agudo", n, bate + (44, 54, 62)[k] / 60 + .06, .3, 108)                # o público aparece
    fim = 3.1
    for n in (62, 66, 69): s.nota("pizz-agudo", n, fim, .4, 110)
    s.nota("pizz-grave", 50, fim, .4, 112); s.nota("tuba", 38, fim, .35, 112); s.nota("xilofone", 86, fim, .4, 104); s.batuque("bumbo", fim, 90)
    s.batuque("vibraslap", fim + .18, 84)
    s.bounce(UNITY / "abertura.wav", MESTRE["abertura"], 0, 5, sala=22, decay=1.4)


def efeitos():
    for nome, dur, toques in (("foco", .35, [("bloco-agudo", 0, 82)]),
                              ("confirmar", .7, [("bloco-grave", 0, 118), ("bumbo", 0, 84), ("bloco-grave", .13, 100), ("bumbo", .13, 62)]),
                              ("voltar", .6, [("bloco-agudo", 0, 96), ("bloco-grave", .09, 92)])):
        s = Sessao(f"efeito-{nome}", 60, 2)
        s.mesa = {"bloco-agudo": (-3, 0), "bloco-grave": (-2, 0), "bumbo": (-4, 0)}
        for inst, t, f in toques: s.batuque(inst, t, f)
        s.bounce(UNITY / f"{nome}.wav", MESTRE[nome], 0, dur, sala=8, decay=.4)


# ---------------------------------------------------------------- Cenas do tribunal: abertura da sessão e desfechos
def cenas():
    s = Sessao("sessao", 60, 5)                                                          # todos de pé, e um tropeço no fim
    s.mesa = {"timpano": (-3, 0), "tuba": (-4, 0), "fagote": (-3, .2), "prato": (-10, .1), "pizz-agudo": (-6, -.1), "bloco-agudo": (-6, .3)}
    for k in range(10): s.nota("timpano", 45, k * .06, .05, 40 + k * 7)
    s.nota("timpano", 38, .62, 1.2, 116); s.batuque("prato", .62, 84)
    for k, n in enumerate((38, 41, 45, 50)): s.nota("tuba", n, .62 + k * .3, .26, 104); s.nota("fagote", n + 12, .62 + k * .3, .26, 88)
    for k, n in enumerate((74, 73, 74)): s.nota("pizz-agudo", n, 1.9 + k * .16, .2, 92)
    s.batuque("bloco-agudo", 2.5, 90)
    s.bounce(UNITY / "sessao.wav", MESTRE["sessao"], 0, 3.4, sala=22)
    s = Sessao("vitoria", 60, 5)
    s.mesa = {"xilofone": (0, .1), "clarinete": (-6, -.2), "tuba": (-4, 0), "bumbo": (-2, 0), "caixa": (-6, 0), "prato": (-8, .1), "pizz-agudo": (-7, 0), "triangulo": (-12, .3), "cuica-curta": (-8, -.2)}
    for k, (n, t) in enumerate(((74, 0), (78, .16), (81, .32), (86, .48), (81, .72), (86, .88))):
        s.nota("xilofone", n, t, .3, 100 + k * 4); s.nota("clarinete", n, t, .15 if k < 5 else .9, 88)
    for t, n in ((0, 38), (.48, 45), (.88, 38)): s.nota("tuba", n, t, .3, 110); s.batuque("bumbo", t, 96)
    for n in (62, 66, 69, 74): s.nota("pizz-agudo", n, .88, .5, 100)
    s.batuque("caixa", .72, 92); s.batuque("prato", .88, 96); s.batuque("triangulo", .88, 90)
    s.batuque("cuica-curta", 1.5, 100); s.batuque("cuica-curta", 1.66, 108)
    s.bounce(UNITY / "vitoria.wav", MESTRE["vitoria"], 0, 3, sala=20)
    s = Sessao("derrota", 60, 6)
    s.mesa = {"fagote": (0, .1), "tuba": (-3, 0), "timpano": (-4, 0), "vibraslap": (-7, .3), "cuica": (-7, -.2), "bumbo": (-3, 0)}
    for k, n in enumerate((53, 52, 51)): s.nota("fagote", n, k * .42, .36, 100); s.nota("tuba", n - 12, k * .42, .36, 100)
    s.nota("fagote", 50, 1.26, 1.1, 104); s.nota("tuba", 38, 1.26, 1.1, 108); s.nota("timpano", 38, 1.26, 1, 104)
    s.batuque("cuica", 2.4, 104); s.batuque("bumbo", 2.75, 100); s.batuque("vibraslap", 2.75, 84)
    s.bounce(UNITY / "derrota.wav", MESTRE["derrota"], 0, 4.4, sala=20)


def medalha():                                                                           # cai na mesa, quica e brilha; várias seguidas não embolam
    s = Sessao("medalha", 60, 2)
    s.mesa = {"bloco-grave": (-4, 0), "bloco-agudo": (-7, .1), "bumbo": (-5, 0), "triangulo": (-9, .25), "xilofone": (-2, -.1)}
    s.batuque("bloco-grave", 0, 112); s.batuque("bumbo", 0, 90); s.batuque("bloco-agudo", .15, 84); s.batuque("bloco-agudo", .23, 60)
    for n, t in ((81, .02), (86, .12), (90, .22)): s.nota("xilofone", n, t, .3, 104)
    s.batuque("triangulo", .24, 84)
    s.bounce(UNITY / "medalha.wav", 4, 0, 1.1, sala=14, decay=.7)


def plateia():
    s = Sessao("plateia-ooh", 60, 3)                                                     # sobe de susto, segura e desce, com cada um atrasado
    s.mesa = {"vozes": (0, 0), "fagote": (-14, .2)}
    for k, (ini, base) in enumerate(((0, 57), (.03, 62), (.05, 53), (.08, 65), (.06, 60))):
        for passo, (t, d, sobe) in enumerate(((0, .13, 0), (.11, .13, 2), (.22, .5, 4), (.7, .16, 2), (.84, .3, -1))):
            s.nota("vozes", base + sobe, ini + t, d, (74, 88, 106, 84, 62)[passo] - 3 * k)
    s.nota("fagote", 45, .22, .5, 70)
    s.bounce(UNITY / "plateia-ooh.wav", MESTRE["plateia-ooh"], 0, 1.6, sala=26, decay=.9)


# ---------------------------------------------------------------- Tribunal (item 20 da 1.1.0): martelos, música do julgamento e plateia
def enxugar(arquivo, taxa=44100, inicio=0, segundos=None, filtro="anull"):
    """16 bits e taxa menor: ocupa de um terço a metade. O corte vem depois da troca de taxa, para o laço emendar sem estalo."""
    corte = f",atrim=start_sample={round(inicio * taxa)}:end_sample={round((inicio + segundos) * taxa)}" if segundos else ""
    pronto = AQUI / f"enxuto-{arquivo.name}"
    rodar("ffmpeg", "-v", "error", "-y", "-i", arquivo, "-af", f"{filtro},aresample={taxa}{corte}", "-c:a", "pcm_s16le", pronto)
    shutil.move(pronto, arquivo)


def martelos():
    """Fraco pede ordem, médio marca a boa jogada, forte dá a sentença. Mudam o corpo, o grave e a sala, não só o volume."""
    for nome, dur, sala, decay, toques in (
            ("fraco", .5, 8, .4, [("bloco-agudo", 60, 0, 74), ("pizz-agudo", 74, 0, 50)]),
            ("medio", .9, 14, .7, [("bloco-grave", 60, 0, 118), ("bumbo", 60, 0, 96), ("timpano", 50, 0, 66)]),
            ("forte", 1.8, 30, 1.7, [("caixa", 60, 0, 104), ("bloco-grave", 60, 0, 127), ("bumbo", 60, 0, 127), ("timpano", 36, 0, 124), ("tuba", 26, 0, 96), ("bumbo", 60, .05, 90)])):
        s = Sessao(f"martelo-{nome}", 60, 3)
        s.mesa = {"bloco-agudo": (-4, 0), "bloco-grave": (-1, 0), "bumbo": (-1, 0), "timpano": (-3, 0), "caixa": (-9, 0), "tuba": (-7, 0), "pizz-agudo": (-9, 0)}
        for inst, nota, t, f in toques: s.nota(inst, nota, t, .4 if nome != "forte" else 1.1, f)
        s.bounce(UNITY / f"martelo-{nome}.wav", MESTRE[f"martelo-{nome}"], 0, dur, sala=sala, decay=decay)
        enxugar(UNITY / f"martelo-{nome}.wav")


BPM_DO_JULGAMENTO, COMPASSOS_DO_JULGAMENTO = 80, 16                # 48 s redondos: o laço fecha numa amostra inteira


def julgamento():
    """Duas versões da mesma música, com o mesmo tamanho e a mesma harmonia: o jogo toca as duas juntas e passa de uma para a outra."""
    Dm, Gm, Bb, A7, C7, F, E7 = (62, 65, 69), (62, 67, 70), (62, 65, 70), (61, 64, 67), (60, 64, 70), (60, 65, 69), (62, 64, 68)
    acordes = [Dm, Dm, Gm, Dm, Bb, A7, Dm, Dm, Gm, C7, F, Bb, Gm, E7, A7, A7]
    baixo = [38, 38, 43, 38, 46, 45, 38, 38, 43, 36, 41, 46, 43, 40, 45, 33]
    # Fagote e clarinete se revezam, com muito espaço: por cima vai a voz de alguém.
    canto = {0: [("fagote", 0, 50, .8), ("fagote", 1, 53, .8), ("fagote", 2, 52, 1.6)], 2: [("fagote", 0, 55, .8), ("fagote", 1, 58, .8), ("fagote", 2, 57, 1.6)],
             5: [("clarinete", 1, 64, .8), ("clarinete", 2, 61, 1.6)], 6: [("clarinete", 0, 62, 2.4)], 9: [("fagote", 0, 52, .8), ("fagote", 1, 55, .8), ("fagote", 2, 58, 1.6)],
             10: [("fagote", 0, 57, 2.4)], 13: [("clarinete", 1, 64, .8), ("clarinete", 2, 68, 1.6)], 14: [("clarinete", 0, 67, 1.6), ("clarinete", 2, 64, 1.6)]}
    batidas = COMPASSOS_DO_JULGAMENTO * 4
    volta = batidas * 60 / BPM_DO_JULGAMENTO
    for nome in ("calma", "tensa"):
        tensa = nome == "tensa"
        s = Sessao(f"musica-julgamento-{nome}", BPM_DO_JULGAMENTO, batidas * 2 + 8)    # duas voltas: a segunda já traz a cauda da primeira
        s.mesa = {"pizz-grave": (-4, -.15), "pizz-agudo": (-12, .3), "fagote": (-6, -.2), "clarinete": (-15, .25), "bloco-agudo": (-20, .4), "bloco-grave": (-19, -.4),
                  "orgao": (-21, 0), "timpano": (-6, 0), "maraca": (-19, -.3), "tuba": (-7, 0), "vibraslap": (-18, .3)}
        for n in range(2):
            for c in range(COMPASSOS_DO_JULGAMENTO):
                t0, r, ac = (n * COMPASSOS_DO_JULGAMENTO + c) * 4, baixo[c], acordes[c]
                if tensa:
                    s.nota("timpano", r if r >= 38 else r + 12, t0, .3, 92); s.nota("timpano", r if r >= 38 else r + 12, t0 + .5, .3, 64)     # coração
                    s.nota("timpano", r if r >= 38 else r + 12, t0 + 2, .3, 84); s.nota("timpano", r if r >= 38 else r + 12, t0 + 2.5, .3, 58)
                    for k in range(8):                                 # meio tom acima e volta: ninguém para quieto
                        s.nota("pizz-grave", r + 12 + (1 if k in (3, 7) else 0), t0 + k / 2, .4, 84 if k % 4 == 0 else 66)
                        s.batuque("maraca", t0 + k / 2, 80 if k % 2 else 50)
                    for k in range(4): s.batuque("bloco-agudo" if k % 2 == 0 else "bloco-grave", t0 + k, 86)
                    for nota in (r + 12, ac[0], ac[0] + 1 if c % 4 == 3 else ac[1]): s.nota("orgao", nota, t0, 3.9, 78)
                    s.nota("tuba", r, t0, 1.4, 74)
                    if c % 8 == 7: s.batuque("vibraslap", t0 + 3, 70)
                else:
                    s.nota("pizz-grave", r + 12 if r < 38 else r, t0, .8, 88)
                    s.nota("pizz-grave", (r + 12 if r < 38 else r) + 7, t0 + 2, .8, 72)
                    for k, nota in enumerate(ac): s.nota("pizz-agudo", nota, t0 + 1 + k * .03, .5, 66); s.nota("pizz-agudo", nota, t0 + 3 + k * .03, .5, 58)
                    for k in (0, 2): s.batuque("bloco-agudo", t0 + k, 60); s.batuque("bloco-grave", t0 + k + 1, 56)     # o relógio da sala
                for inst, ini, nota, d in canto.get(c, []): s.nota(inst, nota, t0 + ini, d, 82 if tensa else 74)
        arquivo = UNITY / f"musica-julgamento-{nome}.wav"
        s.bounce(arquivo, MESTRE[f"musica-julgamento-{nome}"], volta - 1, volta * 2 + 1, sala=20, decay=1.2)
        enxugar(arquivo, 32000, 1, volta)


def recurso():
    s = Sessao("musica-recurso", 60, 8)                                # outro juiz sobe a escada, cheio de si, e pisa em falso
    s.mesa = {"tuba": (-3, 0), "fagote": (-3, .2), "clarinete": (-9, -.2), "timpano": (-4, 0), "caixa": (-14, .1), "pizz-agudo": (-6, .1), "cuica-curta": (-8, -.2), "prato": (-14, 0)}
    passo = .32
    for k, n in enumerate((41, 45, 48, 53, 50, 55, 57, 60)):
        s.nota("tuba", n - 12 if n > 50 else n, k * passo, .24, 92 + k * 3); s.nota("fagote", n + 5 if n < 50 else n, k * passo, .24, 84 + k * 3)
        for m in (0, .16): s.batuque("caixa", k * passo + m, 62 + k * 4)
    t = 8 * passo
    for n in (65, 69, 72): s.nota("clarinete", n, t, .9, 92)
    s.nota("tuba", 41, t, .9, 110); s.nota("fagote", 57, t, .9, 104); s.nota("timpano", 41, t, 1.2, 112); s.batuque("prato", t, 80)
    s.batuque("cuica-curta", t + 1.15, 104)
    for k, n in enumerate((72, 71, 69, 65)): s.nota("pizz-agudo", n, t + 1.4 + k * .13, .2, 100 - k * 6)
    s.nota("tuba", 41, t + 2.05, .3, 104); s.nota("timpano", 41, t + 2.05, .5, 90)
    s.bounce(UNITY / "musica-recurso.wav", MESTRE["musica-recurso"], 0, 5.6, sala=22, decay=1.2)
    enxugar(UNITY / "musica-recurso.wav")


def suprema():
    s = Sessao("musica-suprema", 60, 12)                               # solene demais para um pedido de desculpas
    s.mesa = {"orgao": (-9, 0), "vozes": (-6, 0), "timpano": (-3, 0), "tuba": (-7, 0), "prato": (-13, 0), "cuica": (-10, .2), "bloco-agudo": (-8, 0)}
    for k, (acorde, grave) in enumerate((((62, 65, 69), 38), ((61, 65, 68), 37), ((60, 63, 69), 36), ((61, 64, 67), 33))):
        t, d = k * 1.7, 1.62 if k < 3 else 2.3
        for n in acorde: s.nota("orgao", n, t, d, 96); s.nota("vozes", n, t + .1, d - .15, 70)
        s.nota("orgao", grave + 12, t, d, 100); s.nota("tuba", grave, t, d * .8, 88); s.nota("timpano", grave + 12 if grave < 38 else grave, t, 1, 104)
    s.batuque("prato", 0, 78)
    for k in range(12): s.nota("timpano", 45, 6.3 + k * .07, .06, 40 + k * 5)
    s.batuque("bloco-agudo", 7.75, 88); s.batuque("cuica", 7.95, 96)   # alguém não aguentou ficar sério
    s.bounce(UNITY / "musica-suprema.wav", MESTRE["musica-suprema"], 0, 9.2, sala=34, decay=2.2)
    enxugar(UNITY / "musica-suprema.wav")


def sala():
    """O que a plateia faz além do "Ooooh": cochicha, ri e aplaude."""
    sorte = random.Random(20)                                          # sempre o mesmo sorteio: o arquivo não muda à toa
    s = Sessao("plateia-murmurio", 60, 4)
    s.mesa = {"vozes": (0, 0), "fagote": (-10, .3)}
    for quem in range(9):
        t, base = sorte.uniform(0, .5), 43 + quem * 2.2
        while t < 2.4:
            d, forma = sorte.uniform(.07, .19), min(1, t / .5, (2.6 - t) / .7)
            s.nota("vozes" if quem % 4 else "fagote", round(base + sorte.choice((-2, 0, 0, 1, 3))), t, d, 34 + 44 * max(0, forma) + sorte.uniform(-6, 6))
            t += d + sorte.choice((.02, .04, .16))
    s.bounce(UNITY / "plateia-murmurio.wav", MESTRE["plateia-murmurio"], 0, 3, sala=24, decay=.8)
    enxugar(UNITY / "plateia-murmurio.wav", 32000, filtro="lowpass=f=1600,afade=t=out:st=2.5:d=0.5")

    s = Sessao("plateia-riso", 60, 4)
    s.mesa = {"vozes": (0, 0), "cuica-curta": (-20, .2), "fagote": (-13, -.3)}
    for quem, (ini, base, ritmo, vezes) in enumerate(((0, 69, .135, 8), (.06, 64, .15, 8), (.13, 60, .165, 7), (.2, 72, .125, 9), (.32, 57, .18, 6), (.4, 66, .14, 7))):
        for k in range(vezes):                                         # "ha-ha-ha": curto, igual e caindo
            s.nota("vozes", round(base + 3 - k * .7), ini + k * ritmo, ritmo * .5, max(30, 104 - k * 8 - quem * 4))
            if quem == 4: s.nota("fagote", round(base - 7 - k * .5), ini + k * ritmo, ritmo * .45, 80 - k * 6)
    s.batuque("cuica-curta", 1.35, 70)
    s.bounce(UNITY / "plateia-riso.wav", MESTRE["plateia-riso"], 0, 2, sala=22, decay=.8)
    enxugar(UNITY / "plateia-riso.wav", 32000)

    s = Sessao("plateia-aplauso", 60, 5)
    s.mesa = {"aplauso": (0, 0), "vozes": (-13, 0)}
    s.nota("aplauso", 60, 0, 3.4, 112); s.nota("aplauso", 63, .12, 3.2, 84); s.nota("aplauso", 57, .22, 3.1, 80)
    for n in (62, 66, 69, 74): s.nota("vozes", n, .1, .5, 84); s.nota("vozes", n + 3, .5, .4, 74)
    s.bounce(UNITY / "plateia-aplauso.wav", MESTRE["plateia-aplauso"], 0, 3.6, sala=16, decay=.8)
    enxugar(UNITY / "plateia-aplauso.wav", filtro="afade=t=out:st=2.2:d=1.4")


MESTRE = {"plateia-ooh": -7, "musica-menu": -3, "abertura": -1, "foco": 0, "confirmar": 0, "voltar": 0, "sessao": 4, "vitoria": 1, "derrota": 2,    # dB no volume geral
          "martelo-fraco": 2, "martelo-medio": 0, "martelo-forte": 0, "musica-julgamento-calma": 0, "musica-julgamento-tensa": -3, "musica-recurso": 0, "musica-suprema": 0,
          "plateia-murmurio": -5, "plateia-riso": -2, "plateia-aplauso": -7}

if __name__ == "__main__":
    UNITY.mkdir(parents=True, exist_ok=True)
    gravar_amostras()
    partes = {"musica": musica, "abertura": abertura, "efeitos": efeitos, "cenas": cenas, "plateia": plateia, "medalha": medalha,
              "martelos": martelos, "julgamento": julgamento, "recurso": recurso, "suprema": suprema, "sala": sala}
    for parte in sys.argv[1:] or partes: partes[parte]()    # o nome da parte como argumento, como `plateia`, compõe só ela
    for f in sorted(UNITY.glob("*.wav")):
        m = rodar("ffmpeg", "-hide_banner", "-nostats", "-i", f, "-af", "ebur128=peak=true:framelog=quiet", "-f", "null", "-")
        seg = re.search(r"Duration: ([\d:.]+)", m)[1]
        print(f"{f.name:28} {seg}  {re.search(r'I:\s+(-?[\d.]+|-inf|nan) LUFS', m)[1]} LUFS  pico {re.search(r'Peak:\s+(-?[\d.]+|-inf) dBFS', m)[1]} dB")
