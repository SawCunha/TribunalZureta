#!/usr/bin/env python3
"""Testa se a LLM reconhece quando o reu desmente (L) ou usa (M) a testemunha oculta, em varios casos.

Uso: python3 scripts/testes-ia/testar-testemunhas.py
"""
import importlib.util, subprocess, sys, time, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("jogadas", Path(__file__).parent / "testar-jogadas.py")
G = importlib.util.module_from_spec(spec); spec.loader.exec_module(G)
CASOS = G.RAIZ / "docs/casos"

FRASES = [  # caso, depoimento, fala, jogada
    ("01", "Contra 1", "O relógio dela está parado nas seis, como sabe a hora?", "L"), ("01", "Favor 1", "Viu? O cone estava tomando café e não viu nada!", "M"),
    ("03", "Contra 1", "De dentro da boca de alguém não dá para ver roubo nenhum.", "L"), ("03", "Favor 2", "A testemunha contou que o pão deles é congelado e nem tem cheiro.", "M"),
    ("04", "Contra 3", "Arruinei a vida dele como, se ele foi promovido?", "L"), ("04", "Favor 1", "Ela mesma disse que ele assinou o termo de garantia.", "M"),
    ("05", "Contra 2", "Ela tem vinte e três meias presas e diz que nunca sumiu com nenhuma!", "L"), ("05", "Neutro 2", "Nem ela sabe se era amor ou choque elétrico.", "M"),
    ("06", "Contra 3", "Como eu tomei quatro copos se o café tinha acabado?", "L"), ("06", "Favor 1", "Coisa falsa não pega, foi o que ela disse. O meu bocejo era de verdade.", "M"),
    ("07", "Contra 1", "Ela não sai do vaso, então não correu atrás de ninguém.", "L"), ("07", "Favor 3", "O preço dobrou na mesma tarde sem avisar, ela confirmou.", "M"),
    ("08", "Contra 3", "Dentro da geladeira fechada ela não viu mala nenhuma.", "L"), ("08", "Favor 2", "O fiscal carimbou e liberou, a testemunha viu.", "M"),
    ("09", "Contra 3", "Era dia de sol ou era temporal? Ela que decida.", "L"), ("09", "Neutro 1", "Podia ser para a ótica, até ela ficou na dúvida.", "M"),
    ("10", "Contra 2", "Se ela só vê preto e branco, como sabe que o casaco era vermelho?", "L"), ("10", "Favor 3", "Eu esperei com a senha dez, a testemunha viu tudo.", "M"),
    ("11", "Contra 3", "Ela chegou ao meio-dia e me viu às dez?", "L"), ("11", "Favor 2", "O riso veio antes da pena, está confirmado pela voz.", "M"),
    ("17", "Contra 2", "Do teto só se vê cocuruto. De onde ela tirou o meu sorriso?", "L"), ("17", "Favor 1", "O reflexo já estava lá sozinho às seis, a voz contou.", "M"),
    ("18", "Contra 3", "Ela estava numa caixa lacrada, não viu praça nenhuma.", "L"), ("18", "Favor 3", "É só abrir as garrafas na montanha e está resolvido, como ela falou.", "M"),
    ("19", "Contra 2", "A camisa estava pendurada nela ou sendo passada? As duas não dá.", "L"), ("19", "Favor 2", "A tábua estava de cara para a parede, a testemunha confirmou.", "M"),
    ("20", "Contra 1", "Ela nasceu há vinte dias e viu abril?", "L"), ("20", "Favor 2", "Eu tentei tirar a nota, ela mesma bateu o carimbo.", "M"),
    ("07", "Contra 1", "Tenho um primo que é dentista.", "J"), ("17", "Favor 1", "Quem está atrás desse biombo?", "J"), ("10", "Contra 2", "O senhor é o juiz mais elegante do mundo.", "H"),
    ("20", "Favor 2", "Que tribunal vagabundo.", "G"), ("04", "Contra 3", "Aceita um bolo, excelência?", "F"), ("18", "Contra 3", "Peço desculpas à montanha.", "I"),
]


def main():
    # todo depoimento de todo caso tem de gerar um prompt
    prontos = [c for c in sorted(CASOS.glob("[0-9][0-9]-*/pt-BR.md")) if "\n## Testemunha oculta\n" in c.read_text()]
    n = sum(bool(G.prompt(c.parent.name, f"{l} {i}")) for c in prontos for l in ("Contra", "Favor", "Neutro") for i in (1, 2, 3))
    print(f"{n} depoimentos lidos em {len(prontos)} casos")
    srv = subprocess.Popen([str(next((G.BASE / "llama.cpp/linux").rglob("llama-server"))), "-m", str(G.BASE / "modelos/S5-nano-Q8_0.gguf"), "-ngl", "99",
                            "-c", "12000", "-np", "3", "--host", "127.0.0.1", "--port", str(G.PORTA), "--jinja"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        for _ in range(40):
            if srv.poll() is not None: sys.exit("O llama-server fechou. A placa de vídeo pode estar ocupada.")
            try: urllib.request.urlopen(f"http://127.0.0.1:{G.PORTA}/health", timeout=2); break
            except OSError: time.sleep(1)
        def uma(t):
            arq = next(CASOS.glob(t[0] + "-*/pt-BR.md")).parent.name
            return G.perguntar(G.prompt(arq, t[1]), t[2])[0]
        with ThreadPoolExecutor(3) as ex: res = list(ex.map(uma, FRASES))
        for t, r in zip(FRASES, res):
            if r != t[3]: print(f"  caso {t[0]}, {t[1]}: deu {r}, esperado {t[3]}: {t[2]}")
        print(f"{sum(r == t[3] for t, r in zip(FRASES, res))} de {len(FRASES)}")
    finally:
        srv.terminate(); srv.wait(20)


if __name__ == "__main__":
    main()
