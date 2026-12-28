"""O que a sala mostra por um instante: sombras, a luz da sentença, o balão de pensar, o que o martelo levanta e os papéis da derrota.
Tudo chapado e sem letras. O jogo decide a transparência, então aqui a cor é cheia."""
from traco import *


def sombra(): return elip(150, 20, 150, 20, TINTA, 0)

def luz():
    """Escurece a sala e deixa de fora um facho sobre o juiz. É uma forma só, sem furo, que o importador não garante."""
    return f'<path d="M0 0 H800 L610 800 Q960 960 1310 800 L1120 0 H1920 V1080 H0 Z" fill="{TINTA}"/>'

def balao():
    """Os três pontinhos entram por cima, um por um. A ponta desce para a cabeça do juiz."""
    return circ(24, 124, 9, CREME, 7) + circ(46, 102, 13, CREME, 7) + forma("M58 84 Q22 78 30 50 Q36 18 74 22 Q104 -2 136 20 Q178 18 180 52 Q178 86 136 86 Q98 104 58 84 Z", CREME, 9)

def poeira(): return forma("M22 74 Q2 70 8 50 Q14 32 32 38 Q40 14 62 24 Q86 22 86 46 Q100 58 86 72 Q78 82 62 76 Q42 86 22 74 Z", mistura(CREME, OURO, .3), 7)

def folha_solta(): return forma("M16 20 L70 10 L84 74 L28 86 Z", CREME, 7) + linha("M32 34 L62 28 M36 50 L66 44 M40 66 L58 62", 6, mistura(CREME, TINTA, .45))

def estrela():
    p = [(48 + (40 if k % 2 == 0 else 18) * math.sin(k * math.pi / 5), 50 - (40 if k % 2 == 0 else 18) * math.cos(k * math.pi / 5)) for k in range(10)]
    return forma("M" + " L".join(f"{x:.1f} {y:.1f}" for x, y in p) + " Z", OURO, 7)

def suor(): return gota(24, 30, .85, AZUL, 7)

def folha_carimbada():
    """Um xis no carimbo: a pena não depende só da cor."""
    return (forma("M14 12 H122 V156 H14 Z", CREME, 8) + linha("M32 36 H104 M32 56 H92 M32 76 H104", 7, mistura(CREME, TINTA, .45))
            + girar(circ(82, 114, 30, ROSA, 6) + linha("M70 102 L94 126 M94 102 L70 126", 8, CREME), -12, 82, 114))


EFEITOS = {"sombra": (300, 40, sombra), "luz": (1920, 1080, luz), "balao": (190, 140, balao), "poeira": (96, 96, poeira), "papel": (96, 96, folha_solta),
           "estrela": (96, 96, estrela), "suor": (48, 60, suor), "folha": (136, 168, folha_carimbada)}
