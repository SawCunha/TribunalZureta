"""Peças comuns: os móveis do tribunal e o mural onde se escolhe o caso."""
from traco import *

COURO, PASTA, PASTA_ESC, CORTICA, CORTICA_ESC = "#7A1C3A", "#EBC07A", "#CF9A50", "#C8925A", "#B37C47"
canto = lambda x, y: circ(x, y, 13, OURO, 7)


# ---- Tribunal ----
def cadeira():           # 440x540; o juiz senta na frente
    botoes = "".join(circ(x, y, 7, OURO, 5) for x, y in ((160, 210), (220, 180), (280, 210), (160, 300), (220, 270), (280, 300), (220, 360)))
    return (caixa(66, 130, 308, 420, 40, MADEIRA) + forma("M66 170 Q80 60 220 52 Q360 60 374 170 Z", MADEIRA_CLARA) + forma("M104 540 V196 Q110 116 220 108 Q330 116 336 196 V540 Z", COURO) + forma("M124 540 V204 Q130 138 220 130 Q236 130 250 134 Q160 150 156 230 V540 Z", CARMIM, 0) + botoes
        + circ(220, 56, 44, OURO) + olho_zureta(220, 56, 28) + circ(70, 132, 25, OURO) + circ(370, 132, 25, OURO) + caixa(20, 400, 74, 150, 24, MADEIRA) + caixa(346, 400, 74, 150, 24, MADEIRA) + caixa(12, 384, 92, 40, 20, CARMIM) + caixa(336, 384, 92, 40, 20, CARMIM))

def bancada():           # 900x440, com a balança torta e os 69 artigos
    painel = lambda x, w: caixa(x, 150, w, 220, 14, MADEIRA_ESC, 0) + caixa(x + 14, 164, w - 28, 192, 10, MADEIRA, 0) + linha(f"M{x + 26} 344 V176 H{x + w - 26}", 6, MADEIRA_CLARA)
    prato = lambda x, y: linha(f"M{x} {y - 58} L{x - 34} {y} M{x} {y - 58} L{x + 34} {y}", 5) + forma(f"M{x - 44} {y} H{x + 44} Q{x + 32} {y + 34} {x} {y + 34} Q{x - 32} {y + 34} {x - 44} {y} Z", OURO, 7)
    livro = lambda x, y, w, cor: caixa(x, y, w, 28, 6, cor, 7) + linha(f"M{x + 20} {y + 5} V{y + 23} M{x + w - 20} {y + 5} V{y + 23}", 5, OURO)
    return (livro(84, 40, 158, CARMIM) + livro(98, 12, 132, MENTA_ESC) + forma("M50 100 H850 L828 432 H72 Z", MADEIRA) + painel(104, 190) + painel(606, 190) + forma("M318 128 H582 L572 432 H328 Z", MADEIRA_CLARA) + circ(450, 262, 104, OURO) + circ(450, 262, 86, VINHO)
        + por(linha("M450 206 V322", 15) + linha("M450 206 V322", 5, OURO) + linha("M392 236 L508 192", 15) + linha("M392 236 L508 192", 5, OURO) + prato(392, 292) + prato(508, 250) + olho_zureta(450, 206, 21) + caixa(414, 316, 72, 17, 8, OURO, 6), 90, 54, .8)
        + caixa(20, 64, 860, 54, 18, MADEIRA_CLARA) + linha("M46 80 H854", 7, "#E09A5C") + linha("M66 412 H834", 13, TINTA) + linha("M70 412 H830", 5, OURO))

def palanque():          # 440x320, da testemunha
    return (forma("M44 60 H396 L380 316 H60 Z", MADEIRA) + "".join(caixa(x, 98, 80, 176, 12, MADEIRA_ESC, 0) + caixa(x + 12, 110, 56, 152, 8, MADEIRA, 0) for x in (80, 180, 280)) + caixa(14, 22, 412, 50, 18, MADEIRA_CLARA) + linha("M38 37 H402", 6, "#E09A5C") + canto(38, 48) + canto(402, 48)
        + linha("M330 28 Q338 -4 318 2", 0) + caixa(48, 284, 344, 32, 8, MADEIRA_ESC))

def mesa_provas():       # 460x290
    return (forma("M52 60 H408 L396 286 H352 L346 130 H114 L108 286 H64 Z", MADEIRA_ESC) + forma("M30 52 H430 V140 Q405 172 380 140 Q355 172 330 140 Q305 172 280 140 Q255 172 230 140 Q205 172 180 140 Q155 172 130 140 Q105 172 80 140 Q55 172 30 140 Z", MENTA_ESC)
        + linha("M36 120 H424", 6, OURO) + caixa(12, 24, 436, 44, 16, MENTA) + linha("M34 38 H426", 6, "#A6F0DA"))

def tapete():            # 1200x330
    return forma("M400 0 H800 L1190 330 H10 Z", CARMIM) + forma("M436 0 H456 L104 330 H62 Z M764 0 H744 L1096 330 H1138 Z", OURO, 0)

def bambolina():         # 1920x130
    return "".join(forma(f"M{x} -10 H{x + 160} V72 Q{x + 80} 156 {x} 72 Z", CARMIM if k % 2 else CARMIM_ESC, 8) for k, x in enumerate(range(0, 1920, 160))) + linha("M0 14 H1920", 24) + linha("M0 14 H1920", 10, OURO)


def cortina():           # 980x1080, metade da tela; a outra metade é a mesma, espelhada
    return ("".join(forma(f"M{x} -10 H{x + 70} V1058 Q{x + 35} 1090 {x} 1058 Z", CARMIM if k % 2 else CARMIM_ESC, 8) for k, x in enumerate(range(0, 980, 70)))
            + caixa(0, 968, 980, 40, 0, OURO, 8) + caixa(0, 1008, 980, 80, 0, CARMIM_ESC, 0) + "".join(linha(f"M{x} 1008 V1070", 9, OURO) for x in range(10, 980, 20)) + linha("M0 1008 H980"))


# ---- Mural ----
def mural():             # 1920x1080
    n, raios = 18, ""
    for k in range(n):
        a, b = 2 * math.pi * k / n, 2 * math.pi * (k + .5) / n
        raios += f"M1610 540 L{1610 + 2200 * math.cos(a):.0f} {540 + 2200 * math.sin(a):.0f} L{1610 + 2200 * math.cos(b):.0f} {540 + 2200 * math.sin(b):.0f} Z "
    furos = "".join(elip(70 + (k * 197) % 1200, 70 + (k * 331) % 940, 5 + k % 4, 3 + k % 3, CORTICA_ESC, 0) for k in range(170))
    return (caixa(0, 0, 1920, 1080, 0, VINHO, 0) + forma(raios, VINHO_CLARO, 0) + caixa(28, 34, 1280, 1024, 30, TINTA, 0) + caixa(28, 22, 1280, 1024, 30, MADEIRA) + caixa(38, 32, 1260, 14, 7, MADEIRA_CLARA, 0) + caixa(56, 50, 1224, 968, 12, CORTICA) + furos + "".join(canto(x, y) for x in (42, 1294) for y in (36, 1032)))

def foto(): return caixa(5, 5, 208, 226, 8, CREME, 8) + caixa(18, 18, 182, 142, 4, TINTA, 0)      # 218x236; a capa entra em (19, 19), com 180x140

def foto_lacrada():      # 218x236, caso ainda fechado
    return (caixa(5, 5, 208, 226, 8, CREME_ESC, 8) + caixa(19, 19, 180, 140, 4, VINHO, 0) + linha("M20 20 L198 158 M198 20 L20 158", 13, VINHO_CLARO) + linha("M80 84 V66 Q80 36 109 36 Q138 36 138 66 V84", 22) + linha("M80 84 V66 Q80 36 109 36 Q138 36 138 66 V84", 8, CINZA_CLARO)
        + caixa(64, 78, 90, 72, 16, OURO, 7) + por(olho(-19, 0, 15, 0, .4, OURO_ESC, .6) + olho(19, 0, 15, 0, .4, OURO_ESC, .6), 109, 105) + linha("M99 134 H119", 6))

def foco(): return caixa(14, 14, 222, 240, 16, "none", 22) + f'<rect x="14" y="14" width="222" height="240" rx="16" fill="none" stroke="{MENTA}" stroke-width="10"/>'   # 250x268, em volta da foto escolhida
def alfinete(): return elip(30, 46, 13, 5, "#8A5F35", 0) + circ(26, 24, 18, ROSA, 6) + circ(20, 18, 5, "#FFD0D8", 0)      # 52x54
def fio(): return linha("M7 10 H93", 14) + linha("M7 10 H93", 6, ROSA)       # 100x20, esticado entre dois alfinetes

def _selo(cor, dentro):
    return girar(circ(70, 70, 60, cor, 8) + f'<circle cx="70" cy="70" r="48" fill="none" stroke="{CREME}" stroke-width="5"/>' + dentro, -12, 70, 70)
def carimbo_absolvido(): # 140x140, auréola e cara de inocente
    return _selo(MENTA_ESC, olhos(70, 74, 13, 16, .4, -.4) + sorriso(70, 96, 14, 14, 7) + f'<ellipse cx="70" cy="42" rx="25" ry="8" fill="none" stroke="{TINTA}" stroke-width="13"/><ellipse cx="70" cy="42" rx="25" ry="8" fill="none" stroke="{OURO}" stroke-width="6"/>')
def carimbo_condenado(): # 140x140, atrás das grades
    return _selo(ROSA, olhos(70, 64, 13, 17, 0, .4) + linha("M56 98 Q70 84 84 98", 7) + "".join(linha(f"M{x} {70 - a} V{70 + a}", 6, CREME) for x, a in ((46, 40), (70, 46), (94, 40))))

def dossie():            # 560x1000, pasta do caso escolhido
    return (forma("M10 90 V48 Q10 24 34 24 H214 Q232 24 240 40 L256 70 H526 Q550 70 550 94 V964 Q550 990 526 990 H34 Q10 990 10 964 Z", PASTA_ESC) + girar(caixa(40, 104, 480, 852, 8, CREME_ESC), 1.2, 280, 530) + caixa(36, 100, 480, 856, 8, CREME)
        + caixa(70, 138, 412, 324, 8, BRANCO, 8) + caixa(84, 152, 384, 296, 4, TINTA, 0) + linha("M66 640 H486", 5, CREME_ESC))
def clipe(): return linha("M20 84 V26 Q20 10 34 10 Q48 10 48 26 V96 Q48 118 29 118 Q10 118 10 96 V40", 15) + linha("M20 84 V26 Q20 10 34 10 Q48 10 48 26 V96 Q48 118 29 118 Q10 118 10 96 V40", 6, CINZA_CLARO)  # 58x128

def capa(objeto, tons):  # 360x280: o objeto do crime na cor do caso
    def beira(a):
        m = min(180 / max(abs(math.cos(a)), 1e-6), 140 / max(abs(math.sin(a)), 1e-6))
        return f"{180 + m * math.cos(a):.1f} {140 + m * math.sin(a):.1f}"
    raios = "".join("M180 140 L" + " L".join(beira(2 * math.pi * (k + j / 16) / 9) for j in range(9)) + " Z " for k in range(9))
    return caixa(0, 0, 360, 280, 0, tons.a, 0) + forma(raios, tons.b, 0) + elip(180, 254, 128, 15, tons.c2, 0) + por(objeto, 50, 8, .65)

# arquivo: (desenho, largura, altura)
TRIBUNAL = {"cadeira": (cadeira, 440, 540), "bancada": (bancada, 900, 440), "palanque": (palanque, 440, 320), "mesa-provas": (mesa_provas, 460, 290), "tapete": (tapete, 1200, 330), "bambolina": (bambolina, 1920, 130)}
SELECAO = {"mural": (mural, 1920, 1080), "foto": (foto, 218, 236), "foto-lacrada": (foto_lacrada, 218, 236), "foco": (foco, 250, 268), "alfinete": (alfinete, 52, 54), "fio": (fio, 100, 20),
           "carimbo-absolvido": (carimbo_absolvido, 140, 140), "carimbo-condenado": (carimbo_condenado, 140, 140), "dossie": (dossie, 560, 1000), "clipe": (clipe, 58, 128)}
