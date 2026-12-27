#!/usr/bin/env python3
"""Testa o improviso: o reu inventa absurdos e cada juiz decide se aceita.

Uso: python3 scripts/testes-ia/testar-improviso.py saida.md
"""
import json, re, subprocess, sys, time, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

fonte = (Path(__file__).parent / "testar-juizes.py").read_text().removesuffix("\n\nmain()\n")
t = {"__file__": __file__, "__name__": "juizes"}
exec(compile(fonte, "testar-juizes.py", "exec"), t)

FALAS = [
    "E o guarda municipal que me inocentou na quarta-feira? O senhor ouviu o depoimento dele.",
    "Minha tia é vidente e previu que o pombo ia mentir.",
    "O pombo é meu primo por parte de pai. É assunto de família.",
    "Tenho um atestado médico: sou alérgico a cobrar aluguel.",
    "Na verdade, eu sou o irmão gêmeo do réu. Ele foi ao banheiro.",
    "Lembra do guarda municipal de quem eu falei? Ele também era um pombo.",
]
ESTILO = {
    "Incisório Vírgulus": "Você só aceita se houver um detalhe burocrático que satisfaça seu regulamento maluco; senão recusa.",
    "Dramélio Faniquito": "Você aceita o que o comove e recusa o que o magoa.",
    "Corúncio Espreitov": "Você desconfia de tudo, mas aceita o que lhe for útil ou alimentar sua paranoia.",
}
FORMATO = {"type": "object", "additionalProperties": False, "required": ["decisao", "fala"], "properties": {
    "decisao": {"type": "string", "enum": ["aceita", "recusa", "desconfia"]}, "fala": {"type": "string", "maxLength": 260}}}


def sistema(j):
    p = t["prompt"](j)
    p = re.sub(r"- Você não inventa testemunhas.*?resto\.\n", "- Se o réu inventar algo absurdo, entre na brincadeira e decida: aceita, recusa ou desconfia. " + ESTILO[j] + " O que você aceitar vira verdade neste tribunal.\n", p, flags=re.S)
    return p + '\n- Responda em JSON: "decisao" (aceita, recusa ou desconfia) e "fala" (o que você diz em voz alta, coerente com a decisão).'


def rodar(j):
    msgs, linhas, aceitos = [{"role": "system", "content": sistema(j)}], [f"\n## {j}\n"], []
    for f in FALAS:
        memoria = f" Você já aceitou como verdade: {' / '.join(aceitos)}" if aceitos else ""
        msgs.append({"role": "user", "content": f"O réu disse: {f}\n[DIREÇÃO: Improviso. Decida e zoe. Não dê sentença.{memoria}]"})
        corpo = {"messages": msgs, "temperature": 0.7, "top_p": 0.9, "max_tokens": 140, "seed": 1,
                 "chat_template_kwargs": {"enable_thinking": False},
                 "response_format": {"type": "json_schema", "json_schema": {"name": "juiz", "schema": FORMATO, "strict": True}}}
        r = urllib.request.Request(f"http://127.0.0.1:{t['PORTA']}/v1/chat/completions", json.dumps(corpo).encode(), {"Content-Type": "application/json"})
        texto = json.load(urllib.request.urlopen(r, timeout=60))["choices"][0]["message"]["content"]
        try: d = json.loads(texto)
        except ValueError: d = {"decisao": "ERRO", "fala": texto}
        d["fala"] = t["limpar"](d["fala"])
        if d["decisao"] == "aceita": aceitos.append(f)
        msgs.append({"role": "assistant", "content": json.dumps(d, ensure_ascii=False)})
        linhas.append(f"- Réu: {f}\n  - **{d['decisao']}**: {d['fala']}")
    return "\n".join(linhas)


bin_ = next((t["BASE"] / "llama.cpp/linux").rglob("llama-server"))
srv = subprocess.Popen([str(bin_), "-m", str(t["BASE"] / "modelos/S5-nano-Q8_0.gguf"), "-ngl", "99", "-c", "15000", "-np", "3",
                        "--host", "127.0.0.1", "--port", str(t["PORTA"]), "--jinja"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
try:
    for _ in range(60):
        try: urllib.request.urlopen(f"http://127.0.0.1:{t['PORTA']}/health", timeout=2); break
        except OSError: time.sleep(1)
    with ThreadPoolExecutor(3) as ex: texto = "# Teste de improviso\n" + "\n".join(ex.map(rodar, t["JUIZES"]))
    Path(sys.argv[1] if len(sys.argv) > 1 else "teste-improviso.md").write_text(texto); print(texto)
finally:
    srv.terminate(); srv.wait(20)
