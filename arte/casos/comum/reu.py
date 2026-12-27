"""O réu e as peças dos desfechos: vitória, pena mínima e pena máxima de cada caso, em <id>/desfecho.py.
O réu é um vulto, como o público do menu: assim ele pode ser qualquer jogador. Na condenação, usa listras.

Cada cena é uma lista de camadas, de trás para a frente, num quadro de 1200x800 com o chão em y=780:
    (movimento, desenho)                              desenho próprio, do tamanho do quadro
    ("objeto" ou "testemunha", x, y, lado, movimento)  a peça do tribunal, centrada em x e y"""
from traco import *
from pecas import VIDRO

CORPO = "#3B2247"
CHAO = 780


def reu(x, y=CHAO, e=1, humor="feliz", olha=(0, 0), maos=((-128, -40), (128, -40)), preso=False, g=0, extra="", cor=CORPO, atras=""):
    """maos: onde fica cada mão, a partir do meio dos pés. Sem mão (None), o braço não aparece."""
    dx, dy = olha
    s = forma("M-92 0 V-130 Q-92 -240 0 -240 Q92 -240 92 -130 V0 Q46 12 0 0 Q-46 12 -92 0 Z", cor, 9)
    if preso: s += "".join(caixa(-86, yy, 172, 19, 0, CREME, 0) for yy in (-92, -54, -18)) + linha("M-92 -100 V0 M92 -100 V0", 9)
    olho_ = lambda k, r=29, p=None, corte=0: olho(k * 37, -164, r, dx, dy, p, corte)
    par = lambda **a: olho_(-1, **a) + olho_(1, **a)
    arco = "".join(linha(f"M{k * 37 - 20} -158 Q{k * 37} -184 {k * 37 + 20} -158", 8, CREME) for k in (-1, 1))
    ruim = lambda d: linha(d, 8, CREME)
    if humor == "feliz": s += par() + boca(0, -124, 30, 26)
    elif humor == "riso": s += arco + boca(0, -130, 34, 34)
    elif humor == "triste": s += par(p=cor, corte=.3) + ruim("M-24 -106 Q0 -126 24 -106") + gota(-62, -120, .6)
    elif humor == "cansado": s += par(p=cor, corte=.55) + ruim("M-20 -114 H20")
    elif humor == "serio": s += par(p=cor, corte=.25) + ruim("M-24 -114 H24")
    elif humor == "susto": s += par(r=34) + elip(0, -112, 14, 18, CARMIM_ESC, 7)
    elif humor == "sopra": s += par(p=cor, corte=.3) + circ(-56, -118, 24, ROSA, 7) + circ(56, -118, 24, ROSA, 7) + circ(0, -112, 11, CARMIM_ESC, 7)
    elif humor == "bocejo": s += "".join(linha(f"M{k * 37 - 20} -186 Q{k * 37} -170 {k * 37 + 20} -186", 8, CREME) for k in (-1, 1)) + elip(0, -118, 44, 46, CARMIM_ESC, 8) + elip(0, -92, 26, 16, ROSA, 0)
    bracos = ""
    for lado, mao in zip((-1, 1), maos):
        if mao is None: continue
        mx, my = mao
        d = f"M{lado * 82} -92 Q{(lado * 82 + mx) / 2 + lado * 26:.0f} {(-92 + my) / 2 + 18:.0f} {mx} {my}"
        bracos += linha(d, 38) + linha(d, 21, cor) + circ(mx, my, 21, cor, 8)
    return por(atras + s + bracos + extra, x, y, e, g)


def balao(x, y, w, h, dentro="", ponta=None, cor=CREME):
    """Balão de fala, com o meio em (x, y); ponta é para onde ele aponta."""
    s = linha(f"M{x} {y} L{ponta[0]} {ponta[1]}", 40) + linha(f"M{x} {y} L{ponta[0]} {ponta[1]}", 22, cor) if ponta else ""
    return s + caixa(x - w / 2, y - h / 2, w, h, min(w, h) * .36, cor) + por(dentro, x, y)

def pensa(x, y, w, h, dentro, de):
    """Balão de pensamento, com as bolinhas a partir de quem pensa."""
    return "".join(circ(de[0] + (x - de[0]) * k, de[1] + (y + h / 2 - de[1]) * k, 9 + 14 * k, CREME, 7) for k in (.15, .45, .75)) + caixa(x - w / 2, y - h / 2, w, h, h * .45, CREME) + por(dentro, x, y)

def moeda(x, y, e=1): return por(circ(0, 0, 24, OURO, 7) + circ(0, 0, 13, OURO_ESC, 0), x, y, e)
def flores(x, y, e=1, g=0):
    flor = lambda a, b, cor: "".join(circ(a + 13 * math.cos(k * 1.257), b + 13 * math.sin(k * 1.257), 11, cor, 5) for k in range(5)) + circ(a, b, 8, OURO, 0)
    return por(linha("M0 60 L-34 -20 M0 60 V-34 M0 60 L34 -20", 9, MENTA_ESC) + flor(-36, -26, ROSA) + flor(36, -26, ROXO) + flor(0, -48, CREME) + forma("M-34 14 L34 14 L10 84 H-10 Z", CREME_ESC, 7) + linha("M-20 50 H20", 9, CARMIM), x, y, e, g)
def nuvem(x, y, e=1, rosto="", cor=CINZA_CLARO):
    return por(forma("M-150 60 Q-206 52 -196 4 Q-186 -36 -140 -34 Q-132 -98 -66 -96 Q-10 -100 6 -50 Q64 -58 74 -6 Q152 -20 160 24 Q160 62 112 62 Z", cor) + rosto, x, y, e)
def rosto(x=0, y=0, r=26, vao=34, dx=0, dy=0, palpebra=None, corte=0, boca_="feliz"):
    d = {"feliz": sorriso(x, y + r + 12, 20, 14), "triste": sorriso(x, y + r + 24, 20, -16), "serio": linha(f"M{x - 18} {y + r + 16} H{x + 18}", 8), "bravo": sorriso(x, y + r + 24, 18, -10) + linha(f"M{x - vao - r} {y - r - 14} L{x - vao + r * .6} {y - r} M{x + vao + r} {y - r - 14} L{x + vao - r * .6} {y - r}", 9)}[boca_]
    return olhos(x, y, r, vao, dx, dy, palpebra, corte) + d
def lua(x, y, r, cor=OURO): return forma(f"M{x} {y - r} A{r} {r} 0 1 0 {x + r} {y} A{r * .8:.0f} {r * .8:.0f} 0 0 1 {x} {y - r} Z", cor)
def sol(x, y, r, dentro=""): return "".join(girar(forma(f"M{x - 13} {y - r - 12} L{x} {y - r - 44} L{x + 13} {y - r - 12} Z", OURO, 6), k * 45, x, y) for k in range(8)) + circ(x, y, r, OURO) + dentro
def vento(*fios): return "".join(linha(d, 20) + linha(d, 9, CREME) for d in fios)
def sombra(x, w=130, y=CHAO): return f'<ellipse cx="{x}" cy="{y + 2}" rx="{w}" ry="16" fill="{TINTA}" fill-opacity="0.35"/>'
def confete(pontos, cores=(ROSA, OURO, MENTA, CREME)): return "".join(girar(caixa(x - 9, y - 14, 18, 28, 4, cores[k % len(cores)], 5), k * 47 % 180, x, y) for k, (x, y) in enumerate(pontos))
def relogio_(x, y, r, g1, g2): return circ(x, y, r, CREME) + "".join(girar(linha(f"M{x} {y - r * .82:.0f} V{y - r * .68:.0f}", 7), k * 90, x, y) for k in range(4)) + girar(linha(f"M{x} {y} V{y - r * .42:.0f}", 10), g1, x, y) + girar(linha(f"M{x} {y} V{y - r * .64:.0f}", 7, CARMIM), g2, x, y) + circ(x, y, 7, TINTA, 0)
def teia(x, y, e=1, sx=1): return f'<g transform="translate({x} {y}) scale({e * sx} {e})">' + linha("M0 0 H120 M0 0 V120 M0 0 L92 92 M50 0 Q40 26 36 36 Q26 40 0 50 M96 0 Q74 44 68 68 Q44 74 0 96", 5, CREME) + "</g>"
def oculos_de_sol(y=-164): return forma(f"M-74 {y - 22} H74 V{y - 4} Q70 {y + 28} 38 {y + 28} Q12 {y + 28} 8 {y - 4} H-8 Q-12 {y + 28} -38 {y + 28} Q-70 {y + 28} -74 {y - 4} Z", TINTA, 6) + linha(f"M-60 {y - 6} L-46 {y - 14} M20 {y - 6} L34 {y - 14}", 6, CREME)
def guarda_sol(x, y, e=1, a=ROSA, b=CREME): return por(linha("M0 0 V-330", 18) + linha("M0 0 V-330", 7, MADEIRA_CLARA) + forma("M-190 -300 Q-160 -430 0 -436 Q160 -430 190 -300 Z", a) + forma("M-66 -300 Q-60 -400 0 -436 Q60 -400 66 -300 Z", b, 7), x, y, e)
def documento(x, y, w, h, dentro="", g=0): return girar(caixa(x - w / 2, y - h / 2, w, h, 8, CREME) + por(dentro, x, y), g, x, y)
def coroa(y=-236, e=1): return por(forma("M-62 0 L-74 -66 L-34 -34 L0 -84 L34 -34 L74 -66 L62 0 Z", OURO) + circ(0, -20, 9, CARMIM, 5), 0, y, e)
def nuvenzinha_com_chuva(x, y, e=1): return nuvem(x, y, e, rosto(-20, 0, 24, 34, 0, .7, CINZA_ESC, .4, "bravo"), CINZA)
def palmeira(x, y, e=1, sx=1): return f'<g transform="translate({x} {y}) scale({e * sx} {e})">' + linha("M0 0 Q-30 -220 40 -420", 46) + linha("M0 0 Q-30 -220 40 -420", 28, MADEIRA_CLARA) + "".join(girar(forma("M40 -420 Q110 -500 210 -420 Q120 -440 40 -420 Z", MENTA_ESC, 7), g, 40, -420) for g in (-10, 40, -150, -200, -75)) + "</g>"
def despertador(x, y, e=1, g=0): return por(linha("M-40 60 L-56 82 M40 60 L56 82", 13) + circ(-46, -62, 28, OURO) + circ(46, -62, 28, OURO) + circ(0, 0, 76, ROSA) + relogio_(0, 0, 56, 210, 0) + linha("M-104 -60 L-126 -76 M104 -60 L126 -76 M-112 -20 H-138 M112 -20 H138", 9, CREME), x, y, e, g)
def papelzinho(x, y, e=1, g=0, cor=CREME): return por(caixa(-36, -48, 72, 96, 6, cor, 7) + linha("M-18 -22 H18 M-18 0 H18 M-18 22 H4", 6, CREME_ESC), x, y, e, g)
