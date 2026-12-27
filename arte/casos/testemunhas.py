"""As 20 testemunhas, em 400x400. A base some um pouco atrás do palanque: rosto e piada ficam acima de y=330."""
from traco import *


def cone():              # jura que não saiu do posto; o café entrega
    return (forma("M168 54 Q200 26 232 54 L312 344 H88 Z", OURO_ESC) + forma("M147 130 H253 L268 186 H132 Z", CREME, 7) + forma("M112 258 H288 L303 312 H97 Z", CREME, 7)
        + caixa(50, 340, 300, 44, 14, OURO_ESC) + olhos(200, 212, 30, 36, .9, .1, OURO_ESC, .36) + linha("M178 266 H222", 9)
        + linha("M118 250 Q70 262 74 214", 12) + caixa(46, 158, 56, 60, 8, CREME) + caixa(40, 146, 68, 18, 6, MADEIRA, 7) + linha("M64 130 Q54 116 66 102 M86 130 Q76 116 88 102", 6, CREME))

def _pombo(enfeite):
    return (forma("M96 390 Q60 262 128 206 Q112 74 204 70 Q296 74 278 206 Q342 262 306 390 Z", CINZA) + forma("M128 206 Q200 252 278 206 Q286 226 292 238 Q200 290 114 238 Q118 222 128 206 Z", MENTA_ESC, 7)
        + forma("M96 390 Q54 300 92 252 Q136 300 128 390 Z", CINZA_ESC) + forma("M306 390 Q348 300 310 252 Q266 300 274 390 Z", CINZA_ESC) + enfeite)

def pombo():             # empresário: gravata, contrato e nenhuma pena
    return (_pombo(olhos(202, 140, 28, 38, 0, .2, CINZA_ESC, .34) + forma("M180 170 Q202 156 224 170 L202 206 Z", OURO, 7) + gravata(202, 244, 1.1)
        + linha("M152 100 L184 112 M252 100 L220 112", 9)) + papel(292, 244, 88, 112, 3, CREME, 10) + pata(334, 330, .8, CARMIM))

def pombo_famoso():      # o mesmo pombo, agora celebridade
    return (_pombo(oculos(202, 138, 34, 40) + forma("M180 170 Q202 156 224 170 L202 206 Z", OURO, 7)
        + forma("M112 226 Q200 286 294 226 L300 262 Q200 318 106 262 Z", ROSA) + forma("M250 270 L292 262 L306 356 L264 362 Z", ROSA) + linha("M272 334 L298 330", 6, CREME))
        + girar(caixa(66, 214, 20, 112, 8, VINHO_CLARO, 7) + forma("M66 214 H86 L76 186 Z", OURO, 7), -24, 76, 270) + brilho(330, 110, 28, OURO) + brilho(72, 118, 20, CREME))

def pao():               # dormido, de touca
    return (forma("M92 388 Q60 196 118 130 Q200 74 286 130 Q340 196 308 388 Z", "#D98E45") + forma("M118 388 Q96 230 138 172 Q200 134 262 172 Q304 230 282 388 Z", "#F0B565", 0)
        + "".join(linha(f"M{x} {y} L{x + 36} {y - 22}", 9, "#B56A2C") for x, y in ((122, 352), (184, 362), (246, 352)))
        + olho(164, 222, 30, 0, .4, "#D98E45", .62) + olho(238, 222, 30, 0, .4, "#D98E45", .8) + elip(202, 284, 15, 19, CARMIM_ESC, 7)
        + forma("M98 156 Q130 58 232 48 Q318 44 352 128 Q300 112 284 154 Q200 104 98 156 Z", ROXO) + linha("M92 160 Q200 104 296 160", 30) + linha("M92 160 Q200 104 296 160", 15, CREME) + circ(354, 144, 22, CREME)
        + linha("M308 208 H336 L308 238 H336", 8, CREME) + linha("M346 178 H366 L346 200 H366", 6, CREME))

def sexta():             # folha de calendário já de saída
    casas = "".join(caixa(100 + k % 7 * 29, 296 + k // 7 * 30, 21, 20, 4, ROSA if k % 7 == 4 else CREME_ESC, 0) for k in range(21))
    return (caixa(76, 104, 250, 284, 20, CREME) + forma("M76 168 V124 Q76 104 96 104 H306 Q326 104 326 124 V168 Z", ROSA) + casas
        + "".join(caixa(x, 82, 18, 44, 9, CINZA_CLARO, 7) for x in (126, 192, 258)) + oculos(201, 214, 36, 44) + boca(201, 254, 32, 30)
        + forma("M176 88 L214 20 L250 88 Q212 104 176 88 Z", MENTA) + circ(214, 22, 13, OURO, 7) + linha("M196 62 L234 54", 8, CREME)
        + linha("M326 260 Q364 262 356 214", 12) + forma("M318 136 H392 L356 186 Z", AZUL) + linha("M356 186 V214", 9) + linha("M366 154 L388 112", 7) + circ(338, 134, 11, OURO, 6))

def pe():                # visto por baixo, com esparadrapo
    pele = "#E9A57C"
    dedos = "".join(elip(x, y, r, r * 1.12, pele) for x, y, r in ((128, 122, 26), (168, 92, 27), (212, 80, 29)))
    return (dedos + elip(276, 86, 42, 48, pele) + forma("M100 176 Q104 118 200 124 Q312 122 318 184 Q318 236 290 276 Q276 312 286 388 H128 Q138 306 116 262 Q98 222 100 176 Z", pele)
        + olho(168, 206, 32, -.7, .2, pele, .3) + olho(246, 206, 32, -.7, .2, pele, .3) + linha("M134 160 L190 172 M280 160 L224 172", 9) + linha("M182 270 Q206 252 236 270", 8)
        + girar(caixa(160, 318, 92, 32, 14, CREME, 7) + caixa(192, 318, 28, 32, 0, CREME_ESC, 0), -14, 206, 334) + linha("M262 74 Q278 64 292 74", 6, "#C97E58"))

def travesseiro():       # perito em sono, amassado
    return (forma("M50 134 Q70 100 104 122 Q200 88 300 118 Q340 92 354 130 Q366 160 340 180 Q358 262 338 326 Q364 356 340 382 Q316 398 288 376 Q200 396 112 376 Q80 402 58 376 Q40 346 66 326 Q44 252 64 182 Q36 162 50 134 Z", CINZA_CLARO)
        + linha("M92 158 Q112 172 104 196 M312 160 Q290 172 298 198 M96 332 Q118 322 134 342 M306 334 Q284 322 268 342", 7, CINZA)
        + olho(158, 232, 34, 0, .5, CINZA, .6) + olho(244, 232, 34, 0, .5, CINZA, .6) + elip(202, 298, 20, 14, CARMIM_ESC, 7)
        + linha("M66 178 Q200 130 340 178", 12, ROXO) + forma("M108 128 Q200 104 296 128 Q304 178 256 180 Q218 178 202 156 Q186 178 148 180 Q100 178 108 128 Z", ROXO) + linha("M136 148 Q152 160 168 148 M236 148 Q252 160 268 148", 7, CREME)
        + gravata(202, 330, .66) + forma("M330 78 Q366 40 380 66 Q376 96 338 104 Z", BRANCO, 7) + linha("M330 106 L362 70", 5))

def mesa():              # de centro, com um pé calçado de papelão
    return (caixa(74, 262, 30, 108, 8, MADEIRA) + caixa(296, 262, 30, 108, 8, MADEIRA) + caixa(60, 364, 58, 22, 3, "#D9A25F", 7)
        + caixa(34, 212, 332, 76, 22, MADEIRA_CLARA) + olhos(200, 250, 25, 34, -.8, -.4, MADEIRA, .25)
        + forma("M70 208 L112 250 L154 208 Z", CREME, 7) + circ(112, 222, 6, ROSA, 0)
        + elip(116, 200, 62, 14, ROSA, 7) + caixa(84, 122, 64, 72, 10, CREME) + linha("M148 138 Q176 146 148 172", 9) + linha("M102 106 Q92 92 104 78 M128 106 Q118 92 130 78", 6, CREME)
        + papel(222, 118, 62, 88, 3, CREME, -10) + papel(262, 114, 62, 88, 3, MENTA, 3) + papel(300, 120, 62, 88, 3, OURO, 14))

def copo():              # espião de sobretudo e refrigerante
    return (forma("M96 140 H304 L280 388 H120 Z", "#BFE4F2") + forma("M106 236 Q152 220 200 236 Q250 252 295 234 L280 388 H120 Z", "#8A4526", 7) + "".join(circ(x, y, r, "#C98A5A", 0) for x, y, r in ((150, 340, 9), (244, 356, 8), (258, 292, 7), (142, 288, 6), (200, 366, 6)))
        + linha("M286 154 L268 340", 9, BRANCO) + olhos(200, 206, 32, 40, 1, 0, "#BFE4F2", .3) + linha("M176 292 Q200 282 228 296", 8, CREME)
        + linha("M288 128 L332 26 L368 36", 26) + linha("M288 128 L332 26 L368 36", 12, ROSA)
        + elip(200, 134, 140, 26, "#6B5A4E") + forma("M126 126 Q124 46 168 50 Q200 66 232 50 Q278 46 274 126 Q200 148 126 126 Z", "#6B5A4E") + linha("M130 112 Q200 134 270 112", 16, TINTA))

def faixa():             # de pedestres, de pé pela primeira vez, com marca de pneu
    listras = "".join(caixa(x, 122, 38, 232, 4, CREME, 0) for x in (54, 118, 182, 246, 310))
    pneu = "".join(linha(f"M-24 {k * 24} L0 {k * 24 - 12} L24 {k * 24}", 9, "#2E2A36") for k in range(12))
    return (forma("M34 88 H366 Q380 88 380 102 V374 Q380 388 366 388 H34 Q20 388 20 374 V102 Q20 88 34 88 Z", CINZA_ESC) + listras + por(pneu, 344, 112, 1, 28) + caixa(20, 66, 360, 34, 10, CINZA_CLARO) + linha("M110 70 V96 M200 70 V96 M290 70 V96", 6)
        + olho(150, 204, 38, .8, -.6, CINZA_ESC, .42) + olho(238, 204, 38, .8, -.6, CINZA_ESC, .42) + linha("M112 158 L172 168 M276 158 L216 168", 10) + caixa(156, 262, 76, 32, 14, CINZA_ESC, 0) + linha("M172 284 Q194 268 216 284", 9, CREME))

def ipsilon():           # de olho na vaga da vizinha
    return (forma("M56 54 H142 L200 172 L258 54 H344 L242 246 V386 H158 V246 Z", MENTA_ESC) + forma("M70 62 H136 L200 192 L264 62 H330 L232 240 V250 H168 V240 Z", MENTA, 0)
        + olho(158, 176, 30, 1, .1, MENTA, .34) + olho(236, 176, 30, 1, .1, MENTA, .34) + linha("M178 238 Q204 248 222 230", 8) + linha("M126 132 L176 146 M270 132 L222 146", 9)
        + linha("M160 290 Q104 304 96 262", 12) + girar(forma("M58 180 H132 V262 L120 252 L108 262 L95 252 L82 262 L70 252 L58 262 Z", CREME) + linha("M78 204 H112 M78 226 H100", 8, ROSA), -10, 95, 220) + gravata(200, 262, .8, VINHO_CLARO))

def iogurte():           # vencido, com microfone de palestrante
    mofo = "#7DB04A"
    return (forma("M94 146 H306 L282 388 H118 Z", CREME) + forma("M101 218 H299 L290 308 H110 Z", ROSA, 7) + olhos(200, 206, 34, 42, 0, -.3) + linha("M136 156 L176 168 M264 156 L224 168", 9) + boca(200, 254, 36, 40)
        + forma("M84 146 Q80 120 104 120 H296 Q320 120 316 146 Z", CINZA_CLARO) + forma("M282 122 Q346 104 336 52 Q290 56 250 120 Z", CINZA_CLARO)
        + forma("M116 122 Q112 84 142 92 Q150 58 180 80 Q206 56 220 86 Q246 82 240 122 Z", mofo) + circ(152, 104, 7, "#A9D46F", 0) + circ(196, 98, 9, "#A9D46F", 0)
        + linha("M306 176 Q330 250 262 268", 8) + circ(254, 270, 12, TINTA, 0) + circ(306, 178, 15, TINTA, 0) + circ(146, 348, 14, mofo, 6) + circ(252, 354, 10, mofo, 6))

def por_do_sol():        # posando, com o cachê do lado
    raios = "".join(girar(forma("M182 66 L200 12 L218 66 Z", OURO), g, 200, 226) for g in (-72, -48, -24, 0, 24, 48, 72))
    return (raios + forma("M62 296 Q56 92 200 88 Q344 92 338 296 Z", OURO_ESC) + forma("M80 250 Q86 112 200 106 Q314 112 320 250 Z", OURO, 0) + linha("M66 270 H334", 9, ROSA) + oculos(200, 176, 42, 52) + sorriso(206, 236, 30, 24)
        + forma("M30 306 Q64 278 98 306 Q132 332 166 306 Q200 280 234 306 Q268 332 302 306 Q336 280 370 306 V388 H30 Z", AZUL_ESC) + linha("M66 346 Q90 332 114 346 M230 360 Q254 346 278 360", 7, AZUL)
        + forma("M296 280 Q262 368 308 372 H352 Q394 366 362 280 Z", CREME_ESC) + linha("M294 280 H364", 12, CARMIM) + circ(330, 326, 18, OURO, 6))

def gota_no_copo():      # veio de copo, com procuração borrada
    return (elip(196, 366, 108, 20, "#BFE4F2") + forma("M194 78 Q286 196 276 262 Q266 340 194 340 Q122 340 112 262 Q104 196 194 78 Z", AZUL) + linha("M146 226 Q152 196 170 168", 10, BRANCO)
        + olho(166, 250, 30, .2, -.7) + olho(230, 250, 30, .2, -.7) + linha("M138 208 L172 200 M258 208 L224 200", 8) + linha("M178 304 Q198 288 220 304", 8)
        + forma("M76 176 H316 L294 366 Q196 398 98 366 Z", "none") + linha("M296 200 L282 330", 9, BRANCO) + elip(196, 176, 120, 18, "none", 7)
        + girar(caixa(286, 208, 86, 110, 7, CREME) + linha("M302 234 H354 M302 254 H340", 6, AZUL_ESC) + forma("M306 276 Q322 262 340 276 Q352 292 334 300 Q312 302 306 276 Z", AZUL, 0) + gota(336, 334, .55), 9, 330, 260))

def poste():             # juiz de chegada, com cachorro e tudo
    return (caixa(184, 120, 32, 268, 6, CINZA_ESC) + forma("M140 124 L118 54 H282 L260 124 Z", OURO) + forma("M104 56 Q200 -8 296 56 Z", CINZA_ESC) + caixa(130, 118, 140, 22, 8, CINZA_ESC)
        + olhos(200, 86, 23, 30, -.5, .2) + linha("M184 134 H216", 6) + linha("M200 142 Q256 160 244 206", 7, ROSA) + circ(244, 220, 18, ROSA, 7) + caixa(250, 204, 32, 16, 5, ROSA, 7)
        + linha("M184 250 Q120 280 118 304", 8, CARMIM) + forma("M52 388 V326 Q52 306 74 306 H128 V388 H108 V356 H76 V388 Z", MADEIRA_CLARA) + linha("M54 320 Q26 306 32 280", 12)
        + forma("M98 326 Q84 268 126 262 Q160 260 166 290 L178 300 Q176 318 150 320 Q138 340 98 326 Z", MADEIRA_CLARA) + forma("M100 272 Q74 280 82 318 Q106 316 112 280 Z", MADEIRA_ESC, 7) + circ(134, 284, 6, TINTA, 0) + circ(176, 300, 7, TINTA, 0)
        + caixa(150, 364, 100, 24, 8, CINZA_ESC) + papel(262, 268, 82, 104, 3, CREME, 8))

def abacaxi():           # doutor em Direto
    casca = "".join(linha(f"M{x} 128 L{x - 62} 262", 6, OURO_ESC) + linha(f"M{400 - x} 128 L{462 - x} 262", 6, OURO_ESC) for x in (178, 218, 258))
    folhas = "".join(girar(forma("M182 124 Q172 64 200 14 Q228 64 218 124 Z", cor, 8), g, 200, 128) for g, cor in ((-52, MENTA_ESC), (52, MENTA_ESC), (-26, "#3FBF97"), (26, "#3FBF97"), (0, MENTA)))
    return (folhas + forma("M104 390 Q78 114 200 112 Q322 114 296 390 Z", OURO) + casca + forma("M86 390 Q92 276 134 266 L200 326 L266 266 Q308 276 314 390 Z", VINHO_CLARO) + forma("M150 268 L200 322 L250 268 L228 262 H172 Z", CREME, 7) + gravata(200, 296, .82, ROSA)
        + olhos(200, 196, 34, 41, .1, .2) + f'<circle cx="159" cy="196" r="40" fill="none" stroke="{CARMIM}" stroke-width="8"/><circle cx="241" cy="196" r="40" fill="none" stroke="{CARMIM}" stroke-width="8"/>' + linha("M124 142 L172 152 M276 142 L228 152", 9)
        + linha("M180 250 Q204 262 226 244", 8) + caixa(292, 306, 92, 70, 10, MADEIRA) + linha("M320 304 V290 H356 V304", 9) + caixa(328, 328, 20, 16, 4, OURO, 6))

def espelho():           # vaidoso, com cupom pendurado
    return (caixa(170, 330, 60, 58, 8, OURO_ESC) + elip(200, 190, 140, 166, OURO) + elip(200, 190, 108, 134, "#BFE4F2") + forma("M118 226 L226 66 L262 78 L136 270 Z", "#E2F4FA", 0)
        + "".join(circ(x, y, 17, OURO_ESC, 7) for x, y in ((200, 24), (68, 128), (332, 128), (68, 252), (332, 252))) + olho(160, 176, 30, .4, -.2, ROXO, .4) + olho(240, 176, 30, .4, -.2, ROXO, .4)
        + linha("M132 160 L118 148 M268 160 L282 148 M136 134 Q158 118 182 132 M264 134 Q242 118 218 132", 7) + forma("M168 244 Q184 228 200 238 Q216 228 232 244 Q200 278 168 244 Z", ROSA, 7) + linha("M170 244 H230", 5)
        + linha("M322 270 L334 300", 6) + girar(forma("M300 298 H376 V320 A11 11 0 0 0 376 342 V364 H300 V342 A11 11 0 0 0 300 320 Z", MENTA) + linha("M352 312 L324 350", 7) + circ(324, 318, 7, TINTA, 0) + circ(352, 344, 7, TINTA, 0), 8, 338, 330))

def montanha():          # responde com atraso
    return (forma("M22 388 L118 178 L160 232 L210 60 L300 212 L322 184 L384 388 Z", ROXO) + forma("M210 60 L300 212 L322 184 L384 388 H258 Q290 270 210 60 Z", "#6E2C60", 0) + forma("M176 176 L210 60 L268 158 L244 178 L222 152 L200 184 Z", BRANCO, 8)
        + olho(168, 270, 32, .3, .5, ROXO, .56) + olho(244, 270, 32, .3, .5, ROXO, .56) + elip(206, 338, 24, 18, CARMIM_ESC, 7) + linha("M22 388 L118 178 L160 232 L210 60 L300 212 L322 184 L384 388 Z")
        + linha("M210 58 V12", 7) + forma("M212 12 L256 26 L212 40 Z", ROSA, 6) + linha("M306 96 Q326 112 306 130 M328 78 Q362 110 328 146", 8, CREME)
        + "".join(forma(f"M{x} 390 L{x + 20} 340 L{x + 40} 390 Z", MENTA_ESC, 7) for x in (44, 84, 316)))

def tabua():             # delegada sindical, de boné e megafone
    return (linha("M140 388 L262 292 M262 388 L140 292", 18) + linha("M140 388 L262 292 M262 388 L140 292", 7, CINZA_CLARO) + forma("M116 338 V170 Q122 62 200 48 Q278 62 284 170 V338 Q200 356 116 338 Z", AZUL)
        + "".join(circ(x, y, 7, CREME, 0) for x, y in ((146, 320), (200, 328), (254, 320), (172, 296), (228, 296), (146, 270), (254, 270)))
        + olhos(200, 176, 32, 38, .4, 0) + linha("M126 128 L180 146 M274 128 L220 146", 10) + boca(204, 226, 30, 38)
        + forma("M122 116 Q124 36 200 34 Q276 36 278 116 Q200 90 122 116 Z", ROSA) + forma("M116 122 Q200 88 284 122 L272 142 Q200 112 128 142 Z", CARMIM, 7) + brilho(200, 68, 18, OURO)
        + linha("M284 260 Q314 258 316 226", 12) + forma("M286 196 L372 148 V270 L286 226 Z", OURO) + caixa(270, 194, 20, 34, 6, CARMIM, 7) + linha("M384 178 L396 168 M386 210 H398 M384 242 L396 252", 6, CREME))

def espantalho():        # de plantão, com o corvo que devia espantar
    palha = "#F2C45A"
    return (caixa(186, 250, 28, 138, 6, MADEIRA) + caixa(28, 282, 344, 24, 10, MADEIRA) + "".join(linha(f"M{x} 300 L{x + d} {y}", 8, palha) for x, d, y in ((44, -18, 330), (48, 0, 338), (52, 16, 332), (352, -16, 332), (356, 0, 338), (360, 18, 330)))
        + forma("M76 270 H324 V322 H276 V388 H124 V322 H76 Z", CARMIM) + linha("M148 274 V384 M200 274 V384 M252 274 V384 M128 338 H272 M80 298 H320", 6, ROSA) + caixa(218, 332, 44, 40, 4, MENTA, 6)
        + circ(200, 186, 84, CREME_ESC) + "".join(linha(f"M{x} 252 L{x + d} 280", 8, palha) for x, d in ((160, -12), (180, -4), (200, 0), (220, 4), (240, 12)))
        + circ(166, 184, 25, OURO_ESC, 7) + linha("M157 175 L175 193 M175 175 L157 193", 6) + olho(234, 184, 26, -.6, 0) + linha("M150 228 Q200 254 250 226 M170 226 V244 M200 232 V252 M230 226 V244", 7) + forma("M192 200 L210 200 L201 216 Z", OURO_ESC, 6)
        + elip(200, 128, 134, 24, palha) + forma("M132 124 Q140 50 200 44 Q260 50 268 124 Q200 144 132 124 Z", palha) + linha("M136 112 Q200 132 264 112", 14, CARMIM)
        + forma("M252 74 Q254 32 296 34 Q318 36 318 54 L340 62 L316 70 Q310 100 270 102 L234 112 Z", TINTA) + circ(300, 54, 7, CREME, 0))

TESTEMUNHAS = [cone, pombo, pao, sexta, pe, travesseiro, mesa, copo, faixa, ipsilon, pombo_famoso, iogurte, por_do_sol, gota_no_copo, poste, abacaxi, espelho, montanha, tabua, espantalho]
