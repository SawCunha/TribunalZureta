"""O llama-server do jogo e o filtro de palavrão do jogo. Nenhum dos dois é imitado aqui."""
import fcntl, hashlib, http.client, importlib.util, json, os, socket, subprocess, sys, time
from pathlib import Path

from .base import AQUI, RAIZ
from .criador import Demorou, Resposta


def _testar_juizes():
    """A pasta das IAs já está em testar-juizes.py."""
    spec = importlib.util.spec_from_file_location("testar_juizes", AQUI.parent / "testar-juizes.py")
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


BASE = Path(os.environ.get("TRIBUNAL_BASE") or _testar_juizes().BASE)
MODELOS = {"pt-BR": "modelos/S5-nano-Q8_0.gguf", "en": "modelos/Qwen3.5-9B-Q4_K_M.gguf", "es": "modelos/Qwen3.5-9B-Q4_K_M.gguf"}
# Os mesmos de Motor/ServidorLlm.cs: conferir-criar-casos.py compara os dois e acusa se um mudar sem o outro.
ARGUMENTOS = ["--fit-target", "256", "-c", "8192", "-np", "2", "--kv-unified", "--cache-ram", "0", "--host", "127.0.0.1", "--jinja", "--no-ui", "--offline"]
TRAVA = BASE / "medicao-da-placa.lock"  # a mesma de scripts/medir-desenho.py


def corpo_do_pedido(mensagens, gramatica, teto, temperatura, top_p, semente):
    """Como ServidorLlm.GerarAsync, numa pergunta avulsa, que é como o jogo vai criar o caso."""
    return {"messages": [{"role": r, "content": c} for r, c in mensagens], "stream": True, "temperature": temperatura, "top_p": top_p, "max_tokens": teto,
            "id_slot": 1, "cache_prompt": True, "chat_template_kwargs": {"enable_thinking": False}, "seed": semente, "grammar": gramatica}


class PlacaOcupada(RuntimeError):
    pass


class Llm:
    """Liga o servidor ao entrar e o fecha ao sair. Só fecha o que ele mesmo abriu."""

    def __init__(self, idioma, log):
        self.idioma, self.log = idioma, log

    def __enter__(self):
        self.trava = open(TRAVA, "w")
        try: fcntl.flock(self.trava, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError: raise PlacaOcupada("Outra medição já está usando a placa.") from None
        outros = subprocess.run(["pgrep", "-x", "llama-server"], capture_output=True, text=True).stdout.split()
        if outros: raise PlacaOcupada(f"Já há uma LLM aberta (processo {', '.join(outros)}). Os tempos sairiam errados: espere ela fechar.")
        programa, modelo = BASE / "llama.cpp/linux/llama-server", BASE / MODELOS[self.idioma]
        for arquivo in (programa, modelo):
            if not arquivo.exists(): raise FileNotFoundError(f"Falta {arquivo}. Rode scripts/instalar.sh.")
        with socket.socket() as s:
            s.bind(("127.0.0.1", 0)); self.porta = s.getsockname()[1]
        self.saida = open(self.log, "w")
        self.processo = subprocess.Popen([str(programa), "-m", str(modelo), *ARGUMENTOS, "--port", str(self.porta)], stdout=self.saida, stderr=subprocess.STDOUT)
        try: self._esperar()
        except BaseException:
            self.__exit__()
            raise
        return self

    def _esperar(self):
        for _ in range(180):
            if self.processo.poll() is not None: raise RuntimeError(f"O llama-server fechou. Veja {self.log}")
            try:
                c = http.client.HTTPConnection("127.0.0.1", self.porta, timeout=2)
                c.request("GET", "/health")
                if c.getresponse().status == 200: return
            except OSError: pass
            finally: c.close()
            time.sleep(1)
        raise RuntimeError(f"O llama-server não respondeu em 3 minutos. Veja {self.log}")

    def __exit__(self, *_):
        self.processo.terminate()
        try: self.processo.wait(20)
        except subprocess.TimeoutExpired: self.processo.kill(); self.processo.wait()
        self.saida.close(); self.trava.close()

    def gerar(self, mensagens, gramatica, teto, temperatura, top_p, semente, prazo):
        """`prazo`, em segundos: passou, fecha a conexão, o servidor para de gerar e sobe Demorou."""
        comeco, texto, r = time.monotonic(), [], Resposta("", completa=False)
        resta = lambda: prazo - (time.monotonic() - comeco)

        def demorou():
            r.texto, r.segundos = "".join(texto), time.monotonic() - comeco
            r.tokens = r.tokens or len(texto)
            return Demorou(r)

        c = http.client.HTTPConnection("127.0.0.1", self.porta, timeout=max(.1, prazo))
        try:
            c.request("POST", "/v1/chat/completions", json.dumps(corpo_do_pedido(mensagens, gramatica, teto, temperatura, top_p, semente)).encode(), {"Content-Type": "application/json"})
            resposta = c.getresponse()
            if resposta.status != 200: raise RuntimeError(f"A LLM recusou o pedido ({resposta.status}): {resposta.read(2000).decode(errors='replace')}")
            for linha in resposta:
                if resta() <= 0: raise demorou()
                if not linha.startswith(b"data: "): continue
                dado = linha[6:].strip()
                if dado == b"[DONE]": break
                d = json.loads(dado)
                if "error" in d: raise RuntimeError(f"A LLM devolveu erro: {d['error']}")
                for escolha in d.get("choices", []):
                    if pedaco := escolha.get("delta", {}).get("content"): texto.append(pedaco)
                    if escolha.get("finish_reason"): r.completa = escolha["finish_reason"] == "stop"
                if t := d.get("timings"): r.tokens, r.lidos = t.get("predicted_n", 0), t.get("prompt_n", 0)
                # Enquanto espera o próximo pedaço, o relógio também corre.
                if c.sock: c.sock.settimeout(max(.1, resta()))
        except TimeoutError:
            raise demorou() from None
        finally:
            c.close()
        r.texto, r.segundos = "".join(texto), time.monotonic() - comeco
        r.tokens = r.tokens or len(texto)
        return r


class CodigoDoJogo:
    """Um programa pequeno em C# (criacao/filtro/), compilado com os arquivos do jogo: o filtro e a leitura do caso são os de verdade."""

    def __enter__(self):
        # Uma pasta por cópia do repositório, para nunca rodar o código de outra.
        pasta = Path.home() / ".cache/tribunal-zureta/criar-casos" / hashlib.sha256(str(RAIZ).encode()).hexdigest()[:12]
        r = subprocess.run(["dotnet", "build", str(AQUI / "filtro"), "-v", "q", "-nologo", f"-p:BaseOutputPath={pasta}/bin/", f"-p:BaseIntermediateOutputPath={pasta}/obj/", "-o", str(pasta / "programa")],
                           capture_output=True, text=True)
        if r.returncode: raise RuntimeError("O filtro do jogo não compilou:\n" + r.stdout[-3000:] + r.stderr[-1000:])
        self.processo = subprocess.Popen(["dotnet", str(pasta / "programa/filtro.dll")], stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf-8", cwd=RAIZ)
        return self

    def __exit__(self, *_):
        self.processo.stdin.close(); self.processo.wait(10); self.processo.stdout.close()

    def _perguntar(self, pergunta):
        self.processo.stdin.write(json.dumps(pergunta, ensure_ascii=False) + "\n"); self.processo.stdin.flush()
        linha = self.processo.stdout.readline()
        if not linha: raise RuntimeError("O programa do filtro fechou.")
        return json.loads(linha)

    def barrados(self, textos):
        """Os textos que FiltroDePalavrao.PodeSerDita recusa no modo bloqueado."""
        textos = list(textos)
        return [textos[i] for i in self._perguntar({"textos": textos})["barrados"]]

    def abrir_caso(self, pronto, idioma, lado):
        """O jogo consegue ler o caso e montar com ele tudo o que o juiz recebe? Devolve o erro, ou None."""
        return self._perguntar({"caso": json.dumps(pronto, ensure_ascii=False), "idioma": idioma, "lado": lado})["erro"]
