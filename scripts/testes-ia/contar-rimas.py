#!/usr/bin/env python3
"""Conta em quantas falas o juiz rimou, no que "partida" ou "julgar ... partida" escreveu. Sem LLM.

Uso: python3 scripts/testes-ia/contar-rimas.py saida.md [candidata.json]
Compara os finais dos trechos entre pausas: as letras a partir da última vogal tônica provável. É aproximado, e em inglês
só vê rima que se escreve igual: serve para comparar antes e depois, e as falas ainda têm de ser lidas.
Com a candidata, conta também as falas de exemplo que ele copiou.
"""
import json, re, sys, unicodedata


def limpa(s):
    return "".join(c for c in unicodedata.normalize("NFD", s.lower()) if unicodedata.category(c) != "Mn")


def final(palavra):
    """Oxítona terminada em consoante rima na última vogal; as outras, na penúltima."""
    grupos = [m.start() for m in re.finditer(r"[aeiouy]+", palavra)]
    if not grupos: return palavra
    oxitona = len(grupos) == 1 or re.search(r"[^aeiouysmn]$", palavra)
    return palavra[grupos[-1 if oxitona else -2]:]


def rimas(fala):
    fins = [re.findall(r"[a-z]+", t)[-1] for t in re.split(r"[,.;:!?…|—–]+", limpa(fala)) if re.search(r"[a-z]", t)]
    return [(a, b) for i, a in enumerate(fins) for b in fins[i + 1:i + 3] if a != b and len(final(a)) > 1 and final(a) == final(b)]


def main():
    if len(sys.argv) < 2: sys.exit(__doc__)
    linhas = open(sys.argv[1]).read().splitlines()
    falas = [m[1] for l in linhas if (m := re.match(r"\s*(?:- Juiz|JUIZ): (.+)", l))]
    if not falas: sys.exit("Não achei falas do juiz.")
    com = [(f, r) for f in falas if (r := rimas(f))]
    print(f"{len(com)} de {len(falas)} falas com rima ({100 * len(com) / len(falas):.0f}%)")
    for f, r in com: print(f"  {', '.join('/'.join(p) for p in r)}: {f}")
    if len(sys.argv) > 2:
        exemplos = [e for t in json.load(open(sys.argv[2])).values() for i in t.values() for e in re.findall(r'"([^"]+)"', i["depois"])]
        copias = [f for f in falas if any(limpa(e).strip(" .") in limpa(f) for e in exemplos)]
        print(f"{len(copias)} copiaram um exemplo")


if __name__ == "__main__":
    main()
