#!/usr/bin/env python3
"""Gera a narracao do caso do pombo com a voz do narrador e pausas pela pontuacao.

Uso: python3 scripts/testes-ia/testar-narrador.py pt en es   (um ou mais idiomas)

O texto vai para a voz frase a frase; quem insere as pausas e o jogo, para a
pontuacao ser sempre respeitada. Amostras em ~/.local/share/tribunal-zureta/amostras/narrador/.
"""
import importlib.util, re, socket, subprocess, sys, time, urllib.request
from array import array
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("voz", RAIZ / "scripts/testes-ia/testar-voz.py")
voz = importlib.util.module_from_spec(spec); spec.loader.exec_module(voz)

TOM = {"mood.clarity": 1.5, "mood.articulation": 1, "texture.authoritative": 1.5, "delivery.tempo": -0.3}
PAUSA_FRASE, PAUSA_PARAGRAFO = 0.45, 0.95
TEXTOS = {
    "pt": ("pt_br", "docs/casos/02-pombo-aluguel/pt-BR.md", ["Leonor"]),
    "en": ("en_us", "docs/casos/02-pombo-aluguel/en.md", ["Savannah"]),
    "es": ("es", "docs/casos/02-pombo-aluguel/es-419.md", ["Ximena"]),
}


def paragrafos(caminho):
    bloco = re.search(r"^## Narra.*?\n(.*?)(?=^## )", (RAIZ / caminho).read_text(), re.S | re.M).group(1)
    linhas = [l[1:].strip() for l in bloco.splitlines() if l.startswith(">") and l[1:].strip()]
    return [re.split(r"(?<=[.!?])\s+", l) for l in linhas]


def aparar(a, limite=0.01, folga=int(0.04 * voz.TAXA)):
    """Tira o silencio das pontas, para a pausa ter sempre o tamanho pedido."""
    altos = [i for i in range(0, len(a), 64) if abs(a[i]) > limite]
    return a[max(0, altos[0] - folga): altos[-1] + folga] if altos else a


def main():
    idiomas = sys.argv[1:] or list(TEXTOS)
    saida = voz.SAIDA / "narrador"; saida.mkdir(parents=True, exist_ok=True)
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0)); porta = s.getsockname()[1]
    url = f"http://127.0.0.1:{porta}"
    proc = subprocess.Popen([voz.SERVIDOR, voz.VOZ / "backbone-ptq.gguf", "--host", "127.0.0.1", "--port", str(porta),
                             "--cpu", "--batch", "1", "--zac-threads", "1"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        for _ in range(300):
            if proc.poll() is not None: sys.exit("O servidor de voz fechou ao iniciar.")
            try: urllib.request.urlopen(url + "/v2/health", timeout=2).read(); break
            except OSError: time.sleep(0.2)
        original = voz.json.dumps
        for idioma in idiomas:
            codigo, caminho, vozes = TEXTOS[idioma]
            voz.json.dumps = lambda c, *a, _i=codigo, **k: original({**c, "language": _i}, *a, **k)
            for nome in vozes:
                trilha, inicio = array("f"), time.time()
                for par in paragrafos(caminho):
                    for i, frase in enumerate(par):
                        trilha += aparar(voz.gerar(url, nome, TOM, frase)[2])
                        pausa = PAUSA_PARAGRAFO if i == len(par) - 1 else PAUSA_FRASE
                        trilha += array("f", [0.0]) * int(pausa * voz.TAXA)
                arq = saida / f"{idioma}-{nome.lower()}.wav"
                voz.salvar(arq, trilha)
                print(f"{arq}: {len(trilha) / voz.TAXA:.0f} s de narracao, gerada em {time.time() - inicio:.0f} s", flush=True)
    finally:
        proc.terminate(); proc.wait(10)


main()
