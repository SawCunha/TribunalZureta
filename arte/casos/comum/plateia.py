"""A plateia, num camarote à direita, e a seta do painel. O estado se lê pela forma: placas de polegar, sobrancelhas e boca, sem depender de cor."""
from traco import *

VULTO, CONTORNO = "#2A0E33", CREME_ESC   # silhueta escura com borda clara: destaca da cortina de todo caso

def polegar(cor=TINTA):   # para cima, em volta de (0, 0)
    return forma("M-3 -2 L4 -22 Q15 -23 13 -10 L11 -4 H18 Q24 -3 22 4 L18 18 Q16 22 10 22 H-3 Z", cor, 0) + caixa(-20, -3, 13, 25, 4, cor, 0)

def placa(x, y, giro, haste):
    """giro: 0 aprova, 180 reprova, 90 fica em cima do muro."""
    # O polegar para baixo é espelhado, e não girado, para a mão continuar do mesmo lado.
    mao = f'<g transform="scale(1 -1)">{polegar()}</g>' if giro == 180 else girar(polegar(), giro, 0, 0)
    return linha(f"M{x} {y + 30} L{haste[0]} {haste[1]}", 17) + linha(f"M{x} {y + 30} L{haste[0]} {haste[1]}", 7, MADEIRA_CLARA) + circ(x, y, 35, CREME, 7) + por(mao, x, y, 1.05)

CHAPEUS = {
    "cartola": lambda x, y: forma(f"M{x - 25} {y - 26} V{y - 70} H{x + 25} V{y - 26} Z", VULTO, 0) + linha(f"M{x - 25} {y - 28} V{y - 70} H{x + 25} V{y - 28}", 5, CONTORNO) + linha(f"M{x - 42} {y - 27} H{x + 42}", 15, CONTORNO) + linha(f"M{x - 41} {y - 27} H{x + 41}", 7, VULTO),
    "coque": lambda x, y: f'<circle cx="{x}" cy="{y - 48}" r="19" fill="{VULTO}" stroke="{CONTORNO}" stroke-width="5"/>',
    "topete": lambda x, y: f'<path d="M{x - 27} {y - 22} L{x - 30} {y - 54} L{x - 9} {y - 40} L{x + 2} {y - 64} L{x + 12} {y - 40} L{x + 32} {y - 52} L{x + 27} {y - 22} Z" fill="{VULTO}" stroke="{CONTORNO}" stroke-width="5" stroke-linejoin="round"/>',
}

def rosto(x, y, humor, espanto):
    if espanto: return "".join(circ(x + s * 15, y - 7, 9, CREME, 0) + circ(x + s * 15, y - 7, 4, VULTO, 0) for s in (-1, 1)) + elip(x, y + 18, 9, 12, CREME, 0)
    if humor == "favor": return "".join(linha(f"M{x + s * 15 - 9} {y - 2} Q{x + s * 15} {y - 16} {x + s * 15 + 9} {y - 2}", 6, CREME) for s in (-1, 1)) + forma(f"M{x - 17} {y + 9} H{x + 17} Q{x + 14} {y + 28} {x} {y + 28} Q{x - 14} {y + 28} {x - 17} {y + 9} Z", CREME, 0)
    olhos_ = "".join(circ(x + s * 14, y - 2, 6, CREME, 0) for s in (-1, 1))
    if humor == "contra": return olhos_ + "".join(linha(f"M{x + s * 25} {y - 20} L{x + s * 6} {y - 11}", 6, CREME) for s in (-1, 1)) + linha(f"M{x - 13} {y + 23} Q{x} {y + 8} {x + 13} {y + 23}", 6, CREME)
    return olhos_ + linha(f"M{x - 23} {y - 15} H{x - 6}", 6, CREME) + linha(f"M{x + 6} {y - 19} Q{x + 14} {y - 27} {x + 23} {y - 19}", 6, CREME) + linha(f"M{x - 12} {y + 17} H{x + 12}", 6, CREME)

def vulto(x, y, chapeu, humor, espanto):
    corpo = f'<path d="M{x - 58} 420 V{y + 78} Q{x - 54} {y + 38} {x} {y + 34} Q{x + 54} {y + 38} {x + 58} {y + 78} V420 Z" fill="{VULTO}" stroke="{CONTORNO}" stroke-width="5"/>'
    cabeca = f'<circle cx="{x}" cy="{y}" r="37" fill="{VULTO}" stroke="{CONTORNO}" stroke-width="5"/>'
    return corpo + cabeca + CHAPEUS[chapeu](x, y) + rosto(x, y, humor, espanto)

def plateia(humores, espanto=False):   # 230x420; abaixo de 360 o balcão tapa
    """humores: o de quem está atrás, à esquerda e à direita."""
    giro = {"contra": 180, "meio": 90, "favor": 0}
    pessoas = ((115, 142, "coque", (115, 39), (115, 160)), (60, 236, "cartola", (39, 130), (22, 330)), (170, 236, "topete", (191, 130), (208, 330)))
    s = ""
    for (x, y, chapeu, lugar, mao), humor in zip(pessoas, humores):
        s += placa(*lugar, giro[humor], mao) + vulto(x, y, chapeu, humor, espanto)
    return s

ESTADOS = {"contra": ("contra",) * 3, "dividida": ("meio", "favor", "contra"), "favor": ("favor",) * 3}

def seta():               # 48x48, para baixo: o medidor caiu
    return forma("M16 5 H32 V22 H44 L24 44 L4 22 H16 Z", ROSA, 6)
