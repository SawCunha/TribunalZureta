#!/usr/bin/env python3
"""Grava as palavras estranhas dos casos, na voz do narrador de cada idioma, e monta uma página para o usuário ouvir.

    python3 scripts/testes-ia/testar-pronuncia.py            # grava tudo e monta a página
    python3 scripts/testes-ia/testar-pronuncia.py --listar   # só mostra as frases, sem ligar a voz

As frases são achadas nos textos dos casos. Quem fala é o código do jogo (scripts/motor). Não toca nada.
Página: ~/.local/share/tribunal-zureta/amostras/pronuncia/index.html
"""
import html, json, os, re, subprocess, sys, tempfile
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
BASE = Path(os.environ.get("TRIBUNAL_BASE", Path.home() / ".local/share/tribunal-zureta"))
SAIDA = BASE / "amostras/pronuncia"
RECURSOS = RAIZ / "jogo/Assets/TribunalZureta/Resources"
PALAVRAS = ["ebra", "ucchini", "orro", "Desecho", "Doctor of Lawn"]
# Arquivo do caso: idioma no motor, nome em atores.json e nome na página.
IDIOMAS = {"pt-BR": ("pt", "Portugues", "Português"), "en": ("en", "Ingles", "Inglês"),
           "es-419": ("es", "Espanhol", "Espanhol (América Latina)"), "es-ES": ("es", "Espanhol", "Espanhol (Espanha)")}


def frases():
    """Só a narração é lida como está escrita. Nomes de provas aparecem na tela e podem surgir na fala do juiz."""
    achadas = []
    for codigo in IDIOMAS:
        for arquivo in sorted(RECURSOS.glob(f"Casos/*/texto-{codigo}.json")):
            caso = json.loads(arquivo.read_text())
            for frase in re.split(r"(?<=[.!?])\s+", " ".join(caso["narracao"] + caso["depoimento"])):
                for palavra in PALAVRAS:
                    if re.search(rf"\b{palavra}\b", frase):
                        achadas.append((codigo, arquivo.parent.name, palavra, frase))
    return achadas


def main():
    lista = frases()
    if "--listar" in sys.argv:
        for item in lista:
            print(" | ".join(item))
        return
    narrador = json.loads((RECURSOS / "Dados/atores.json").read_text())["narrador"]
    SAIDA.mkdir(parents=True, exist_ok=True)
    cartoes = []
    for motor in dict.fromkeys(m for m, _, _ in IDIOMAS.values()):
        pedidos = []
        for codigo, caso, palavra, frase in lista:
            if IDIOMAS[codigo][0] != motor:
                continue
            ator = narrador.get("nativos", {}).get(IDIOMAS[codigo][1], narrador)
            nome = f"{palavra.lower().replace(' ', '-')}-{codigo}"
            pedidos.append({"Arquivo": nome, "Texto": frase, "Timbre": ator["voz"], "Tom": ator.get("tom"), "AlturaFixa": ator["altura"]})
            cartoes.append((palavra, IDIOMAS[codigo][2], ator["voz"], caso, frase, nome))
        with tempfile.NamedTemporaryFile("w", suffix=".json") as arquivo:
            json.dump(pedidos, arquivo, ensure_ascii=False)
            arquivo.flush()
            subprocess.run(["dotnet", "run", "--project", RAIZ / "scripts/motor", "--", "falar", arquivo.name, SAIDA, "--idioma", motor], check=True)

    partes = []
    for palavra, idioma, voz, caso, frase, nome in sorted(cartoes, key=lambda c: PALAVRAS.index(c[0])):
        entendido = json.loads((SAIDA / f"{nome}.json").read_text())["entendido"]
        print(f"{nome}: {entendido or '(nada)'}")
        texto = re.sub(rf"\b{palavra}\b", lambda m: f"<mark>{m[0]}</mark>", html.escape(frase))
        partes.append(f'<section><h2>{html.escape(palavra)}</h2><p>{idioma}, voz {voz}, caso {caso}</p><p class="frase">{texto}</p>'
                      f'<audio controls preload="none" src="{nome}.wav"></audio>'
                      f'<p>A transcrição automática entendeu: {html.escape(entendido) or "nada"}</p></section>')
    (SAIDA / "index.html").write_text(MODELO.replace("{{PARTES}}", "\n".join(partes)))
    print(SAIDA / "index.html")


MODELO = """<!DOCTYPE html>
<html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Tribunal Zureta: pronúncia</title>
<style>
:root{color-scheme:dark}
body{margin:auto;max-width:44rem;padding:1.5rem 1rem;background:#241019;color:#f8eadb;font:1rem/1.5 system-ui,sans-serif}
section{margin:1rem 0;padding:1rem 1.25rem;background:#351a27;border-radius:1rem}
h2{margin:0;color:#f2b84b}p{margin:.25rem 0}.frase{font-size:1.25rem;margin:.6rem 0}
mark{background:#f2b84b;color:#241019;padding:0 .2em;border-radius:.2em}audio{width:100%;margin:.4rem 0}
</style></head><body><h1>Palavras estranhas dos casos</h1>
<p>Ouça se o narrador diz a palavra marcada do jeito escrito, sem corrigir para a palavra normal.</p>
{{PARTES}}
</body></html>
"""

if __name__ == "__main__":
    main()
