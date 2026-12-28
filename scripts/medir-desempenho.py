#!/usr/bin/env python3
"""Mede de uma vez a tabela de docs/tecnico/desempenho.md (item 18 da 1.1.0), com cerca de 1 minuto por medida.

  python3 scripts/medir-desempenho.py PASTA_DO_PACOTE                      tudo
  python3 scripts/medir-desempenho.py PASTA_DO_PACOTE --so inicio qwen     só estas
  python3 scripts/medir-desempenho.py --listar

Só Linux com placa NVIDIA. O pacote precisa das IAs e do código deste item: python3 scripts/build.py
Reinicie o PC, feche tudo o que usa a placa e rode logo: a primeira medida é a do jogo abrindo com o disco frio.

Todas rodam sozinhas, menos a "partida": o jogo abre e você joga cerca de 1 minuto, até o juiz responder umas 4 falas, e fecha o jogo.
Para ele mudar de expressão, elogie, ofenda e aponte provas. Fale ou escreva: as duas formas valem.
As opções e os saves do jogador não são lidos nem mudados.
"""
import argparse
import fcntl
import importlib.util
import json
import math
import re
import shutil
import statistics
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
DESENHO = "30-msaa-sem-hdr"  # como o jogo sai: 30 quadros, MSAA 4x e sem HDR
SEGUNDOS = 20
PC_LIGADO_AGORA = 15 * 60  # s: depois disso, o disco pode já estar na memória
QUADROS_DA_TROCA = 3  # o quadro da troca e os vizinhos
MEDIDAS = {
    "inicio": "do início ao menu pronto, e a RAM com a Maritaca",
    "qwen": "a memória de vídeo e a RAM com o Qwen",
    "partida": "os quadros, a troca de expressão e a espera pela voz do juiz, numa partida jogada por você",
    "motor": "a espera pela voz do juiz sem o jogo, pelo scripts/motor",
    "pedidos": "reconhecer a fala com dois pedidos juntos ou um depois do outro",
}


def carregar_desenho():
    ficha = importlib.util.spec_from_file_location("medir_desenho", RAIZ / "scripts/medir-desenho.py")
    modulo = importlib.util.module_from_spec(ficha)
    ficha.loader.exec_module(modulo)
    if DESENHO not in modulo.CONFIGURACOES:
        sys.exit(f"medir-desenho.py não tem mais a configuração {DESENHO}: acerte DESENHO neste script.")
    return modulo


class Ram(threading.Thread):
    """O maior uso de RAM do PC inteiro, com a parte que foi para o disco (swap)."""

    def __init__(self):
        super().__init__(daemon=True)
        self.antes = self.maior = self.agora()
        self.parar = threading.Event()

    @staticmethod
    def agora():
        valores = {linha.split(":")[0]: int(linha.split()[1]) for linha in Path("/proc/meminfo").read_text().splitlines()}
        return (valores["MemTotal"] - valores["MemAvailable"] + valores["SwapTotal"] - valores["SwapFree"]) / 1024 ** 2

    def run(self):
        while not self.parar.wait(0.5):
            self.maior = max(self.maior, self.agora())

    def __enter__(self):
        self.start()
        return self

    def __exit__(self, *_):
        self.parar.set()
        self.join()


def ler_marcas(csv):
    arquivo = Path(f"{csv}.marcas.csv")
    if not arquivo.exists():
        sys.exit(f"Falta {arquivo}: o pacote não tem o código do item 18.")
    linhas = [linha.split(";") for linha in arquivo.read_text().splitlines()[1:]]
    return [(int(quadro), float(hora), nome) for quadro, hora, nome in linhas]


def abrir_no_menu(desenho, jogo, nome, idioma, saida):
    config = desenho.opcoes_do_jogo(saida / nome, idioma)
    ligado = float(Path("/proc/uptime").read_text().split()[0])
    with Ram() as ram:
        comecou = time.time()
        dados = desenho.rodar(jogo, DESENHO, 1, saida / nome, config, SEGUNDOS)
    marcas = ler_marcas(saida / nome / f"{DESENHO}-1.csv")
    if any(m[2] == "ia-falhou" for m in marcas):
        sys.exit(f"{nome}: a IA não ligou. Ver {saida / nome}")
    pronto = next((hora - comecou for _, hora, marca in marcas if marca == "menu-pronto"), math.nan)
    return {"segundosAteOMenu": pronto, "pcLigadoHa": ligado, "vramGB": dados["vram"] / 1024, "ramGB": ram.maior, "ramAntesGB": ram.antes,
            "quadrosNoMenu": {campo: dados[campo] for campo in ("mediana", "p99", "pior")}, "partesPorSegundo": dados["llm"]}


def resumir_partida(quadros, marcas):
    """Os quadros da sessão, o pior em volta de cada troca de expressão e as esperas entre a fala do réu e a do juiz."""
    inicio = next((q for q, _, nome in marcas if nome == "sessao"), None)
    if inicio is None:
        sys.exit("partida: o julgamento não começou.")
    fim = next((q for q, _, nome in marcas if nome == "fim-da-sessao" and q > inicio), len(quadros))
    sessao = sorted(quadros[inicio:fim])
    if not sessao:
        sys.exit("partida: nenhum quadro foi gravado durante o julgamento.")
    trocas = [max(quadros[q:q + QUADROS_DA_TROCA]) for q, _, nome in marcas if nome == "expressao" and inicio <= q < fim and quadros[q:q + QUADROS_DA_TROCA]]

    esperas, na_legenda, soltou, ouvido, reu = [], 0, None, 0.0, None
    for _, hora, nome in marcas:
        if nome == "soltou-o-microfone":
            soltou = hora
        elif nome == "transcreveu" and soltou is not None:
            ouvido, soltou = hora - soltou, None
        elif nome == "reu":
            reu = (hora, ouvido)
            ouvido = 0.0
        elif nome in ("juiz", "juiz-na-legenda") and reu is not None:
            if nome == "juiz":
                esperas.append(hora - reu[0] + reu[1])
            else:
                na_legenda += 1
            reu = None
    return {"quadros": len(sessao), "quadrosPorSegundo": 1000 * len(sessao) / sum(sessao), "ate40ms": 100 * sum(ms <= 40 for ms in sessao) / len(sessao),
            "p99": sessao[math.ceil(len(sessao) * 0.99) - 1], "pior": sessao[-1], "trocas": trocas, "esperas": esperas, "semVoz": na_legenda}


def jogar(desenho, jogo, saida, idioma):
    config = desenho.opcoes_do_jogo(saida / "partida", idioma)
    print("Jogue cerca de 1 minuto de um julgamento, com umas 4 falas, e feche o jogo pelo menu.", flush=True)
    with Ram() as ram:
        dados = desenho.rodar(jogo, DESENHO, "partida", saida / "partida", config, 0)
    csv = saida / "partida" / f"{DESENHO}-partida.csv"
    resumo = resumir_partida([float(v) for v in csv.read_text().split()[1:]], ler_marcas(csv))
    return {**resumo, "vramGB": dados["vram"] / 1024, "ramGB": ram.maior}


def rodar_motor(pacote, saida, nome, *argumentos):
    comando = ["dotnet", "run", "--no-build", "--project", str(RAIZ / "scripts/motor"), "--", *argumentos, "--jogo", str(pacote)]
    feito = subprocess.run(comando, cwd=RAIZ, capture_output=True, text=True, timeout=600)
    (saida / f"{nome}.txt").write_text(feito.stdout + feito.stderr)
    if feito.returncode != 0:
        print(f"{nome}: terminou com erro; ver {saida / (nome + '.txt')}")
    return feito.stdout


def medir_motor(pacote, saida):
    texto = rodar_motor(pacote, saida, "motor")
    return {"esperas": [float(v.replace(",", ".")) for v in re.findall(r"começou a falar em (\d+[.,]\d+) s", texto)]}


def medir_pedidos(pacote, saida):
    texto = rodar_motor(pacote, saida, "pedidos", "pedidos", "scripts/testes-ia/partida-do-pombo.txt")
    return {"tabela": texto[texto.index("Medianas em segundos"):] if "Medianas em segundos" in texto else ""}


def linhas(r):
    """A tabela de desempenho.md: medida, meta, o que deu e se atingiu (None: falta medir)."""
    inicio, qwen, partida, motor = (r.get(nome) for nome in ("inicio", "qwen", "partida", "motor"))
    tabela = []

    def linha(medida, meta, texto=None, atingiu=None):
        tabela.append((medida, meta, texto or "", atingiu))

    if partida:
        linha("Quadros por segundo no julgamento", "30, com 99% dos quadros em até 40 ms",
              f"{partida['quadrosPorSegundo']:.1f}, com {partida['ate40ms']:.1f}% em até 40 ms (p99 {partida['p99']:.0f} ms, pior {partida['pior']:.0f} ms)",
              partida["ate40ms"] >= 99 and partida["quadrosPorSegundo"] >= 29.5)
        trocas = partida["trocas"]
        linha("Pior quadro ao trocar a expressão do juiz", "até 50 ms", f"{max(trocas):.0f} ms em {len(trocas)} trocas" if trocas else "nenhuma troca na partida", max(trocas) <= 50 if trocas else None)
    else:
        linha("Quadros por segundo no julgamento", "30, com 99% dos quadros em até 40 ms")
        linha("Pior quadro ao trocar a expressão do juiz", "até 50 ms")
    medida, meta = "Da fala do jogador à voz do juiz", "até 2 s na maioria, nunca mais de 5 s"
    esperas = partida["esperas"] if partida else []
    if esperas:
        linha(medida, meta, f"{statistics.median(esperas):.1f} s na mediana, {max(esperas):.1f} s na pior de {len(esperas)}", statistics.median(esperas) <= 2 and max(esperas) <= 5)
    elif motor and motor["esperas"]:
        linha(medida, meta, f"{statistics.median(motor['esperas']):.1f} s na mediana, {max(motor['esperas']):.1f} s na pior, só no scripts/motor, sem o reconhecimento da fala")
    else:
        linha(medida, meta)
    if qwen:
        linha("VRAM total com o Qwen", "até 7,5 GB", f"{qwen['vramGB']:.1f} GB", qwen["vramGB"] <= 7.5)
    else:
        linha("VRAM total com o Qwen", "até 7,5 GB")
    rams = {nome: medida["ramGB"] for nome, medida in r.items() if "ramGB" in medida}
    maior = max(rams, key=rams.get) if rams else None
    linha("RAM total", "até 7 GB, com o sistema", f"{rams[maior]:.1f} GB ({maior})" if maior else None, rams[maior] <= 7 if maior else None)
    medida, meta = "Do início ao menu pronto, depois de ligar o PC", "até 50 s"
    if inicio and not math.isnan(inicio["segundosAteOMenu"]):
        frio = inicio["pcLigadoHa"] <= PC_LIGADO_AGORA
        linha(medida, meta, f"{inicio['segundosAteOMenu']:.0f} s" + ("" if frio else f", mas o PC estava ligado há {inicio['pcLigadoHa'] / 60:.0f} min"), inicio["segundosAteOMenu"] <= 50 if frio else None)
    else:
        linha(medida, meta)
    return tabela


def escrever(resultados):
    texto = ["| Medida | Meta | Medido | Atingiu |", "|---|---|---|---|"]
    texto += [f"| {medida} | {meta} | {deu.replace('.', ',')} | {'' if ok is None else 'sim' if ok else 'não'} |" for medida, meta, deu, ok in linhas(resultados)]
    if resultados.get("partida", {}).get("semVoz"):
        texto.append(f"\n{resultados['partida']['semVoz']} respostas saíram sem voz e ficaram fora da espera.")
    if resultados.get("pedidos", {}).get("tabela"):
        texto.append("\nReconhecer a fala: um pedido depois do outro ou dois juntos\n\n" + resultados["pedidos"]["tabela"])
    return "\n".join(texto)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("pacote", nargs="?", type=Path, help="pasta com TribunalZureta.x86_64")
    p.add_argument("--so", nargs="+", choices=MEDIDAS, metavar="NOME", help="só estas medidas")
    p.add_argument("--idioma", default="pt-BR", choices=["pt-BR", "en", "es", "es-ES"], help="o da partida")
    p.add_argument("--saida", type=Path, help="pasta dos resultados (padrão: uma nova, na pasta temporária)")
    p.add_argument("--assim-mesmo", action="store_true", help="mede com a placa ocupada")
    p.add_argument("--listar", action="store_true")
    a = p.parse_args()
    if a.listar:
        for nome, mostra in MEDIDAS.items():
            print(f"{nome:<9}{mostra}")
        return
    if a.pacote is None:
        p.error("diga a pasta do pacote")
    pacote = a.pacote.resolve()
    jogo = pacote / "TribunalZureta.x86_64"
    if not jogo.is_file():
        sys.exit(f"Não achei {jogo}")
    if not shutil.which("nvidia-smi"):
        sys.exit("Falta o nvidia-smi: este script só mede placas NVIDIA.")
    desenho = carregar_desenho()
    nomes = [nome for nome in MEDIDAS if not a.so or nome in a.so]

    desenho.TRAVA.parent.mkdir(parents=True, exist_ok=True)
    with open(desenho.TRAVA, "w") as trava:
        try:
            fcntl.flock(trava, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            sys.exit("Outra medição já está usando a placa.")
        desenho.conferir_placa_livre(a.assim_mesmo)
        saida = (a.saida or Path(tempfile.mkdtemp(prefix="medir-desempenho-"))).resolve()
        saida.mkdir(parents=True, exist_ok=True)
        print("Resultados em", saida)
        resultados = {}
        for nome in nomes:
            print(f"{nome}: {MEDIDAS[nome]}", flush=True)
            if nome in ("motor", "pedidos") and not {"motor", "pedidos"} & resultados.keys():
                subprocess.run(["dotnet", "build", str(RAIZ / "scripts/motor"), "-v", "q", "--nologo"], check=True, stdout=subprocess.DEVNULL)
            if nome in ("inicio", "qwen"):
                resultados[nome] = abrir_no_menu(desenho, jogo, nome, "pt-BR" if nome == "inicio" else "en", saida)
            elif nome == "partida":
                resultados[nome] = jogar(desenho, jogo, saida, a.idioma)
            else:
                resultados[nome] = (medir_motor if nome == "motor" else medir_pedidos)(pacote, saida)
            (saida / "resultados.json").write_text(json.dumps(resultados, indent=2, ensure_ascii=False))  # uma falha adiante não perde esta
        texto = escrever(resultados)
        (saida / "tabela.md").write_text(texto + "\n")
        print("\n" + texto)


if __name__ == "__main__":
    main()
