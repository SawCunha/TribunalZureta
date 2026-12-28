#!/usr/bin/env python3
"""Grava a fala do Microfônio na placa "Testar som e microfone", nos quatro idiomas, com a voz que ele tem em cada um.

Uso: python3 scripts/gerar-fala-do-teste.py [idioma ...]
O texto é o "teste.fala" de Resources/Dados/textos.json, e a voz, a do narrador em atores.json. Usa só a CPU, com o ZONOS3 e o ouvido
de scripts/instalar.sh. Cada gravação só entra no jogo se o ouvido entender todas as palavras; senão, tenta outra semente.
"""
import json, re, shutil, subprocess, sys, tempfile, unicodedata
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
RECURSOS = RAIZ / "jogo/Assets/TribunalZureta/Resources"
# Compilação própria: a pasta comum do motor pode estar em uso por outro teste.
COMPILADO = Path.home() / ".cache/tribunal-zureta/fala-do-teste"
IDIOMAS = {"pt-BR": ("pt", None), "en": ("en", "Ingles"), "es": ("es", "Espanhol"), "es-ES": ("es", "Espanhol")}
SEMENTES = (7, 17, 27, 37, 47)


def palavras(texto):
    sem_acento = unicodedata.normalize("NFD", texto.lower())
    return re.findall(r"[a-z0-9]+", "".join(c for c in sem_acento if not unicodedata.combining(c)))


def gravar(idioma, texto, narrador):
    motor, nativo = IDIOMAS[idioma]
    voz = narrador["nativos"][nativo] if nativo else narrador
    destino = RECURSOS / f"Personagens/narrador/teste-{idioma}.wav"
    with tempfile.TemporaryDirectory() as pasta:
        for semente in SEMENTES:
            lista = Path(pasta, "lista.json")
            lista.write_text(json.dumps([dict(Arquivo="fala", Texto=texto, Timbre=voz["voz"], Tom=voz.get("tom"), AlturaFixa=voz["altura"], Semente=semente)]), encoding="utf-8")
            subprocess.run(["dotnet", COMPILADO / "saida/motor.dll", "falar", lista, pasta, "--idioma", motor], check=True, stdout=subprocess.DEVNULL)
            entendido = json.loads(Path(pasta, "fala.json").read_text(encoding="utf-8"))["entendido"]
            certo = palavras(entendido) == palavras(texto)
            print(f"{idioma}, semente {semente}: {entendido}{'' if certo else '  <- diferente'}")
            if certo:
                shutil.copyfile(Path(pasta, "fala.wav"), destino)
                return True
    return False


def main():
    idiomas = sys.argv[1:] or list(IDIOMAS)
    if set(idiomas) - set(IDIOMAS): sys.exit("Idiomas: " + ", ".join(IDIOMAS))
    fala = json.loads((RECURSOS / "Dados/textos.json").read_text(encoding="utf-8"))["teste.fala"]
    narrador = json.loads((RECURSOS / "Dados/atores.json").read_text(encoding="utf-8"))["narrador"]
    subprocess.run(["dotnet", "build", RAIZ / "scripts/motor", "-v", "quiet", "-nologo", "-o", COMPILADO / "saida",
        f"-p:BaseIntermediateOutputPath={COMPILADO}/obj/"], check=True)
    falhas = [i for i in idiomas if not gravar(i, fala.get(i) or fala["es"], narrador)]
    if falhas: sys.exit("Nenhuma gravação foi bem entendida em: " + ", ".join(falhas))


if __name__ == "__main__": main()
