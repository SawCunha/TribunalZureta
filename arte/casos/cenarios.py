"""O telão de cada caso, em 1920x1080: o lugar do crime, em poucos tons e sem contorno, para ficar atrás de tudo.
A cadeira do juiz cobre o meio (x de 770 a 1150), as cortinas cobrem 170 px de cada lado e o piso começa em y=760."""
from traco import mistura, TINTA, CREME, OURO
W, H = 1920, 1080


class Tons:
    def __init__(s, base, destaque):
        s.a, s.d = base, destaque
        s.b, s.b2 = mistura(base, CREME, .14), mistura(base, CREME, .3)
        s.c, s.c2 = mistura(base, TINTA, .18), mistura(base, TINTA, .36)
        s.dm = mistura(destaque, base, .35)   # destaque abafado

f = lambda d, cor: f'<path d="{d}" fill="{cor}"/>'
r = lambda x, y, w, h, cor, rx=0: f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{cor}"/>'
c = lambda x, y, raio, cor: f'<circle cx="{x}" cy="{y}" r="{raio}" fill="{cor}"/>'
e = lambda x, y, rx, ry, cor: f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{cor}"/>'
l = lambda d, cor, t=10: f'<path d="{d}" fill="none" stroke="{cor}" stroke-width="{t}" stroke-linecap="round" stroke-linejoin="round"/>'
fundo = lambda cor: r(0, 0, W, H, cor)
varios = lambda itens: "".join(itens)

def predio(x, y, w, cor, janela, colunas, acesa=None):
    lw = w / (colunas * 1.7 + .7)
    s = r(x, y, w, 900 - y, cor)
    for k in range(colunas):
        for n in range(int((760 - y) / 84)):
            s += r(round(x + lw * (.7 + 1.7 * k)), y + 36 + n * 84, round(lw), 48, acesa if acesa and (k * 3 + n * 5 + x // 90) % 4 == 0 else janela, 4)
    return s

def arvore(x, y, e_, copa, copa2, tronco):
    return f'<g transform="translate({x} {y}) scale({e_})">' + r(-16, -130, 32, 140, tronco) + c(0, -210, 100, copa) + c(-72, -160, 66, copa) + c(72, -160, 66, copa) + c(-26, -236, 46, copa2) + c(-84, -176, 24, copa2) + '</g>'

def bandeirinhas(y, cores, curva=70):
    s, n = l(f"M150 {y} Q960 {y + curva * 2} 1770 {y}", cores[-1], 6), 22
    for k in range(1, n):
        t = k / n; x = 150 + 1620 * t; yy = y + curva * 4 * t * (1 - t)
        s += f(f"M{x - 24:.0f} {yy:.0f} H{x + 24:.0f} L{x:.0f} {yy + 52:.0f} Z", cores[k % (len(cores) - 1)])
    return s

def azulejos(t, y0, y1, lado=96):
    return varios(l(f"M0 {y} H{W}", t.c, 5) for y in range(y0, y1, lado)) + varios(l(f"M{x} {y0} V{y1}", t.c, 5) for x in range(0, W + 1, lado))

def quadro(x, y, w, h, moldura, tela, dentro=""): return r(x, y, w, h, moldura, 8) + r(x + 16, y + 16, w - 32, h - 32, tela, 4) + dentro
def estante(x, y, w, cor): return r(x, y, w, 20, cor, 6)


def rua(t):              # centro da cidade, só vagas ocupadas
    carro = lambda x, cor: f(f"M{x} 716 V668 Q{x} 652 {x + 18} 650 L{x + 52} 648 L{x + 84} 604 Q{x + 90} 598 {x + 100} 598 H{x + 196} Q{x + 206} 598 {x + 212} 606 L{x + 244} 648 L{x + 276} 654 Q{x + 292} 658 {x + 292} 676 V716 Z", cor) + f(f"M{x + 72} 648 L{x + 98} 614 H{x + 140} V648 Z M{x + 154} 648 V614 H{x + 194} L{x + 222} 648 Z", t.b2) + c(x + 66, 716, 32, t.c2) + c(x + 226, 716, 32, t.c2)
    placa = lambda x: r(x - 7, 350, 14, 400, t.c2) + c(x, 330, 62, t.dm) + c(x, 330, 48, t.b2) + l(f"M{x - 34} 364 L{x + 34} 296", t.dm, 13)
    return fundo(t.a) + c(620, 190, 70, t.dm) + e(1290, 170, 130, 34, t.b2) + e(1370, 146, 80, 40, t.b2) + varios(predio(x, y, w, t.b, t.a, n) for x, y, w, n in ((150, 210, 230, 3), (560, 300, 210, 3), (1180, 260, 200, 3), (1600, 180, 220, 3))) \
        + varios(predio(x, y, w, t.c, t.a, n, t.dm) for x, y, w, n in ((0, 340, 210, 3), (360, 130, 220, 3), (740, 180, 440, 6), (1370, 90, 250, 4), (1760, 330, 160, 2))) + r(0, 700, W, 380, t.c2) + placa(655) + placa(1240) + carro(180, t.d) + carro(1440, t.b2)

def praca(t):            # bancos do pombo e a estátua devedora
    banco = lambda x: r(x, 606, 250, 20, t.d, 6) + r(x, 636, 250, 20, t.d, 6) + r(x - 10, 676, 270, 22, t.dm, 6) + r(x + 24, 600, 14, 140, t.c2) + r(x + 212, 600, 14, 140, t.c2)
    return fundo(t.b2) + e(420, 150, 120, 32, CREME) + e(500, 126, 74, 40, CREME) + e(1500, 210, 130, 30, CREME) + varios(predio(x, y, 170, t.b, t.b2, 2) for x, y in ((170, 330), (420, 270), (640, 360), (1130, 300), (1330, 380), (1560, 310))) \
        + f("M0 640 Q480 560 960 620 Q1440 560 1920 640 V1080 H0 Z", t.a) + varios(arvore(x, 680, s, t.c, t.a, t.c2) for x, s in ((230, 1.5), (680, 1.15), (1250, 1.2), (1700, 1.55))) + r(0, 730, W, 350, t.c) + banco(560) + banco(1120) \
        + varios(r(x, 440, 12, 300, t.c2) + c(x + 6, 420, 32, t.d) for x in (520, 1410))

def padaria(t):          # tudo artesanal, com o preço de uma bicicleta
    baguete = lambda x, y: f(f"M{x} {y} Q{x} {y - 34} {x + 40} {y - 34} H{x + 150} Q{x + 190} {y - 34} {x + 190} {y} Z", t.d) + varios(l(f"M{x + k} {y - 8} L{x + k + 16} {y - 26}", t.c, 7) for k in (42, 82, 122))
    redondo = lambda x, y: f(f"M{x} {y} Q{x} {y - 72} {x + 56} {y - 72} Q{x + 112} {y - 72} {x + 112} {y} Z", t.dm) + l(f"M{x + 36} {y - 24} L{x + 76} {y - 48} M{x + 36} {y - 48} L{x + 76} {y - 24}", t.b2, 7)
    s = fundo(t.a) + varios(r(x, 0, 60, 760, t.b) for x in range(0, W, 120))
    for x0 in (210, 1180):
        s += r(x0 - 20, 190, 570, 580, t.c, 12) + varios(estante(x0 - 20, y, 570, t.c2) for y in (330, 480, 630)) + baguete(x0 + 10, 330) + baguete(x0 + 220, 330) + redondo(x0 + 420, 330) + redondo(x0 + 10, 480) + redondo(x0 + 140, 480) + baguete(x0 + 290, 480) + baguete(x0 + 30, 630) + redondo(x0 + 250, 630) + redondo(x0 + 390, 630)
    toldo = varios(f(f"M{x} 0 H{x + 120} V100 A60 50 0 0 1 {x} 100 Z", t.d if k % 2 else t.b2) for k, x in enumerate(range(0, W, 120)))
    return s + toldo + varios(l(f"M{x} 560 Q{x - 34} 500 {x} 440 Q{x + 34} 380 {x} 310", t.b2, 12) for x in (790, 1130)) + r(0, 740, W, 340, t.c2)

def deposito(t):         # dias usados, à venda no varal
    folha = lambda x, y, cor, g: f'<g transform="rotate({g} {x} {y})">' + r(x - 46, y, 92, 116, t.b2, 8) + r(x - 46, y, 92, 34, cor, 8) + varios(r(x - 34 + k % 4 * 19, y + 48 + k // 4 * 20, 12, 12, t.c, 2) for k in range(12)) + '</g>'
    relogio = lambda x, y, raio, h: c(x, y, raio, t.c2) + c(x, y, raio - 14, t.b2) + l(f"M{x} {y} V{y - raio * .55:.0f} M{x} {y} L{x + h * raio * .4:.0f} {y + raio * .16:.0f}", t.c2, 9)
    s = fundo(t.a) + varios(r(0, y, W, 5, t.c) for y in range(90, 760, 90)) + varios(r(x, y, 5, 90, t.c) for i, y in enumerate(range(0, 760, 90)) for x in range(60 + i % 2 * 90, W, 180))
    for y, d in ((90, 0), (330, 1)):
        s += l(f"M0 {y} Q960 {y + 90} {W} {y}", t.c2, 7) + varios(folha(x, round(y + 180 * (x / W) * (1 - x / W)), (t.d, t.dm, t.c2)[(k + d) % 3], (-5, 4, -2, 6)[k % 4]) for k, x in enumerate(range(220 + d * 60, 1760, 128)))
    return s + relogio(660, 580, 70, 1) + relogio(1270, 590, 60, -1) + varios(r(x, y, w, h, t.c2, 6) + r(x + w / 2 - 12, y, 24, h, t.dm) for x, y, w, h in ((210, 600, 190, 160), (250, 500, 120, 100), (1500, 580, 210, 180), (1720, 640, 130, 120))) + r(0, 750, W, 330, t.c2)

def gaveta(t):           # por dentro, com a família na plateia
    rolo = lambda x, y, cor, cor2: c(x, y, 68, cor) + l(f"M{x + 40} {y} A40 40 0 1 0 {x} {y + 40} M{x + 18} {y} A18 18 0 1 0 {x} {y + 18}", cor2, 9)
    s = fundo(t.a) + varios(l(f"M0 {y} Q480 {y + 22} 960 {y} T{W} {y}", t.c, 7) for y in range(60, 420, 52)) + r(0, 0, W, 44, t.c2) + r(820, 60, 280, 70, t.c2, 35) + r(850, 78, 220, 34, t.d, 17)
    cores = ((t.d, t.c2), (t.b2, t.d), (t.dm, t.b2), (t.c2, t.b2))
    for y, d, n in ((420, 60, 14), (540, 0, 15), (660, 60, 14)):
        s += varios(rolo(d + k * 136 + 20, y, *cores[(k * 3 + y // 120) % 4]) for k in range(n))
    return s + varios(c(x, 250, 46, t.b2) + c(x - 60, 270, 30, t.b2) + c(x + 60, 270, 30, t.b2) + c(x, 250, 18, t.d) for x in (330, 1590)) + bandeirinhas(150, (t.d, t.b2, t.dm, t.c2)) + r(0, 730, W, 350, t.c2)

def escritorio(t):       # quadragésima parte da apresentação
    grafico = varios(r(270 + k * 62, 480 - h, 40, h, cor, 4) for k, (h, cor) in enumerate(((60, t.dm), (90, t.dm), (70, t.dm), (110, t.dm), (50, t.d), (30, t.d))))
    pizza = c(1450, 360, 104, t.dm) + f("M1450 360 V256 A104 104 0 0 1 1554 360 Z", t.d)
    tela = lambda x: r(x, 190, 470, 340, t.c2, 10) + r(x + 14, 204, 442, 312, t.b2, 4) + r(x - 14, 172, 498, 26, t.c2, 13)
    relogio = c(700, 250, 0, t.a)
    planta = lambda x: f(f"M{x - 40} 680 H{x + 40} L{x + 30} 760 H{x - 30} Z", t.d) + varios(f(f"M{x} 684 Q{x + d - 24} 600 {x + d * 1.6:.0f} {520 + abs(d)} Q{x + d + 26} 610 {x} 684 Z", t.c2) for d in (-60, -24, 24, 60))
    return fundo(t.a) + varios(r(x, 0, 235, 74, t.b) for x in range(0, W, 240)) + varios(r(x + 40, 18, 155, 36, CREME, 6) for x in range(240, W - 240, 480)) + r(0, 74, W, 12, t.c) + tela(230) + grafico + l("M270 260 L390 300 L470 290 L620 420", t.d, 9) + tela(1215) + pizza + varios(r(1590, 290 + k * 44, 60, 16, t.c, 4) for k in range(4)) + relogio \
        + c(1155, 250, 0, t.a) + varios(r(x, 600, 8, 160, t.c) for x in range(0, W, 160)) + r(0, 590, W, 14, t.c) + planta(690) + planta(1240) + r(0, 750, W, 330, t.c2)

def sala(t):             # com radar atrás da samambaia
    janela = r(1230, 170, 330, 330, t.c2, 10) + r(1250, 190, 290, 290, mistura(t.a, TINTA, .62), 4) + c(1470, 260, 38, t.d) + varios(c(x, y, 4, t.b2) for x, y in ((1290, 230), (1340, 300), (1390, 220), (1300, 400), (1500, 380), (1420, 430))) + r(1389, 190, 12, 290, t.c2) + r(1250, 330, 290, 12, t.c2)
    samambaia = varios(l(f"M640 330 Q{640 + d} {300 - abs(d) // 4} {640 + d * 1.7:.0f} {430 + abs(d) // 2}", t.c2, 18) for d in (-70, -46, -20, 20, 46, 70)) + f("M596 320 H684 L668 384 H612 Z", t.d) + l("M640 320 V0 ", t.c2, 5)
    abajur = r(1652, 380, 14, 380, t.c2) + f("M1590 400 L1620 270 H1700 L1730 400 Z", t.d) + f("M1590 400 H1730 L1800 760 H1520 Z", t.b)
    return fundo(t.a) + varios(c(x + (y // 80 % 2) * 60, y, 11, t.b) for y in range(40, 700, 80) for x in range(30, W, 120)) + abajur + quadro(230, 180, 260, 200, t.dm, t.b2, f("M246 364 L320 260 L370 320 L410 280 L474 364 Z", t.c)) + quadro(250, 420, 150, 190, t.c2, t.b2, c(325, 500, 34, t.d) + f("M280 594 Q325 510 370 594 Z", t.d)) + quadro(430, 430, 130, 130, t.dm, t.b2, c(495, 495, 26, t.c)) + janela + samambaia \
        + r(0, 660, W, 100, t.c) + r(0, 650, W, 14, t.c2) + r(0, 750, W, 330, t.c2)

def festa(t):            # antes do silêncio
    globo = l("M560 0 V130", t.c2, 6) + c(560, 220, 92, t.b2) + varios(l(d, t.a, 5) for d in ("M468 220 H652", "M480 176 H640", "M480 264 H640", "M560 128 V312", "M530 134 Q490 220 530 306", "M590 134 Q630 220 590 306"))
    luz = varios(f(f"M{x} 0 L{x + a} 760 H{x + b} Z", t.b if k % 2 else t.c) for k, (x, a, b) in enumerate(((300, -260, -60), (420, 60, 300), (1500, -300, -60), (1640, 40, 260), (1240, -100, 80))))
    caixa_som = lambda x: r(x, 420, 170, 340, t.c2, 12) + c(x + 85, 500, 46, t.a) + c(x + 85, 500, 20, t.d) + c(x + 85, 650, 66, t.a) + c(x + 85, 650, 28, t.d)
    balao = lambda x, y, cor: l(f"M{x} {y + 60} Q{x + 20} {y + 130} {x} {y + 210}", t.c2, 5) + e(x, y, 48, 60, cor) + e(x - 16, y - 20, 9, 15, t.b2)
    return fundo(t.a) + luz + bandeirinhas(60, (t.d, t.b2, t.dm, t.c2), 60) + globo + varios(balao(*p) for p in ((1330, 270, t.d), (1420, 330, t.dm), (1510, 250, t.b2), (330, 330, t.dm), (250, 260, t.d))) + caixa_som(480) + caixa_som(1270) + varios(c(x, y, 9, cor) for x, y, cor in ((680, 420, t.d), (720, 250, t.b2), (1190, 330, t.d), (1230, 200, t.b2), (410, 560, t.b2), (1590, 560, t.d), (1690, 420, t.b2))) + r(0, 740, W, 340, t.c2)

def avenida(t):          # um lado anda, o outro faz aniversário
    sinal = lambda x, n: r(x - 7, 300, 14, 460, t.c2) + r(x - 46, 150, 92, 220, t.c2, 22) + varios(c(x, 192 + k * 68, 26, (t.c if k != n else '#5FE0BC' if n == 2 else t.d)) for k in range(3))
    fila = lambda x0, y, cor: varios(r(x0 + k * 120, y, 100, 46, cor, 14) + r(x0 + 20 + k * 120, y - 28, 60, 34, cor, 10) + c(x0 + 24 + k * 120, y + 48, 14, t.c2) + c(x0 + 78 + k * 120, y + 48, 14, t.c2) for k in range(5))
    return fundo(t.b) + c(1180, 200, 84, t.b2) + varios(predio(x, y, w, t.a, t.b, n) for x, y, w, n in ((130, 260, 260, 3), (560, 200, 220, 3), (1140, 320, 240, 3), (1600, 240, 260, 3))) + varios(predio(x, y, w, t.c, t.a, n, t.dm) for x, y, w, n in ((370, 360, 210, 3), (1370, 400, 240, 3))) \
        + r(0, 640, W, 440, t.c2) + varios(r(x, 706, 90, 12, t.b2, 4) for x in range(40, W, 180)) + fila(170, 630, t.dm) + fila(1190, 630, t.d) + sinal(690, 0) + sinal(1225, 2)

def alfabeto(t):         # repartição das letras, em ordem de chegada; a última vaga está vazia
    letras = ("M0 100 L36 0 L72 100 M14 64 H58", "M4 0 V100 H40 Q70 98 70 74 Q70 50 40 50 H4 M4 0 H36 Q60 2 60 26 Q60 50 36 50", "M70 16 Q40 -14 14 14 Q-6 50 14 86 Q40 114 70 84", "M4 0 V100 H30 Q72 96 72 50 Q72 4 30 0 Z", "M68 0 H4 V100 H68 M4 50 H54", "M68 0 H4 V100 M4 50 H54",
              "M70 16 Q40 -14 14 14 Q-6 50 14 86 Q40 114 70 84 V54 H44", "M4 0 V100 M68 0 V100 M4 50 H68", "M36 0 V100", "M60 0 V70 Q58 100 32 100 Q6 98 6 72", "M4 0 V100 M66 0 L4 58 M24 42 L70 100", "M4 0 V100 H64", "M2 100 V0 L36 60 L70 0 V100", "M4 100 V0 L68 100 V0", "M36 0 Q74 4 74 50 Q74 96 36 100 Q-2 96 -2 50 Q-2 4 36 0 Z",
              "M4 100 V0 H40 Q70 4 70 30 Q70 56 40 58 H4", "M36 0 Q74 4 74 50 Q74 96 36 100 Q-2 96 -2 50 Q-2 4 36 0 Z M46 74 L74 104", "M4 100 V0 H40 Q70 4 70 30 Q70 56 40 58 H4 M38 58 L70 100", "M66 14 Q36 -12 12 10 Q0 40 36 50 Q76 62 62 88 Q36 114 4 86", "M0 0 H72 M36 0 V100", "M4 0 V64 Q6 100 36 100 Q66 100 68 64 V0",
              "M0 0 L36 100 L72 0", "M-4 0 L16 100 L36 30 L56 100 L76 0", "M0 0 L72 100 M72 0 L0 100", "M0 0 L36 52 L72 0 M36 52 V100")
    s = fundo(t.a) + r(0, 60, W, 700, t.b)
    for k in range(26):
        x, y = (184, 306, 428, 550, 672, 1160, 1282, 1404, 1526)[k % 9], 120 + k // 9 * 170
        s += r(x, y, 108, 146, t.c if k < 25 else t.c2, 10)
        if k < 25: s += f'<g transform="translate({x + 25} {y + 34}) scale(.8)">' + l(letras[k], (t.d, t.b2, t.dm)[k % 3], 18) + '</g>'
    return s + r(0, 0, W, 70, t.c2) + varios(r(x, 660, 90, 100, t.dm if k % 2 else t.d, 8) for k, x in enumerate(range(200, 760, 110))) + l("M1160 720 H1700", t.d, 10) + varios(r(x, 680, 14, 90, t.c2) for x in (1150, 1330, 1510, 1690)) + r(0, 750, W, 330, t.c2)

def monumento(t):        # reinauguração: trocaram a placa
    cavalo = f("M330 560 V430 Q320 350 390 346 H520 Q548 300 560 250 L592 226 L604 254 L652 296 L636 326 L596 318 Q590 380 566 420 V560 H534 V448 H400 L366 480 V560 Z", t.c2) + f("M330 380 Q280 400 292 480 Q316 470 340 420 Z", t.c2) + f("M412 350 Q408 230 462 222 Q512 230 508 350 Z", t.c2) + c(462, 188, 38, t.c2) + r(410, 156, 104, 14, t.c2, 7) + r(434, 122, 56, 40, t.c2, 10)
    museu = f("M1170 330 L1440 190 L1710 330 Z", t.c) + r(1190, 330, 500, 34, t.c2) + varios(r(x, 364, 50, 330, t.b2) + r(x - 10, 364, 70, 20, t.c) for x in range(1215, 1660, 100)) + r(1160, 690, 560, 70, t.c) + c(1440, 280, 30, t.d)
    return fundo(t.a) + e(900, 170, 150, 32, t.b2) + e(980, 142, 80, 42, t.b2) + varios(arvore(x, 740, s, t.b, t.b2, t.c) for x, s in ((230, 1.4), (720, 1.2), (1180, 1.0), (1760, 1.4))) + museu + r(290, 560, 350, 200, t.c) + r(260, 550, 410, 28, t.c2) + r(390, 610, 150, 70, t.d, 6) + cavalo + bandeirinhas(40, (t.d, t.b2, t.dm, t.c2), 50) + r(0, 740, W, 340, t.c2)

def cozinha(t):          # eletrodomésticos em crise
    armario = lambda x, y, w, h: r(x, y, w, h, t.c, 8) + r(x + 14, y + 14, w / 2 - 20, h - 28, t.dm, 6) + r(x + w / 2 + 6, y + 14, w / 2 - 20, h - 28, t.dm, 6) + c(x + w / 2 - 20, y + h - 50, 8, t.c2) + c(x + w / 2 + 20, y + h - 50, 8, t.c2)
    panela = lambda x, w: l(f"M{x} 356 V400", t.c2, 6) + l(f"M{x} 400 V470", t.c2, 12) + c(x, 500, w, t.c2) + c(x, 500, w - 13, t.c)
    coifa = f("M1230 210 L1290 120 V0 H1430 V120 L1490 210 Z", t.c2) + r(1210, 206, 300, 40, t.d, 6)
    fogao = r(1220, 560, 280, 200, t.c2, 8) + r(1250, 620, 220, 110, t.a, 8) + varios(c(1262 + k * 65, 590, 12, t.d) for k in range(4)) + f("M1290 556 V500 H1410 V556 Z", t.b2) + r(1270, 488, 160, 16, t.b2, 8)
    return fundo(t.a) + azulejos(t, 0, 760) + armario(210, 90, 300, 220) + armario(530, 90, 230, 220) + armario(1530, 90, 230, 220) + l("M230 356 H740", t.c2, 12) + panela(290, 46) + panela(410, 36) + panela(520, 50) + panela(650, 40) + coifa + r(170, 590, 590, 170, t.c, 6) + r(150, 570, 630, 26, t.b2, 6) + varios(r(200 + k * 185, 620, 165, 120, t.dm, 6) for k in range(3)) + r(1500, 590, 420, 170, t.c, 6) + r(1500, 570, 420, 26, t.b2, 6) + fogao + r(0, 750, W, 330, t.c2)

def mirante(t):          # quatro quilômetros de cortina bege
    bege, bege2 = "#E2C595", "#CDAC79"
    s = fundo(t.a) + e(500, 90, 130, 28, t.b2) + e(1420, 70, 150, 30, t.b2) + varios(l(f"M{x} {y} q18 -20 36 0 q18 -20 36 0", t.b2, 7) for x, y in ((340, 60), (640, 100), (1200, 60), (1620, 110)))
    s += varios(f(f"M{x} 170 H{x + 80} V640 Q{x + 40} 668 {x} 640 Z", bege if k % 2 else bege2) for k, x in enumerate(range(0, W, 80))) + r(0, 150, W, 26, t.d) + varios(c(x, 172, 15, t.c2) for x in range(40, W, 80))
    grade = varios(r(x, 560, 14, 200, t.c2) for x in range(30, W, 110)) + r(0, 545, W, 22, t.c2, 6) + r(0, 650, W, 12, t.c2)
    luneta = lambda x, d: r(x - 10, 500, 20, 260, t.c) + f'<g transform="translate({x} 480) scale({d} 1) rotate(-14)">' + r(-70, -32, 140, 64, t.d, 20) + r(56, -42, 36, 84, t.c2, 8) + r(-92, -20, 30, 40, t.c2, 6) + '</g>'
    return s + grade + luneta(680, -1) + luneta(1240, 1) + r(0, 740, W, 340, t.c2)

def reparticao(t):       # chuva lá fora, fila aqui dentro
    janela = lambda x: r(x, 150, 290, 330, t.c2, 8) + r(x + 16, 166, 258, 298, t.b2, 4) + varios(l(f"M{x + a} {b} l-14 42", t.a, 8) for a, b in ((60, 190), (120, 230), (190, 180), (240, 260), (70, 320), (150, 360), (220, 390), (110, 410))) + r(x + 139, 166, 12, 298, t.c2)
    arquivo = lambda x: r(x, 500, 150, 260, t.c, 6) + varios(r(x + 12, 512 + k * 82, 126, 70, t.dm, 4) + r(x + 50, 540 + k * 82, 50, 10, t.c2, 5) for k in range(3))
    planta = f("M1110 670 H1200 L1186 760 H1124 Z", t.d) + varios(f(f"M1155 676 Q{1155 + d} 590 {1155 + d * 1.8:.0f} {560 + abs(d) // 2} Q{1155 + d * 1.3:.0f} 640 1155 676 Z", t.c2) for d in (-50, -20, 20, 50)) + f("M1155 600 l-24 -60 h48 Z", t.d)
    senha = r(660, 160, 100, 70, t.c2, 8) + varios(r(676 + k * 26, 180, 16, 30, t.d, 3) for k in range(3))
    return fundo(t.a) + r(0, 560, W, 200, t.b) + r(0, 550, W, 12, t.c) + janela(200) + janela(1260) + janela(1580) + senha + arquivo(200) + arquivo(360) + varios(r(x + 10, 470 - k * 26, 130, 26, (t.b2, t.d, t.dm)[k % 3], 3) for x in (200, 360) for k in range(3 if x == 200 else 2)) + planta + arquivo(1560) + arquivo(1720) + varios(l(f"M{x} 700 H{x + 130}", t.d, 9) + r(x - 6, 690, 12, 70, t.c2) + r(x + 124, 690, 12, 70, t.c2) for x in (560,)) + r(0, 750, W, 330, t.c2)

def corrida(t):          # avenida fechada, sombra convidada
    xadrez = varios(r(500 + k % 24 * 38.5, 100 + k // 24 * 38, 38.5, 38, t.c2 if (k + k // 24) % 2 else CREME) for k in range(72))
    torcida = varios(c(x, y, 24, (t.d, t.b2, t.dm, t.c)[(x // 60 + y // 70) % 4]) + r(x - 28, y + 20, 56, 60, (t.c, t.dm, t.b2, t.d)[(x // 60 + y // 70) % 4], 18) for y in (470, 540, 610) for x in (*range(190 + y // 70 % 2 * 30, 460, 60), *range(1470 + y // 70 % 2 * 30, 1760, 60)))
    onibus = r(1150, 480, 270, 20, t.d, 6) + r(1165, 500, 12, 260, t.c2) + r(1395, 500, 12, 260, t.c2) + r(1185, 640, 200, 16, t.c, 6)
    return fundo(t.b) + c(330, 190, 78, t.d) + e(1560, 180, 130, 30, t.b2) + varios(predio(x, y, w, t.a, t.b, n) for x, y, w, n in ((560, 280, 200, 3), (1160, 260, 230, 3))) + varios(arvore(x, 700, 1.3, t.a, t.b, t.c) for x in (250, 1680)) + r(0, 640, W, 440, t.c) + torcida + r(170, 660, 310, 90, t.dm) + r(1450, 660, 330, 90, t.dm) \
        + r(480, 90, 26, 670, t.c2) + r(1414, 90, 26, 670, t.c2) + xadrez + onibus + r(0, 745, W, 335, t.c2) + varios(l(f"M{960 + d} 745 L{960 + d * 3} 1080", t.b2, 8) for d in (-400, -200, 0, 200, 400))

def forum(t):            # este mesmo fórum, com frutas
    coluna = lambda x: r(x, 130, 90, 630, t.b2) + varios(r(x + 14 + k * 24, 170, 10, 550, t.b) for k in range(3)) + r(x - 18, 110, 126, 40, t.b, 8) + r(x - 18, 716, 126, 50, t.b, 8)
    fruteira = lambda x: c(x - 34, 520, 32, t.d) + c(x + 30, 516, 34, t.dm) + c(x, 486, 32, t.d) + f(f"M{x - 86} 540 H{x + 86} Q{x + 66} 600 {x} 600 Q{x - 66} 600 {x - 86} 540 Z", t.c2) + r(x - 12, 596, 24, 30, t.c2) + r(x - 60, 624, 120, 140, t.c, 6)
    diploma = lambda x, y, g: f'<g transform="rotate({g} {x} {y})">' + quadro(x, y, 150, 116, t.d, t.b2, l(f"M{x + 40} {y + 44} H{x + 110} M{x + 34} {y + 66} H{x + 90}", t.c, 7) + c(x + 112, y + 82, 13, t.d)) + '</g>'
    return fundo(t.a) + r(0, 0, W, 90, t.c2) + r(0, 84, W, 16, t.d) + varios(r(x, 100, 5, 660, t.c) for x in range(80, W, 160)) + coluna(200) + coluna(640) + coluna(1190) + coluna(1630) + diploma(330, 200, -4) + diploma(480, 240, 5) + diploma(350, 360, 3) + diploma(1330, 210, 4) + diploma(1470, 250, -6) + diploma(1360, 370, -3) + fruteira(480) + fruteira(1450) + r(0, 750, W, 330, t.c2)

def banheiro(t):         # luz de interrogatório
    espelho = lambda x: r(x, 150, 330, 300, t.c2, 20) + r(x + 20, 170, 290, 260, t.b2, 10) + f(f"M{x + 60} 430 L{x + 180} 170 H{x + 240} L{x + 120} 430 Z", mistura(t.b2, "#FFFFFF", .5)) + varios(c(x + 35 + k * 65, 130, 24, t.d) + c(x + 35 + k * 65, 130, 12, CREME) for k in range(5))
    pia = lambda x: f(f"M{x - 120} 560 H{x + 120} Q{x + 110} 660 {x} 664 Q{x - 110} 660 {x - 120} 560 Z", t.b2) + r(x - 140, 546, 280, 26, CREME, 10) + r(x - 26, 660, 52, 100, t.b) + l(f"M{x} 546 V506 Q{x} 486 {x + 24} 486 Q{x + 44} 488 {x + 44} 510", t.c2, 14)
    cort = varios(f(f"M{x} 130 H{x + 46} V700 Q{x + 23} 716 {x} 700 Z", t.dm if k % 2 else t.d) for k, x in enumerate(range(1520, 1790, 46))) + r(1490, 112, 430, 18, t.c2, 9)
    return fundo(t.a) + azulejos(t, 0, 760, 80) + r(0, 470, W, 22, t.c2) + espelho(300) + espelho(1160) + pia(465) + pia(1325) + cort + l("M640 600 H740", t.c2, 12) + r(655, 600, 70, 110, t.d, 6) + r(0, 750, W, 330, t.c2)

def vale(t):             # sem eco, por enquanto
    pinheiro = lambda x, y, s: varios(f(f"M{x} {y - 200 * s + k * 50 * s:.0f} L{x + (34 + k * 16) * s:.0f} {y - 120 * s + k * 50 * s:.0f} H{x - (34 + k * 16) * s:.0f} Z", t.c2) for k in range(3)) + r(x - 9, y - 24, 18, 40, t.c2)
    onda = varios(l(f"M{x + d * k * 34} {250 - k * 26} Q{x + d * (k * 34 + 34)} 320 {x + d * k * 34} {390 + k * 26}", t.d, 10) for x, d in ((640, -1), (1280, 1)) for k in range(3))
    return fundo(t.b2) + c(1500, 180, 76, t.d) + e(420, 160, 140, 30, CREME) + e(500, 136, 80, 38, CREME) + f("M0 520 L220 260 L420 480 L640 200 L860 460 L1060 240 L1300 500 L1520 280 L1920 560 V1080 H0 Z", t.b) + f("M640 200 L718 292 L676 282 L640 316 L604 280 L570 290 Z M1060 240 L1138 326 L1090 318 L1060 350 L1020 316 L990 322 Z M1520 280 L1610 342 L1556 340 L1520 376 L1480 338 L1452 344 Z M220 260 L292 340 L240 330 L210 356 L152 340 Z", CREME) \
        + onda + f("M0 620 L300 420 L560 600 L800 480 L1100 640 L1400 460 L1680 610 L1920 500 V1080 H0 Z", t.a) + f("M0 700 Q500 600 960 690 Q1420 600 1920 700 V1080 H0 Z", t.c) + varios(pinheiro(x, y, s) for x, y, s in ((210, 750, 1.2), (320, 760, .9), (560, 750, 1.1), (680, 765, .8), (1220, 760, .9), (1330, 750, 1.2), (1600, 765, .9), (1720, 750, 1.3)))

def lavanderia(t):       # assembleia permanente
    roupa = lambda x, y, k: (f(f"M{x} {y} H{x + 110} L{x + 150} {y + 44} L{x + 122} {y + 68} L{x + 104} {y + 52} V{y + 150} H{x + 6} V{y + 52} L{x - 12} {y + 68} L{x - 40} {y + 44} Z", (t.d, t.b2)[k % 2]) if k % 3 else f(f"M{x} {y} H{x + 110} L{x + 118} {y + 170} H{x + 68} L{x + 55} {y + 60} L{x + 42} {y + 170} H{x - 8} Z", t.dm)) + r(x + 10, y - 16, 10, 30, t.c2) + r(x + 90, y - 16, 10, 30, t.c2)
    maquina = lambda x: r(x, 540, 210, 220, t.b2, 14) + r(x, 540, 210, 46, t.b, 14) + c(x + 105, 672, 66, t.c2) + c(x + 105, 672, 48, t.a) + f(f"M{x + 60} 676 Q{x + 82} 656 {x + 105} 676 Q{x + 128} 696 {x + 150} 676 Q{x + 146} 718 {x + 105} 720 Q{x + 64} 718 {x + 60} 676 Z", t.d) + c(x + 170, 563, 11, t.d) + c(x + 140, 563, 11, t.c2)
    placa = lambda x, y, g, d: f'<g transform="rotate({g} {x} {y + 200})">' + r(x - 6, y, 12, 230, t.c2) + r(x - 70, y - 40, 140, 100, t.d, 8) + d + '</g>'
    return fundo(t.a) + varios(r(x, 0, 80, 760, t.b) for x in range(0, W, 160)) + l("M0 110 Q960 200 1920 110", t.c2, 7) + varios(roupa(x, y, k) for k, (x, y) in enumerate(((230, 146), (420, 152), (620, 158), (1190, 158), (1390, 152), (1580, 144)))) + placa(290, 420, -8, l("M262 430 L284 452 L322 408", CREME, 13)) + placa(700, 440, 7, c(700, 450, 28, CREME) + l("M700 450 V434 M700 450 H712", t.c2, 7)) + placa(1240, 430, -6, l("M1206 418 H1274 M1206 442 H1250", CREME, 12)) + placa(1660, 420, 9, l("M1632 408 L1688 452 M1688 408 L1632 452", CREME, 13)) \
        + maquina(380) + maquina(1330) + r(0, 750, W, 330, t.c2)

def horta(t):            # camisas quase no ponto
    pe_ = lambda x, y, s, cor: f'<g transform="translate({x} {y}) scale({s})">' + l("M0 0 V-90", t.c2, 10) + f("M0 -20 Q-50 -60 -70 -20 Q-30 0 0 -20 Z M0 -30 Q50 -70 70 -30 Q30 -10 0 -30 Z", t.c2) + f("M-34 -180 L0 -168 L34 -180 L76 -150 L60 -122 L40 -134 V-76 H-40 V-134 L-60 -122 L-76 -150 Z", cor) + '</g>'
    cerca = varios(f(f"M{x} 560 V400 L{x + 26} 366 L{x + 52} 400 V560 Z", t.b2) for x in range(0, W, 76)) + r(0, 430, W, 20, CREME) + r(0, 510, W, 20, CREME)
    casa = f("M1290 250 L1450 130 L1610 250 Z", t.d) + r(1320, 246, 260, 200, t.b2) + r(1360, 290, 70, 60, t.c, 4) + r(1480, 290, 60, 150, t.c2, 4)
    return fundo(t.b) + c(420, 190, 80, t.d) + e(700, 160, 120, 28, t.b2) + e(1190, 130, 110, 26, t.b2) + f("M0 380 Q480 280 960 370 Q1440 280 1920 380 V700 H0 Z", t.a) + casa + cerca + f("M0 540 H1920 V1080 H0 Z", t.c) + varios(e(960, y, 1100, 15, t.c2) for y in (606, 680, 756)) \
        + varios(pe_(x, 604, .85, (CREME, t.d, t.b2)[k % 3]) for k, x in enumerate((240, 400, 560, 720, 1200, 1360, 1520, 1680))) + varios(pe_(x, 752, 1.15, (t.d, t.b2, CREME)[k % 3]) for k, x in enumerate((640, 1230)))

# Cor da parede e cor de destaque de cada caso, na ordem dos números.
CENARIOS = [(rua, "#5B7DA6", "#F0B04A"), (praca, "#6FAE7E", "#D98A4A"), (padaria, "#C98A5B", "#F0C070"), (deposito, "#6A5B9A", "#F07A8C"), (gaveta, "#B5705F", "#F4C062"),
            (escritorio, "#7C8FA0", "#E58A5C"), (sala, "#4F8C8A", "#F2A65A"), (festa, "#6B3F8F", "#F05F8C"), (avenida, "#6D7FB0", "#F26B6B"), (alfabeto, "#4E9A94", "#F6BE4F"),
            (monumento, "#7FA0B8", "#E8A13C"), (cozinha, "#D08F6A", "#5FB8A4"), (mirante, "#4C94C4", "#C9713F"), (reparticao, "#6C8A94", "#D7A24A"), (corrida, "#E09A62", "#D9485F"),
            (forum, "#9C6A6A", "#EDB84C"), (banheiro, "#6FB3B8", "#EE8FA0"), (vale, "#7D7FC0", "#F5B25E"), (lavanderia, "#5F9FC0", "#E8576F"), (horta, "#86B45F", "#F0A93E")]

def cenario(k):
    desenho, base, destaque = CENARIOS[k]
    return desenho(Tons(base, destaque))
