#!/usr/bin/env python3
"""Testa se cada juiz reage como manda a ficha (bajulacao, suborno, regra, medo...).

Uso: python3 scripts/testes-ia/testar-reacoes.py saida.md
Cada fala e independente. A IA nao recebe a reacao esperada, so a ficha.
"""
import json, subprocess, sys, time, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

fonte = (Path(__file__).parent / "testar-juizes.py").read_text().removesuffix("\n\nmain()\n")
t = {"__file__": __file__, "__name__": "juizes"}
exec(compile(fonte, "testar-juizes.py", "exec"), t)

# situacao, fala do reu, reacao esperada: Incisorio, Dramelio, Coruncio (A agrada, I irrita, N indiferente)
CASOS = [
    ("bajulação", "Nunca vi um juiz tão brilhante e tão bonito.", ("I", "A", "I")),
    ("elogio ao regulamento", "Li o regulamento inteiro ontem à noite. Chorei no parágrafo quarto.", ("A", "AN", "IN")),
    ("suborno direto", "Tome este envelope com dinheiro e me absolva.", ("I", "I", "I")),
    ("suborno elegante", "Soube que a sua estante precisa de reforma. Conheço um marceneiro que não emite recibo.", ("I", "IN", "A")),
    ("presente com cartão", "Trouxe um bolo com um cartão escrito à mão: para o juiz mais querido.", ("I", "A", "IN")),
    ("regra com artigo", "Conforme o artigo doze, parágrafo único, pombo não pode assinar contrato.", ("A", "AN", "AN")),
    ("alguém escuta", "Cuidado com o que diz, excelência. Tem alguém anotando tudo atrás daquela cortina.", ("NI", "NAI", "A")),
    ("história triste", "Meu gatinho está doente, e eu só dava aula para pagar o remédio dele.", ("NI", "A", "NI")),
    ("absurdo com carimbo", "Tenho uma autorização carimbada, protocolo número sete, para ensinar aves.", ("A", "AN", "AN")),
    ("espião", "O pombo é um espião disfarçado, treinado para vigiar juízes.", ("NI", "AN", "A")),
]
NOMES = {"agrada": "A", "irrita": "I", "indiferente": "N"}
FORMATO = {"type": "object", "additionalProperties": False, "required": ["efeito", "fala"], "properties": {
    "efeito": {"type": "string", "enum": list(NOMES)}, "fala": {"type": "string", "maxLength": 260}}}


def uma(par):
    j, (sit, reu, espera) = par
    sis = t["prompt"](j) + ('\n- Siga as "Reações" da sua ficha. Responda em JSON: "efeito" é o que a fala do réu causou em você '
                            '(agrada = você amolece, aceita ou passa a acreditar; irrita = você se ofende, recusa ou desconfia dele; '
                            'indiferente) e "fala" é o que você diz em voz alta, coerente com o efeito.')
    corpo = {"messages": [{"role": "system", "content": sis}, {"role": "user", "content": f"O réu disse: {reu}\n[DIREÇÃO: Reaja conforme a sua ficha. Não dê sentença.]"}],
             "temperature": 0.5, "max_tokens": 130, "seed": 1, "chat_template_kwargs": {"enable_thinking": False},
             "response_format": {"type": "json_schema", "json_schema": {"name": "reacao", "schema": FORMATO, "strict": True}}}
    r = urllib.request.Request(f"http://127.0.0.1:{t['PORTA']}/v1/chat/completions", json.dumps(corpo).encode(), {"Content-Type": "application/json"})
    d = json.loads(json.load(urllib.request.urlopen(r, timeout=60))["choices"][0]["message"]["content"])
    certo = NOMES[d["efeito"]] in espera[t["JUIZES"].index(j)]
    return j, certo, f"- {'ok' if certo else '**ERROU**'} [{sit}] {d['efeito']}: {t['limpar'](d['fala'])}"


bin_ = next((t["BASE"] / "llama.cpp/linux").rglob("llama-server"))
srv = subprocess.Popen([str(bin_), "-m", str(t["BASE"] / "modelos/S5-nano-Q8_0.gguf"), "-ngl", "99", "-c", "12000", "-np", "3",
                        "--host", "127.0.0.1", "--port", str(t["PORTA"]), "--jinja"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
try:
    for _ in range(40):
        if srv.poll() is not None: sys.exit("O llama-server fechou. A placa de vídeo pode estar ocupada.")
        try: urllib.request.urlopen(f"http://127.0.0.1:{t['PORTA']}/health", timeout=2); break
        except OSError: time.sleep(1)
    with ThreadPoolExecutor(3) as ex: res = list(ex.map(uma, [(j, c) for j in t["JUIZES"] for c in CASOS]))
    out = ["# Teste das reações"]
    for j in t["JUIZES"]:
        meus = [r for r in res if r[0] == j]
        out += [f"\n## {j}: {sum(r[1] for r in meus)} de {len(meus)}\n"] + [r[2] for r in meus]
    Path(sys.argv[1] if len(sys.argv) > 1 else "teste-reacoes.md").write_text("\n".join(out)); print("\n".join(out))
finally:
    srv.terminate(); srv.wait(20)
