#!/usr/bin/env python3
"""Gera falas em PT-BR em vários tons com o ZONOS3-Mini e mede tempo e memória na CPU.

    python3 scripts/testes-ia/testar-voz.py

As amostras e a página para ouvi-las ficam em ~/.local/share/tribunal-zureta/amostras/.
"""
import base64, html, json, os, socket, subprocess, sys, time, urllib.error, urllib.request, wave
from array import array
from pathlib import Path

BASE = Path(os.environ.get("TRIBUNAL_BASE", Path.home() / ".local/share/tribunal-zureta"))
SERVIDOR = BASE / "fontes/zonos3-mini/servers/ggml/build/zonos3-server"
VOZ = BASE / "voz/zonos3"
SAIDA = BASE / "amostras"
TAXA = 44100

# personagem, voz de teste, tom, controles, fala
JUIZ, BANDIDO = "Juiz", "Bandido"
FALAS = [
    (JUIZ, "Leonor", "neutro", {}, "Está aberta a sessão. O réu pode se levantar e dizer o seu nome."),
    (JUIZ, "Leonor", "solene", {"texture.authoritative": 3, "delivery.tempo": -0.5, "delivery.conversational": -3},
     "Este tribunal declara o réu culpado de todas as acusações."),
    (JUIZ, "Leonor", "bravo", {"emotions.angry": 4, "delivery.loud": 1.5, "mood.arousal": 2, "mood.dominance": 2},
     "Silêncio no tribunal! Mais uma palavra e o senhor sai daqui algemado!"),
    (JUIZ, "Leonor", "irônico", {"mood.valence": 2, "delivery.conversational": 3, "delivery.tempo": -0.5, "expressive.expressive": 5},
     "Ah, claro. Então o cofre abriu sozinho e o dinheiro pulou no seu bolso."),
    (BANDIDO, "Thiago", "neutro", {}, "Meu nome é João, excelência. Eu estava em casa naquela noite."),
    (BANDIDO, "Thiago", "nervoso", {"emotions.scared": 8, "disfluency.disfluent": 6, "mood.arousal": 1.5},
     "Eu juro que não fui eu, excelência! Eu nem sabia que tinha um cofre lá."),
    (BANDIDO, "Thiago", "bravo", {"emotions.angry": 4, "delivery.loud": 1.5, "mood.arousal": 2},
     "Isso é mentira! Esse policial armou tudo contra mim!"),
    (BANDIDO, "Thiago", "sussurro", {"delivery.whisper": 1.5},
     "Fala baixo. Se ele descobrir onde está o dinheiro, acabou."),
    (BANDIDO, "Thiago", "debochado", {"emotions.happy": 4, "delivery.conversational": 4, "expressive.expressive": 5},
     "Culpado, eu? Que isso, excelência, eu sou praticamente um santo!"),
    (BANDIDO, "Thiago", "triste", {"emotions.sad": 6},
     "Eu só queria ajudar a minha mãe. Eu me arrependo muito."),
    (BANDIDO, "Thiago", "gírias", {"delivery.conversational": 4, "expressive.expressive": 4},
     "Ih, doutora, tá me tirando, né? Eu tava de boa em casa, na moral, nem sei de cofre nenhum!"),
    (BANDIDO, "Thiago", "culto", {"texture.authoritative": 3, "delivery.conversational": -3, "delivery.tempo": -0.3},
     "Com a devida vênia, excelência, a acusação carece de qualquer fundamento probatório."),
]


def memoria_mb(pid, campo):
    for linha in Path(f"/proc/{pid}/status").read_text().splitlines():
        if linha.startswith(campo + ":"):
            return int(linha.split()[1]) / 1024
    return 0.0


def gerar(url, voz, controles, texto):
    corpo = {
        "text": texto, "language": "pt_br", "stream": True, "seed": 7, "speaker_mode": "embedding",
        "speaker_embedding_base64": base64.b64encode((VOZ / f"vozes-teste/{voz}.embedding.npy").read_bytes()).decode(),
    }
    if controles:
        corpo["controls"] = controles
    pedido = urllib.request.Request(url + "/v2/generate", json.dumps(corpo).encode(), {"Content-Type": "application/json"})
    inicio, primeiro, dados = time.perf_counter(), None, bytearray()
    with urllib.request.urlopen(pedido, timeout=300) as r:
        while parte := r.read1(65536):
            if primeiro is None:
                primeiro = time.perf_counter() - inicio
            dados += parte
    return primeiro or 0.0, time.perf_counter() - inicio, array("f", bytes(dados[: len(dados) // 4 * 4]))


def salvar(caminho, amostras):
    with wave.open(str(caminho), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(TAXA)
        w.writeframes(array("h", (int(max(-1.0, min(1.0, a)) * 32767) for a in amostras)).tobytes())


def main():
    if not SERVIDOR.exists():
        sys.exit("Servidor de voz não encontrado. Rode antes: bash scripts/instalar-voz.sh")
    SAIDA.mkdir(parents=True, exist_ok=True)
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0)); porta = s.getsockname()[1]
    url = f"http://127.0.0.1:{porta}"
    log = open(SAIDA / "servidor.log", "w")
    inicio = time.perf_counter()
    proc = subprocess.Popen([SERVIDOR, VOZ / "backbone-ptq.gguf", "--host", "127.0.0.1", "--port", str(porta), "--cpu",
                             "--batch", "1", "--zac-threads", "1"],
                            stdout=log, stderr=subprocess.STDOUT)
    try:
        while True:
            if proc.poll() is not None:
                sys.exit(f"O servidor fechou ao iniciar. Veja {SAIDA / 'servidor.log'}")
            try:
                urllib.request.urlopen(url + "/v2/health", timeout=2).read(); break
            except OSError:
                if time.perf_counter() - inicio > 180: sys.exit("O servidor não respondeu em 180 s.")
                time.sleep(0.2)
        print(f"servidor pronto em {time.perf_counter() - inicio:.1f} s, {memoria_mb(proc.pid, 'VmRSS'):.0f} MB de RAM")
        gerar(url, "Thiago", {}, "Teste.")  # aquecimento, fora da medição
        linhas = []
        for i, (quem, voz, tom, controles, texto) in enumerate(FALAS, 1):
            try:
                primeiro, total, audio = gerar(url, voz, controles, texto)
            except urllib.error.HTTPError as e:
                print(f"{quem} {tom}: ERRO {e.code} {e.read().decode()[:300]}"); continue
            nome = f"{i:02d}-{quem}-{tom}.wav".lower()
            salvar(SAIDA / nome, audio)
            dur = len(audio) / TAXA
            print(f"{quem:8} {tom:10} áudio {dur:4.1f} s | começa em {primeiro:4.2f} s | total {total:4.1f} s | {total / max(dur, .01):.2f}x")
            linhas.append(f"<tr><td>{quem}<td>{html.escape(tom)}<td>{html.escape(texto)}<td><audio controls preload=none src='{nome}'></audio><td>{primeiro:.2f} s")
        print(f"pico de RAM do servidor: {memoria_mb(proc.pid, 'VmHWM'):.0f} MB")
        (SAIDA / "index.html").write_text(
            "<!doctype html><html lang=pt-BR><meta charset=utf-8><title>Amostras de voz</title>"
            "<style>body{font:16px sans-serif;margin:2rem}td,th{padding:.5rem;text-align:left}</style>"
            "<h1>Tribunal Zureta: amostras de voz</h1><table><tr><th>Personagem<th>Tom<th>Fala<th>Ouvir<th>Começa em"
            + "".join(linhas) + "</table></html>")
        print("ouvir:", SAIDA / "index.html")
    finally:
        proc.terminate()
        try: proc.wait(10)
        except subprocess.TimeoutExpired: proc.kill()


if __name__ == "__main__":
    main()
