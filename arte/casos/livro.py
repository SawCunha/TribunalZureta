"""O regulamento: o livro aberto, a capa que vira, a orelha dos capítulos, o lacre dos artigos por descobrir
e um símbolo por capítulo. Sem letras: os textos são da tela."""
from traco import *

PAPEL, PAPEL_ESC = "#FFF3D6", "#EBD3A2"

def aberto():            # 1500x920
    return (caixa(20, 34, 1460, 866, 34, VINHO, 12) + caixa(44, 52, 1412, 826, 22, OURO, 7)
            + "".join(forma(f"M750 {58 + k * 7} Q560 {28 + k * 7} 62 {44 + k * 7} V{846 + k * 6} Q560 {830 + k * 6} 750 {862 + k * 4} Q940 {830 + k * 6} 1438 {846 + k * 6} V{44 + k * 7} Q940 {28 + k * 7} 750 {58 + k * 7} Z", PAPEL_ESC, 5) for k in (2, 1))
            + forma("M750 58 Q560 28 62 44 V840 Q560 824 750 858 Q940 824 1438 840 V44 Q940 28 750 58 Z", PAPEL, 8)
            + forma("M750 58 Q700 48 668 46 V836 Q712 846 750 858 Z", PAPEL_ESC, 0) + forma("M750 58 Q790 48 812 46 V838 Q780 846 750 858 Z", "#F6E4BC", 0)
            + linha("M750 58 V858", 7))

def capa_do_livro():     # 740x920, a capa fechada
    return (caixa(12, 24, 716, 876, 34, CARMIM, 12) + linha("M94 64 H646 Q688 64 688 106 V818 Q688 860 646 860 H94 Z", 9, OURO) + caixa(12, 24, 62, 876, 20, CARMIM_ESC, 8)
            + "".join(circ(x, y, 17, OURO, 7) for x in (100, 652) for y in (104, 820))
            + circ(384, 400, 170, OURO, 12) + circ(384, 400, 136, VINHO, 8) + olhos_do_livro() + linha("M318 470 Q384 516 450 470", 11, OURO))

def olhos_do_livro():
    return circ(330, 384, 42, CREME, 9) + circ(438, 384, 42, CREME, 9) + circ(342, 392, 15, TINTA, 0) + circ(426, 392, 15, TINTA, 0)

def folha():             # 700x800, a folha que vira
    return forma("M4 10 Q300 -8 690 8 V786 Q300 772 4 794 Z", PAPEL, 8) + "".join(linha(f"M90 {y} H{610 - y % 170}", 9, PAPEL_ESC) for y in range(130, 700, 62))

def lacre():             # 96x96
    return circ(48, 48, 38, CARMIM, 7) + circ(48, 48, 28, CARMIM_ESC, 0) + caixa(33, 45, 30, 23, 5, CREME, 5) + linha("M39 45 V38 Q39 29 48 29 Q57 29 57 38 V45", 5, CREME) + circ(48, 56, 3.5, TINTA, 0)

def livrinho():          # 170x150, o botão que fica no mural
    return (girar(caixa(12, 12, 146, 128, 20, CREME, 0) + caixa(22, 22, 126, 108, 12, CARMIM, 8) + caixa(36, 104, 112, 18, 4, PAPEL, 5) + caixa(22, 22, 20, 108, 8, CARMIM_ESC, 6)
            + circ(94, 64, 27, OURO, 6) + circ(85, 61, 8, CREME, 4) + circ(103, 61, 8, CREME, 4) + circ(87, 62, 3, TINTA, 0) + circ(101, 62, 3, TINTA, 0) + linha("M84 76 Q94 83 104 76", 4), -7, 85, 75))

# Um símbolo por capítulo, 96x96.
def linguagem(): return forma("M12 24 Q12 12 24 12 H72 Q84 12 84 24 V50 Q84 62 72 62 H44 L24 82 L28 62 H24 Q12 62 12 50 Z", MENTA, 7) + linha("M28 30 H68 M28 44 H54", 6)
def etiqueta(): return caixa(28, 14, 40, 44, 5, ROXO, 7) + caixa(12, 56, 72, 14, 7, ROXO, 7) + caixa(29, 42, 38, 11, 0, OURO, 5)
def prova(): return circ(40, 40, 26, CREME, 8) + circ(40, 40, 17, AZUL, 0) + linha("M60 60 L82 82", 15) + linha("M61 61 L81 81", 7, OURO)
def contraditorias(): return linha("M14 34 H70 M56 18 L74 34 L56 50", 17) + linha("M82 66 H26 M40 50 L22 66 L40 82", 17) + linha("M14 34 H70 M56 18 L74 34 L56 50", 8, ROSA) + linha("M82 66 H26 M40 50 L22 66 L40 82", 8, OURO)

LIVRO = {"livro": (1500, 920, aberto), "capa": (740, 920, capa_do_livro), "folha": (700, 800, folha), "lacre": (96, 96, lacre), "livrinho": (170, 150, livrinho),
         "linguagem": (96, 96, linguagem), "etiqueta": (96, 96, etiqueta), "prova": (96, 96, prova), "contraditorias": (96, 96, contraditorias)}
