"""O objeto do crime de cada caso, em 400x400: fica na mesa de provas e na foto do mural.
Só mostra o que a narração já conta; nunca o segredo do Bandido nem qual prova é falsa."""
from traco import *

VIDRO = "#BFE4F2"


def nuvem():             # estacionada no parquímetro, por um barbante
    return (caixa(312, 232, 18, 150, 5, CINZA_ESC) + caixa(284, 378, 74, 14, 5, CINZA_ESC, 7) + forma("M282 244 V186 Q282 156 321 156 Q360 156 360 186 V244 Z", CINZA) + caixa(298, 178, 46, 24, 5, ROSA, 6) + circ(321, 224, 7, OURO, 5)
        + linha("M196 236 Q210 330 268 318 Q300 308 322 292", 6, CREME_ESC) + circ(322, 292, 9, CREME_ESC, 6)
        + forma("M72 246 Q22 238 30 188 Q38 148 82 152 Q88 88 152 90 Q206 88 220 138 Q278 132 280 188 Q280 240 226 246 Z", CINZA_CLARO) + linha("M112 134 Q124 116 148 116", 9, BRANCO)
        + olho(124, 186, 27, .7, .2, CINZA, .3) + olho(188, 186, 27, .7, .2, CINZA, .3) + linha("M146 226 H172", 8) + gota(84, 290, .8) + gota(134, 326, .8) + gota(180, 284, .6))

def contrato():          # contrato com pata e o saquinho de milho
    grao = lambda x, y: circ(x, y, 11, OURO, 6)
    return (girar(papel(58, 40, 206, 276, 5) + pata(118, 262, 1.6, CARMIM), -7, 160, 180)
        + forma("M222 216 Q180 352 236 372 H330 Q382 352 344 216 Z", CREME_ESC) + forma("M214 200 L236 178 L258 198 L282 176 L306 198 L332 178 L352 204 L342 230 H224 Z", CREME_ESC) + linha("M222 226 H346", 13, CARMIM)
        + girar(forma("M262 334 Q250 286 282 260 Q314 286 302 334 Z", OURO, 7) + linha("M270 296 H296 M268 314 H298 M282 268 V332", 4, OURO_ESC) + forma("M252 338 Q252 304 282 338 Q312 304 312 338 Q282 356 252 338 Z", MENTA_ESC, 6), 8, 282, 300)
        + grao(190, 368) + grao(160, 380) + grao(372, 372))

def pote():              # cheiro dentro, tampa fechada
    return (forma("M92 128 Q74 150 74 184 V346 Q74 382 112 382 H288 Q326 382 326 346 V184 Q326 150 308 128 Z", VIDRO) + forma("M90 222 Q144 196 200 222 Q256 248 310 220 V342 Q310 366 286 366 H114 Q90 366 90 342 Z", "#F6CE86", 0)
        + linha("M136 336 Q104 300 136 274 Q168 250 140 218 M200 340 Q168 300 200 272 Q232 246 204 204 M264 336 Q232 300 264 274 Q296 250 268 218", 10, OURO_ESC) + linha("M96 190 V310", 10, BRANCO)
        + caixa(76, 72, 248, 60, 14, CARMIM) + linha("M112 88 V116 M150 88 V116 M250 88 V116 M288 88 V116", 7, ROSA) + girar(caixa(136, 178, 128, 62, 8, CREME, 7) + espiral(200, 208, 20, 2.1, 6), -5, 200, 208)
        + brilho(338, 84, 22, OURO) + brilho(58, 226, 18, CREME))

def casaco():            # dias pendurados no forro, como relógios
    dia = lambda x, y, cor, g: girar(caixa(x, y, 46, 52, 6, CREME, 6) + caixa(x, y, 46, 17, 5, cor, 6) + linha(f"M{x + 12} {y + 30} H{x + 34} M{x + 12} {y + 41} H{x + 26}", 5, CREME_ESC), g, x + 23, y)
    return (linha("M200 60 V38 Q200 18 218 22 Q234 30 220 44", 8) + forma("M146 74 Q200 48 254 74 L344 122 L384 332 L330 352 V386 H70 V352 L16 332 L56 122 Z", MADEIRA_ESC)
        + forma("M150 82 L200 190 L250 82 L326 126 V374 H74 V126 Z", ROXO, 7) + forma("M186 160 H214 V386 H186 Z", TINTA, 0) + forma("M150 80 L190 218 L112 176 L122 144 L98 124 Z", MADEIRA, 7) + forma("M250 80 L210 218 L288 176 L278 144 L302 124 Z", MADEIRA, 7)
        + dia(92, 206, ROSA, -5) + dia(134, 240, MENTA, 4) + dia(88, 294, OURO, 3) + dia(224, 232, AZUL, -4) + dia(268, 204, ROSA, 6) + dia(262, 292, MENTA, -3) + elip(147, 326, 0, 0, OURO, 0) + circ(281, 322, 9, MADEIRA, 0))

def meias():             # recém-casadas, de pares diferentes
    m = "M0 0 H78 V150 Q78 172 96 184 L134 208 Q156 226 142 252 Q126 276 92 264 L22 226 Q0 212 0 186 Z"
    xadrez = forma(m, MENTA_ESC) + linha("M20 44 V222 M56 44 V250 M4 84 H74 M4 130 H74 M8 182 H88", 7, OURO) + linha("M92 224 L132 252 M104 196 L88 256", 6, OURO) + caixa(-6, -8, 90, 44, 10, OURO) + olhos(40, 84, 19, 21, .8, 0) + sorriso(42, 112, 13, 12, 6)
    ginastica = forma(m, BRANCO) + forma("M4 188 Q4 210 24 222 L48 236 L56 196 L4 170 Z", CINZA_CLARO, 0) + linha("M4 46 H74", 11, ROSA) + linha("M4 64 H74", 11, AZUL_ESC) + caixa(-6, -8, 90, 44, 10, BRANCO) + olhos(40, 104, 19, 21, .8, 0) + sorriso(42, 132, 13, 12, 6)
    veu = forma("M-8 4 Q-54 70 -40 176 Q-10 158 -2 170 Z", "#E2F4FA", 7) + "".join(circ(x, y, 11, c, 6) for x, y, c in ((6, -14, ROSA), (30, -22, OURO), (54, -20, ROSA), (76, -12, OURO)))
    return por(xadrez, 60, 116, .98) + por(veu + ginastica, 0, 0, .98).replace("translate(0 0)", "translate(344 116) scale(-1 1)") + coracao(200, 72, 1.5) + coracao(146, 42, .7, OURO) + coracao(256, 40, .7, OURO)

def atestado():          # bocejo carimbado
    return (girar(caixa(72, 26, 256, 340, 12, CREME) + caixa(72, 26, 256, 46, 12, AZUL_ESC) + linha("M188 49 H212 M200 37 V61", 9, CREME) + circ(200, 176, 86, OURO)
        + linha("M134 144 Q152 160 170 146 M230 146 Q248 160 266 144 M132 116 L160 108 M268 116 L240 108", 9) + elip(200, 210, 36, 42, CARMIM_ESC) + forma("M174 230 Q200 204 226 230 Q216 246 200 246 Q184 246 174 230 Z", ROSA, 0) + gota(278, 176, .6)
        + linha("M104 294 H296 M104 320 H226", 8, CREME_ESC), 4) + carimbo(284, 322, 46) + linha("M56 116 Q38 96 56 78 M34 134 Q4 98 34 60", 8, CREME) + linha("M352 120 Q370 100 352 82 M374 138 Q396 100 374 66", 8, CREME))

def sofa():              # a setenta por hora
    return (linha("M8 150 H64 M0 206 H44 M10 262 H52 M0 318 H60", 10, CREME) + girar(caixa(96, 124, 262, 150, 34, ROSA) + linha("M184 134 V230 M270 134 V230", 7) + caixa(112, 218, 232, 72, 20, "#F2708C") + linha("M228 222 V286", 7)
        + caixa(72, 186, 62, 122, 26, ROSA) + caixa(322, 186, 62, 122, 26, ROSA) + circ(120, 330, 27, TINTA) + circ(120, 330, 11, CINZA_CLARO, 0) + circ(336, 330, 27, TINTA) + circ(336, 330, 11, CINZA_CLARO, 0)
        + circ(354, 224, 14, OURO, 7) + girar(caixa(204, 150, 48, 104, 12, CINZA_ESC, 8) + circ(228, 172, 9, ROSA, 0) + "".join(circ(x, y, 6, CREME, 0) for x in (217, 239) for y in (198, 216, 234)), 18, 228, 200), -7, 230, 250)
        + circ(52, 368, 20, CREME, 7) + circ(92, 380, 12, CREME, 6) + circ(18, 382, 11, CREME, 6))

def silencio():          # mala com doze metros de silêncio
    return (mala(AZUL_ESC, CARMIM, 168) + olho(164, 230, 24, 0, .3) + olho(236, 230, 24, 0, .3) + linha("M148 296 H252", 12) + "".join(linha(f"M{x} 284 L{x + 12} 308 M{x + 12} 284 L{x} 308", 6, CREME) for x in (156, 182, 208, 234))
        + nota(82, 84, 1.1) + nota(316, 80, 1.1) + linha("M44 124 L120 34 M280 124 L356 34", 19) + linha("M44 124 L120 34 M280 124 L356 34", 9, ROSA))

def semaforo():          # corado e condecorado
    return (caixa(186, 326, 28, 70, 4, CINZA_ESC) + "".join(forma(f"M{200 + s * 74} {y} L{200 + s * 122} {y + 8} L{200 + s * 74} {y + 44} Z", CINZA_ESC, 8) for s in (-1, 1) for y in (44, 142, 240)) + caixa(118, 14, 164, 318, 40, "#3A3450")
        + circ(200, 72, 41, ROSA) + circ(200, 172, 41, "#8A6420") + circ(200, 272, 41, "#1F6B58") + olhos(200, 68, 16, 18, .2, -.6) + linha("M190 96 Q200 104 210 96", 6)
        + elip(152, 96, 12, 8, "#FF9DB0", 0) + elip(248, 96, 12, 8, "#FF9DB0", 0) + forma("M246 218 L268 218 L300 290 L276 300 Z", AZUL, 7) + forma("M318 218 L296 218 L264 290 L288 300 Z", CARMIM, 7) + circ(282, 318, 34, OURO) + brilho(282, 318, 20, CREME, 5)
        + coracao(78, 52, .9) + coracao(334, 70, .7) + coracao(54, 116, .55, OURO))

def mala_da_letra():     # algo dobrado empurra a tampa, e a mala anda em zigue-zague
    alca = "M150 122 V92 Q150 78 164 78 H236 Q250 78 250 92 V122"
    return (linha("M26 390 L84 362 L142 390 L200 362 L258 390 L316 362 L374 390", 9, CREME) + girar(linha(alca, 24) + linha(alca, 9, CREME_ESC) + caixa(44, 120, 312, 216, 22, OURO_ESC) + "".join(caixa(x, y, 46, 42, 10, MADEIRA, 7) for x in (44, 310) for y in (120, 294))
        + forma("M134 146 H266 V184 L190 270 H266 V310 H134 V272 L210 186 H134 Z", OURO, 8) + olhos(200, 168, 15, 17, .8, 0) + caixa(276, 200, 62, 46, 8, CREME, 7) + linha("M288 216 H326 M288 230 H312", 6, ROSA) + linha("M44 228 H112 M288 270 H352", 7), -7)
        + linha("M20 84 L44 108 M8 138 H34 M66 48 L78 78", 9, CREME))

def estatua():           # tombada como patrimônio, às gargalhadas
    b, be = "#5FA88C", "#3E7F69"
    return (caixa(96, 330, 208, 56, 8, CINZA) + caixa(124, 344, 152, 26, 5, OURO, 6) + forma("M108 332 Q102 260 168 246 H232 Q298 260 292 332 Z", b) + forma("M178 250 L200 286 L222 250 Z", be, 7) + circ(256, 292, 13, OURO, 6)
        + circ(200, 166, 78, b) + linha("M150 150 Q166 134 182 150 M218 150 Q234 134 250 150", 9) + forma("M156 190 Q200 204 244 190 Q240 240 200 240 Q160 240 156 190 Z", CARMIM_ESC, 8) + forma("M200 186 Q176 166 142 184 Q130 192 120 180 Q128 212 164 206 Q190 204 200 192 Q210 204 236 206 Q272 212 280 180 Q270 192 258 184 Q224 166 200 186 Z", be, 7)
        + forma("M94 122 Q200 78 306 122 Q200 146 94 122 Z", be) + forma("M144 108 Q146 42 200 46 Q254 42 256 108 Q200 124 144 108 Z", b) + gota(120, 154, .6) + gota(284, 156, .6)
        + girar(forma("M310 338 Q270 250 330 170 Q380 236 340 330 Z", CREME, 8) + linha("M330 200 L324 376", 7) + linha("M328 250 L346 232 M326 284 L306 268 M326 304 L350 288", 5), 18, 330, 270)
        + linha("M70 100 L46 84 M56 150 H26 M72 200 L48 214", 9, CREME))

def geladeira():         # hipnotizada pela colher
    return (caixa(74, 366, 36, 26, 5, TINTA) + caixa(204, 366, 36, 26, 5, TINTA) + caixa(52, 18, 210, 354, 28, MENTA) + linha("M56 134 H258", 9) + linha("M80 48 V104", 13) + linha("M80 162 V236", 13)
        + olho_zureta(134, 84, 30) + olho_zureta(208, 84, 30) + forma("M126 168 Q170 182 214 168 Q212 222 170 222 Q128 222 126 168 Z", CARMIM_ESC, 8) + caixa(112, 250, 124, 88, 10, OURO_ESC, 8) + forma("M124 306 Q136 280 154 292 Q174 272 194 292 Q214 280 224 306 Z", ROSA, 6) + linha("M122 322 H226", 9, OURO)
        + linha("M330 8 L314 236", 6, CREME) + girar(caixa(306, 226, 18, 92, 8, CINZA_CLARO, 7) + elip(315, 338, 28, 38, CINZA_CLARO) + linha("M304 324 Q300 340 308 354", 6, BRANCO), 6, 315, 236) + linha("M264 330 Q274 356 294 364 M352 366 Q376 356 386 330", 8, CREME))

def cortina():           # bege, onde devia haver horizonte
    pregas = "".join(forma(f"M{52 + k * 50} 70 H{102 + k * 50} V{346 - k % 2 * 8} Q{77 + k * 50} {366 - k % 2 * 8} {52 + k * 50} {346 - k % 2 * 8} Z", CREME_ESC if k % 2 else "#E8CFA3", 7) for k in range(6))
    return (forma("M52 74 H352 V350 H52 Z", AZUL) + forma("M52 214 H352 V350 H52 Z", AZUL_ESC, 0) + pregas + forma("M210 90 Q196 250 256 352 L160 352 Q210 230 202 90 Z", AZUL, 8) + forma("M202 226 H215 Q226 300 250 346 H170 Q200 286 202 226 Z", AZUL_ESC, 0)
        + caixa(22, 46, 356, 22, 11, OURO) + circ(24, 57, 20, OURO) + circ(376, 57, 20, OURO) + "".join(circ(76 + k * 50, 66, 13, OURO_ESC, 6) for k in range(6)))

def guarda_chuva():      # aberto sem carimbo... ou quase
    return (linha("M200 60 V330 Q200 372 236 372 Q268 372 268 338", 24) + linha("M200 60 V330 Q200 372 236 372 Q268 372 268 338", 9, MADEIRA_CLARA) + linha("M200 24 V48", 14)
        + forma("M30 208 Q42 44 200 40 Q358 44 370 208 Q342 176 314 208 Q286 176 257 208 Q228 176 200 208 Q172 176 143 208 Q114 176 86 208 Q58 176 30 208 Z", ROXO) + forma("M143 208 Q142 92 200 40 Q258 92 257 208 Q228 176 200 208 Q172 176 143 208 Z", ROSA, 7) + linha("M86 208 Q92 96 200 42 M314 208 Q308 96 200 42", 6)
        + "".join(gota(x, y, .8) for x, y in ((44, 268), (108, 300), (70, 350), (340, 262), (312, 318), (362, 356))) + gota(40, 40, .7) + gota(356, 44, .7) + carimbo(200, 272, 30))

def tenis():             # medalha no corredor, lona para a sombra
    s = "M40 268 Q28 200 50 128 Q84 150 128 122 L214 196 Q258 226 322 230 Q366 236 366 268 Z"
    return (por(forma(s, "#3A1A34", 0) + "", 0, 562, 1).replace("translate(0 562) rotate(0) scale(1)", "translate(0 450) scale(1 -.6)") + olhos(176, 330, 21, 26, .3, -.7) + linha("M160 366 Q178 354 200 364", 7, CREME)
        + forma(s, ROSA) + forma("M50 128 Q84 150 128 122 L148 140 Q96 180 46 164 Z", CREME, 7) + linha("M146 158 L172 136 M170 180 L196 158 M194 200 L220 178", 8, CREME) + linha("M92 250 Q160 256 220 214", 10, OURO) + caixa(28, 256, 346, 30, 14, CREME)
        + forma("M250 12 H284 L318 98 L292 112 Z", AZUL_ESC, 7) + forma("M364 12 H330 L296 98 L322 112 Z", MENTA, 7) + circ(307, 138, 42, OURO) + circ(307, 138, 28, OURO_ESC, 0) + brilho(307, 138, 22, CREME, 5))

def diploma():           # carimbo de batata
    batata = "#C99355"
    return (girar(caixa(34, 52, 322, 236, 12, OURO) + caixa(58, 76, 274, 188, 6, CREME, 7) + por(forma("M-20 26 Q-24 -8 0 -8 Q24 -8 20 26 Q0 34 -20 26 Z", OURO, 6) + "".join(girar(forma("M-6 -6 L0 -30 L6 -6 Z", MENTA_ESC, 5), g, 0, 0) for g in (-32, 32, 0)), 195, 126)
        + linha("M108 184 H282 M92 208 H298 M132 232 H222", 8, CREME_ESC), -4) + forma("M246 276 L228 372 L262 350 L284 382 L296 280 Z", CARMIM, 8) + forma("M212 268 Q206 208 262 204 Q292 180 330 210 Q372 230 356 278 Q344 322 292 314 Q226 324 212 268 Z", batata)
        + circ(246, 244, 6, "#8A5A2C", 0) + circ(334, 288, 6, "#8A5A2C", 0) + circ(300, 218, 5, "#8A5A2C", 0) + olhos(284, 252, 17, 20, -.4, 0) + sorriso(284, 282, 15, 12, 7))

def reflexo():           # ainda sem cor, no espelho de mão
    return (caixa(178, 286, 44, 104, 18, ROXO) + circ(200, 160, 146, ROXO) + circ(200, 160, 116, VIDRO) + forma("M112 236 Q118 88 200 84 Q282 88 288 236 Q246 274 200 276 Q154 274 112 236 Z", "#F4F8FA", 7)
        + olho(166, 156, 31, 0, 0) + olho(234, 156, 31, 0, 0) + forma("M168 222 Q176 202 186 220 Q194 202 202 220 Q210 202 218 220 Q228 202 234 224 Q200 250 168 222 Z", CARMIM_ESC, 7) + linha("M140 112 L162 104 M260 112 L238 104", 8)
        + linha("M150 98 Q140 76 146 56 M172 88 Q166 66 170 50 M200 84 V46 M228 88 Q234 66 230 50 M250 98 Q260 76 254 56", 8) + linha("M36 40 L58 64 M14 96 L44 104 M364 40 L342 64 M386 96 L356 104", 10, CREME))

def garrafa():           # eco preso, dando opinião
    return (forma("M162 96 V146 Q92 184 92 254 V350 Q92 386 128 386 H272 Q308 386 308 350 V254 Q308 184 238 146 V96 Z", "#A9DDB8") + linha("M116 262 V340", 10, BRANCO) + caixa(152, 78, 96, 28, 9, "#6FBF95") + forma("M166 78 L172 28 H228 L234 78 Z", MADEIRA_CLARA)
        + "".join(forma(f"M{200 - w} {y} Q{200 - w} {y - h} {200 - w + h} {y - h} H{200 + w - h} Q{200 + w} {y - h} {200 + w} {y} Q{200 + w} {y + h} {200 + w - h} {y + h} H{200 - w + h + 14} L{200 - w - 2} {y + h + 14} L{200 - w + 6} {y + h - 6} Q{200 - w} {y + h - 8} {200 - w} {y} Z", cor, 7)
                  + "".join(circ(200 + d * w * .42, y, w * .09, TINTA, 0) for d in (-1, 0, 1)) for w, y, h, cor in ((36, 200, 17, CREME), (56, 258, 24, CREME), (74, 330, 31, CREME)))
        + linha("M54 180 Q34 206 54 232 M26 160 Q-4 206 26 252 M346 180 Q366 206 346 232 M374 160 Q404 206 374 252", 9, CREME))

def ferro():             # de folga
    return (elip(204, 372, 176, 20, "#F2C45A") + forma("M34 340 Q46 214 176 202 H330 Q356 202 358 230 L366 340 Z", AZUL) + forma("M20 340 H372 V362 Q372 372 362 372 H34 Q18 370 20 340 Z", CINZA_CLARO) + linha("M140 206 Q136 132 204 130 H290 Q340 132 338 204", 36) + linha("M140 206 Q136 132 204 130 H290 Q340 132 338 204", 19, ROSA)
        + oculos(196, 262, 34, 42) + sorriso(204, 306, 26, 18, 9) + elip(236, 118, 112, 20, "#F2C45A") + forma("M170 114 Q174 52 236 48 Q298 52 302 114 Q236 130 170 114 Z", "#F2C45A") + linha("M174 100 Q236 118 298 100", 13, CARMIM)
        + forma("M34 176 H104 L92 280 H46 Z", OURO, 8) + linha("M76 176 L98 108 L122 104", 8) + circ(36, 172, 20, OURO_ESC, 7) + linha("M352 236 Q396 230 384 180 Q376 144 394 120", 9))

def camisa():            # colhida madura
    folha = lambda x, y, g: girar(forma(f"M{x} {y} Q{x + 34} {y - 34} {x + 74} {y - 8} Q{x + 40} {y + 28} {x} {y} Z", "#58B368", 7), g, x, y)
    return (linha("M200 300 V230", 20) + linha("M200 300 V230", 8, "#58B368") + folha(200, 292, -8) + folha(200, 292, 190) + forma("M150 40 L250 40 L352 92 L324 162 L282 146 V262 H118 V146 L76 162 L48 92 Z", CREME) + forma("M150 40 L200 92 L250 40 L262 56 L222 118 L200 92 L178 118 L138 56 Z", BRANCO, 7)
        + linha("M200 100 V258", 6) + "".join(circ(200, y, 8, OURO, 5) for y in (128, 166, 204, 242)) + caixa(222, 146, 44, 46, 6, MENTA, 6) + linha("M88 114 L70 148 M312 114 L330 148", 0) + folha(262, 56, -26) + folha(118, 60, 214)
        + caixa(82, 288, 236, 34, 10, OURO_ESC) + forma("M98 322 H302 L278 388 H122 Z", OURO_ESC) + girar(caixa(292, 206, 56, 84, 8, CREME, 7) + circ(320, 222, 6, TINTA, 0) + linha("M304 246 H336 M304 264 H326", 6, CREME_ESC), -12, 320, 206))

OBJETOS = [nuvem, contrato, pote, casaco, meias, atestado, sofa, silencio, semaforo, mala_da_letra, estatua, geladeira, cortina, guarda_chuva, tenis, diploma, reflexo, garrafa, ferro, camisa]
