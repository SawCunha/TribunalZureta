#!/usr/bin/env python3
"""Confere a secao "Testemunha oculta" dos casos: formato, tamanho e palavras.

Uso: python3 scripts/testes-ia/conferir-testemunhas.py [numeros dos casos, ex.: 01 03]
"""
import re, sys
from pathlib import Path

CASOS = Path(__file__).resolve().parents[2] / "docs/casos"
PROIBIDO = re.compile(r"\b(merda|porra|caralho|puta|foder|foda|cacete|bosta|idiota|imbecil|burro)\b", re.I)


def ler(texto):
    """{(n, lado): (depoimento, chave)} e {n: (quem, entrada)}"""
    sec = re.search(r"^## Testemunha oculta\n(.*?)(?=^## )", texto, re.S | re.M)[1]
    quem = {int(n): (q, e) for n, q, e in re.findall(r"^### Testemunha (\d): (.+)\n\*\*Entrada:\*\* (.+)$", sec, re.M)}
    dep = {(int(n), l): ("\n".join(x[2:] for x in t.splitlines() if x.startswith("> ")), c)
           for l, n, t, c in re.findall(r"^#### (Contra|Favor|Neutro) (\d)\n((?:>.*\n)+)\n\*\*Chave:\*\* (.+)$", sec, re.M)}
    return quem, dep


def conferir(arq):
    erros, texto = [], arq.read_text()
    if "\n## Testemunha oculta\n" not in texto: return ["sem a secao"], {}
    quem, dep = ler(texto)
    if sorted(quem) != [1, 2, 3]: erros.append(f"testemunhas lidas: {sorted(quem)}")
    faltam = [f"{l} {n}" for n in (1, 2, 3) for l in ("Contra", "Favor", "Neutro") if (n, l) not in dep]
    if faltam: erros.append("nao li: " + ", ".join(faltam))
    falados = [(f"entrada {n}", e, 15, 45) for n, (_, e) in quem.items()] + [(f"{l} {n}", d, 40, 95) for (n, l), (d, _) in dep.items()]
    for nome, t, a, b in falados:
        n = len(t.split())
        if not a <= n <= b: erros.append(f"{nome}: {n} palavras")
        if re.search(r"\d|[()*]", t): erros.append(f"{nome}: algarismo, parentese ou asterisco")
        if re.search(r"\b[A-ZÀ-Ú]{2,}\b", t): erros.append(f"{nome}: sigla")
        if PROIBIDO.search(t): erros.append(f"{nome}: palavra proibida")
    return erros, dep


def main():
    ruim, frases = 0, {}
    for arq in sorted(CASOS.glob("[0-9][0-9]-*/pt-BR.md")):
        if sys.argv[1:] and arq.parent.name[:2] not in sys.argv[1:]: continue
        erros, dep = conferir(arq)
        ruim += bool(erros)
        print(arq.parent.name, "ok" if not erros else erros)
        for k, (d, _) in dep.items():
            for f in re.split(r"(?<=[.!?])\s+|\n", d):
                if len(f.split()) >= 5: frases.setdefault(f.lower(), []).append(f"{arq.parent.name[:2]} {k[1]} {k[0]}")
    for f, onde in frases.items():
        if len(onde) > 1: print("frase repetida:", f, onde)
    sys.exit(ruim > 0)


if __name__ == "__main__":
    main()
