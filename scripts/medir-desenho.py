#!/usr/bin/env python3
"""Mede o desenho do jogo compilado (item 28 da 1.1.0): quadros, uso da placa, memória de vídeo e velocidade da LLM.

  python3 scripts/medir-desenho.py PASTA_DO_PACOTE                   todas as configurações
  python3 scripts/medir-desenho.py PASTA_DO_PACOTE --so 30 30-msaa   só estas
  python3 scripts/medir-desenho.py PASTA_DO_PACOTE --partida 30      abre o jogo para jogar uma partida e grava até ele fechar
  python3 scripts/medir-desenho.py --listar                          mostra as configurações

Só Linux com placa NVIDIA. O pacote precisa das IAs e do código deste item. Feche tudo o que usa a placa antes.

Cada configuração roda 3 vezes de 20 s, fora o tempo de carregar a IA, com a LLM respondendo sem parar no menu.
As voltas são intercaladas, para o calor da placa não favorecer ninguém. Se a velocidade da LLM ou o uso da placa variar
mais de 10% entre as voltas de uma configuração, ela ganha mais 2. Uma trava impede duas medições ao mesmo tempo.
As opções do jogador não são lidas nem mudadas.

ROTEIRO
1. Reinicie o PC e gere o pacote: python3 scripts/build.py
2. Rode este script. No fim, veja a tabela e confira:
   - "api" é Vulkan em todas, menos na 30-opengl. Se não for, a reserva entrou: ver o log da volta;
   - "msaa na tela" é 4 na configuração que diz suavizar. Se for 1, o MSAA não chegou à interface;
   - a LLM da "30" não está mais lenta que a da "60"; e a VRAM com MSAA fica até 7,5 GB, também com --idioma en (Qwen).
   - VSync: na "30-vsync", a coluna vsync é de 1 a 4. Se for 0, o monitor não informou a taxa ou o VSync não segurou os quadros.
     A LLM não pode estar mais lenta que a da "30". Só estas duas: --so 30 30-vsync. O resultado depende do monitor:
     60 e 120 Hz dão 30 quadros; 75, 38; 144, 36; 165, 41. Em 240 Hz, a mediana tem de ser 33 ms, e não 17:
     confirma que a Unity respeita juntos o VSync e o intervalo de desenho (campos "hz", "vsync" e "intervalo" do .csv.json).
     A LLM responde sem parar aqui: a diferença na velocidade dela é o que muda no tempo por fala.
3. Abra as capturas lado a lado (contornos-*.png, ampliadas 4 vezes): letras do título e martelo.
4. Uma partida inteira em cada API: --partida 30 e --partida 30-opengl. Compare os dois CSVs com
   python3 .claude/skills/codigo-desempenho/scripts/comparar_quadros.py OPENGL.csv VULKAN.csv --coluna ms --meta 33.3
   (se a skill não estiver nesta cópia, a tabela deste script já traz a mediana, o p99 e o pior quadro).

AQUECER OS PIPELINES (depois de medir; só se a partida em Vulkan engasgar na primeira vez de cada tela)
A Unity faz sozinha, sem código, em Project Settings > Graphics > Shader Settings:
1. Collection Startup Behavior em Begin Trace, com Send to Editor desligado, e compile com -desenvolvimento: só ele grava.
2. Abra com -force-vulkan, passe por todas as telas e jogue uma partida; feche o jogo pelo menu.
3. Traga o .graphicsstate de ~/.config/unity3d/Tribunal Zureta/Tribunal Zureta/ para jogo/Assets/Settings/.
4. Ponha-o em Preload Graphics State Collection, com Startup Behavior em Warmup e Warmup Asynchronously ligado.
5. Compile sem -desenvolvimento e compare a primeira partida, com o cache da Unity em /tmp apagado, com e sem a lista.
"""
import argparse
import base64
import fcntl
import json
import math
import os
import shutil
import statistics
import subprocess
import sys
import tempfile
import time
from pathlib import Path

VULKAN, OPENGL = "-force-vulkan", "-force-glcore"
# nome: (API, quadros, MSAA, HDR, VSync, o que mostra)
CONFIGURACOES = {
    "60": (VULKAN, 60, 1, 1, 0, "como era, mas em Vulkan"),
    "30": (VULKAN, 30, 1, 1, 0, "só a metade dos quadros"),
    "30-vsync": (VULKAN, 30, 1, 1, 1, "igual à 30, mas com o VSync (item 16)"),
    "30-msaa": (VULKAN, 30, 4, 1, 0, "MSAA 4x com o HDR ligado: não deve chegar à interface"),
    "30-msaa-sem-hdr": (VULKAN, 30, 4, 0, 0, "MSAA 4x com o HDR desligado (item 18): deve suavizar"),
    "30-opengl": (OPENGL, 30, 1, 1, 0, "a API de antes"),
}
VOLTAS, VOLTAS_A_MAIS, SEGUNDOS, VARIACAO = 3, 2, 20, 0.10
LIMITE_DA_VOLTA = 330  # s: carregar a IA, medir e fechar
PLACA_LIVRE_MB, PLACA_LIVRE_USO = 1500, 15
TRAVA = Path.home() / ".local/share/tribunal-zureta/medicao-da-placa.lock"


def placa():
    """Uso (%), memória (MB) e potência (W) da placa agora."""
    saida = subprocess.run(["nvidia-smi", "--query-gpu=utilization.gpu,memory.used,power.draw", "--format=csv,noheader,nounits"],
                           capture_output=True, text=True, timeout=10, check=True).stdout.splitlines()[0]
    return [float(v) if v.strip().replace(".", "", 1).isdigit() else math.nan for v in saida.split(",")]


def conferir_placa_livre(insistir):
    leituras = []
    for _ in range(5):
        leituras.append(placa())
        time.sleep(1)
    uso, memoria = statistics.median(l[0] for l in leituras), max(l[1] for l in leituras)
    if (memoria > PLACA_LIVRE_MB or uso > PLACA_LIVRE_USO) and not insistir:
        sys.exit(f"A placa está ocupada: {uso:.0f}% de uso e {memoria:.0f} MB. Feche os outros programas ou use --assim-mesmo.")


def opcoes_do_jogo(pasta, idioma):
    """Uma pasta de configurações só da medição, com o idioma pedido e o resto no padrão."""
    destino = pasta / "config/unity3d/Tribunal Zureta/Tribunal Zureta"
    destino.mkdir(parents=True, exist_ok=True)
    valor = base64.b64encode(idioma.encode()).decode()
    (destino / "prefs").write_text(f'<unity_prefs version_major="1" version_minor="1">\n\t<pref name="idioma" type="string">{valor}</pref>\n</unity_prefs>\n')
    return pasta / "config"


def fechar(processo):
    if processo.poll() is not None:
        return
    processo.terminate()
    try:
        processo.wait(15)
    except subprocess.TimeoutExpired:
        processo.kill()
        processo.wait()


def rodar(jogo, nome, volta, saida, config, segundos):
    api, quadros, msaa, hdr, vsync, _ = CONFIGURACOES[nome]
    csv, log = saida / f"{nome}-{volta}.csv", saida / f"{nome}-{volta}.log"
    captura = saida / f"captura-{nome}.png"
    comando = [str(jogo), api, "-screen-width", "1920", "-screen-height", "1080", "-screen-fullscreen", "1", "-logFile", str(log),
               "-medir-desenho", str(csv), "-medir-segundos", str(segundos), "-medir-quadros", str(quadros), "-medir-msaa", str(msaa), "-medir-hdr", str(hdr), "-medir-vsync", str(vsync)]
    if segundos and volta == 1:
        comando += ["-medir-captura", str(captura)]
    leituras = []
    processo = subprocess.Popen(comando, env={**os.environ, "XDG_CONFIG_HOME": str(config)}, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        limite = time.monotonic() + LIMITE_DA_VOLTA if segundos else math.inf
        while processo.poll() is None:
            if time.monotonic() > limite:
                sys.exit(f"{nome}: o jogo não terminou em {LIMITE_DA_VOLTA} s. Ver {log}")
            leituras.append((time.time(), placa()))
            time.sleep(0.5)
    finally:
        fechar(processo)
    if not csv.exists():
        sys.exit(f"{nome}: o jogo fechou sem gravar a medida. O pacote tem o código do item 28? Ver {log}")

    ms = sorted(float(v) for v in csv.read_text().split()[1:])
    dados = json.loads(Path(f"{csv}.json").read_text())
    # O CSV é gravado no fim da medida: o que veio antes é a IA carregando.
    fim = csv.stat().st_mtime
    durante = [l for t, l in leituras if not segundos or fim - segundos <= t <= fim] or [l for _, l in leituras]
    partes = dados["partesPorSegundo"]
    return {**dados, "mediana": statistics.median(ms), "p99": ms[max(0, math.ceil(len(ms) * 0.99) - 1)], "pior": ms[-1], "quadros": len(ms),
            "uso": statistics.mean(l[0] for l in durante), "vram": max(l[1] for l in durante), "potencia": statistics.mean(l[2] for l in durante),
            "llm": statistics.median(partes) if partes else math.nan}


def varia(voltas, campo):
    valores = [v[campo] for v in voltas if not math.isnan(v[campo])]
    return len(valores) > 1 and max(valores) - min(valores) > VARIACAO * max(statistics.median(valores), 1)


def tabela(resultados):
    print(f"\n{'configuração':<17}{'api':<13}{'msaa na tela':>13}{'vsync':>7}{'mediana':>9}{'p99':>8}{'pior':>8}{'uso':>7}{'watts':>7}{'VRAM':>9}{'LLM':>9}{'voltas':>8}")
    for nome, voltas in resultados.items():
        def meio(campo):
            return statistics.median(v[campo] for v in voltas)
        print(f"{nome:<17}{voltas[0]['api']:<13}{voltas[0]['msaaDaTela']:>13}{voltas[0].get('vsync', 0):>7}{meio('mediana'):>7.1f}ms{meio('p99'):>6.1f}ms{max(v['pior'] for v in voltas):>6.0f}ms"
              f"{meio('uso'):>6.0f}%{meio('potencia'):>7.0f}{max(v['vram'] for v in voltas):>7.0f}MB{meio('llm'):>6.1f}/s{len(voltas):>8}")
    print("Medianas entre as voltas; \"pior\" e VRAM são os maiores. VRAM é da placa toda, com o jogo, a LLM e o sistema.")


def ampliar(saida):
    """Recorta o título e o martelo e amplia sem suavizar, para os contornos aparecerem."""
    if not shutil.which("ffmpeg"):
        print("Sem ffmpeg: amplie as capturas à mão.")
        return
    for captura in sorted(saida.glob("captura-*.png")):
        destino = saida / captura.name.replace("captura", "contornos")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(captura), "-vf", "crop=iw/4:ih/4:iw*3/8:ih/8,scale=iw*4:ih*4:flags=neighbor", str(destino)], check=False)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("pacote", nargs="?", type=Path, help="pasta com TribunalZureta.x86_64")
    p.add_argument("--so", nargs="+", choices=CONFIGURACOES, metavar="NOME", help="mede só estas configurações")
    p.add_argument("--partida", choices=CONFIGURACOES, metavar="NOME", help="grava uma partida jogada por você")
    p.add_argument("--idioma", default="pt-BR", choices=["pt-BR", "en", "es", "es-ES"], help="pt-BR usa a Maritaca; os outros, o Qwen")
    p.add_argument("--segundos", type=int, default=SEGUNDOS, help=f"de cada volta (padrão {SEGUNDOS})")
    p.add_argument("--saida", type=Path, help="pasta dos resultados (padrão: uma nova, na pasta temporária)")
    p.add_argument("--assim-mesmo", action="store_true", help="mede com a placa ocupada")
    p.add_argument("--listar", action="store_true")
    a = p.parse_args()
    if a.listar:
        for nome, (*_, mostra) in CONFIGURACOES.items():
            print(f"{nome:<17}{mostra}")
        return
    if a.pacote is None:
        p.error("diga a pasta do pacote")
    if a.segundos < 5:
        p.error("--segundos precisa ser 5 ou mais")
    jogo = a.pacote.resolve() / "TribunalZureta.x86_64"
    if not jogo.is_file():
        sys.exit(f"Não achei {jogo}")
    if not shutil.which("nvidia-smi"):
        sys.exit("Falta o nvidia-smi: este script só mede placas NVIDIA.")

    TRAVA.parent.mkdir(parents=True, exist_ok=True)
    with open(TRAVA, "w") as trava:
        try:
            fcntl.flock(trava, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            sys.exit("Outra medição já está usando a placa.")
        conferir_placa_livre(a.assim_mesmo)
        saida = (a.saida or Path(tempfile.mkdtemp(prefix="medir-desenho-"))).resolve()
        saida.mkdir(parents=True, exist_ok=True)
        config = opcoes_do_jogo(saida, a.idioma)
        print("Resultados em", saida)

        if a.partida:
            print("Jogue uma partida inteira e feche o jogo pelo menu.")
            tabela({a.partida: [rodar(jogo, a.partida, "partida", saida, config, 0)]})
            return
        nomes = a.so or list(CONFIGURACOES)
        resultados = {nome: [] for nome in nomes}
        for volta in range(1, VOLTAS + VOLTAS_A_MAIS + 1):
            for nome in nomes:
                if volta > VOLTAS and not (varia(resultados[nome][:VOLTAS], "llm") or varia(resultados[nome][:VOLTAS], "uso")):
                    continue
                print(f"volta {volta}: {nome}", flush=True)
                resultados[nome].append(rodar(jogo, nome, volta, saida, config, a.segundos))
        (saida / "resultados.json").write_text(json.dumps(resultados, indent=2, ensure_ascii=False))
        ampliar(saida)
        tabela(resultados)


if __name__ == "__main__":
    main()
