#!/usr/bin/env python3
"""Protótipo do caso criado pela IA (item 17 de docs/plano-1.1.0.md): sorteia os ingredientes, pede o caso em 6 etapas e confere cada uma.

Uso: python3 scripts/testes-ia/criar-casos.py --tudo                 20 casos em português, 10 em inglês e 10 em espanhol
     python3 scripts/testes-ia/criar-casos.py pt-BR --primeira-olhada   só os 2 primeiros do lote
     python3 scripts/testes-ia/criar-casos.py en es                  o lote só desses idiomas; --quantos N muda o tamanho
     python3 scripts/testes-ia/criar-casos.py pt-BR --so 7           refaz só o caso 7 do lote
     python3 scripts/testes-ia/criar-casos.py --sorteios pt-BR       mostra o que seria sorteado, sem IA
     python3 scripts/testes-ia/criar-casos.py --simular              um relatório de exemplo, sem IA nem placa de vídeo

Usa a GPU, menos em --sorteios e --simular. Grava casos-<idioma>.md, para ler, e <idioma>/NN.json, no formato do jogo.
Direções e ingredientes ficam em criacao/. A conferência tem testes, sem IA: python3 scripts/testes-ia/conferir-criar-casos.py
"""
import argparse, json, sys, time
from pathlib import Path

sys.dont_write_bytecode = True
from criacao import motor
from criacao.base import IDIOMAS, Base
from criacao.criador import NOME_DA_ETAPA, Criador, medir_segunda_leitura
from criacao.relatorio import criterios, relatorio, situacao, segundos
from criacao.sorteio import sortear

LOTE = {"pt-BR": 20, "en": 10, "es": 10}
PADRAO = motor.BASE / "estado-1.1.0/item17"


def gravar(casos, base, pasta, leitura, simulado=False):
    """Depois de cada caso: se algo parar no meio, o que já saiu fica."""
    (pasta / f"casos-{base.idioma}.md").write_text(relatorio(casos, base, pasta, leitura, simulado), encoding="utf-8")
    c, dados = casos[-1], pasta / base.idioma
    dados.mkdir(exist_ok=True)
    if c.pronto: (dados / f"{c.sorteio.semente:02}.json").write_text(json.dumps(c.pronto, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    # Tudo o que a IA respondeu, até o recusado, para ajustar as direções depois.
    bruto = {"sorteio": c.sorteio.dados(), "segundos": c.segundos, "falha": c.falha,
             "etapas": {e: [{"segundos": t.segundos, "achados": [[a.codigo, a.nivel, a.detalhe] for a in t.achados],
                             "respostas": [{"pedido": p, **vars(r)} for p, r in t.chamadas]} for t in ts] for e, ts in c.etapas.items()}}
    (dados / f"{c.sorteio.semente:02}-respostas.json").write_text(json.dumps(bruto, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def rodar(base, llm, jogo, sorteios, pasta, simulado=False, relogio=time.monotonic):
    criador, casos, leitura = Criador(base, llm, jogo.barrados, relogio), [], None
    if not simulado:
        # Serve também de aquecimento: no jogo, os shaders da placa já foram compilados quando o menu carregou.
        leitura = medir_segunda_leitura(criador)
        print(f"  A IA que confere contradição acertou {leitura[0]} de {leitura[1]} pares conhecidos.", flush=True)
    for s in sorteios:
        caso = criador.criar(s, lambda etapa, t: print(f"    {NOME_DA_ETAPA[etapa]}: {segundos(t.segundos)}" + (f"  [{', '.join(dict.fromkeys(a.codigo for a in t.achados))}]" if t.achados else ""), flush=True))
        if caso.pronto and (erro := jogo.abrir_caso(caso.pronto, base.idioma, s.lado)):
            caso.falha = f"o jogo não abriu o caso: {erro}"
        casos.append(caso)
        gravar(casos, base, pasta, leitura, simulado)
        print(f"  Caso {s.semente}: {situacao(caso).lower()}, {segundos(caso.segundos)}, {caso.tokens} tokens" + (f" ({caso.falha})" if caso.falha else ""), flush=True)
    return casos


def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("idiomas", nargs="*", metavar="idioma", help="pt-BR, en ou es")
    a.add_argument("--tudo", action="store_true")
    a.add_argument("--primeira-olhada", action="store_true")
    a.add_argument("--quantos", type=int)
    a.add_argument("--so", type=int, metavar="N")
    a.add_argument("--semente", type=int, default=1, help="outra semente sorteia outro lote")
    a.add_argument("--sorteios", action="store_true")
    a.add_argument("--simular", action="store_true")
    a.add_argument("--saida", type=Path)
    o = a.parse_args()
    idiomas = list(IDIOMAS) if o.tudo else o.idiomas or (["pt-BR"] if o.simular or o.sorteios else [])
    if not idiomas or any(i not in IDIOMAS for i in idiomas): a.error("escolha pt-BR, en, es ou --tudo")

    if o.simular:
        from criacao.simulacao import simular
        pasta = (o.saida or PADRAO / "simulacao").resolve()
        pasta.mkdir(parents=True, exist_ok=True)
        simular(pasta, rodar)
        return print("Relatório de exemplo:", pasta / "casos-pt-BR.md")

    def lote(base):
        quantos = o.so or o.quantos or (2 if o.primeira_olhada else LOTE[base.idioma])
        s = sortear(quantos, base.juizes, len(base.ingredientes["absurdos"]), o.semente)
        return s[-1:] if o.so else s

    if o.sorteios:
        for i in idiomas:
            base = Base(i)
            for s in lote(base):
                ing = base.ingredientes
                print(f'{i} {s.semente:2}: {base.testemunha(s.testemunha)} | {ing["objetos"][s.objeto][0]} | {ing["cenarios"][s.cenario].split(",")[0]} | {ing["absurdos"][s.absurdo][0]} | {s.juiz} | {s.lado}')
        return

    pasta = (o.saida or PADRAO / time.strftime("%Y%m%d-%H%M")).resolve()
    pasta.mkdir(parents=True, exist_ok=True)
    print("Resultados em", pasta, flush=True)
    seguir = {}
    with motor.CodigoDoJogo() as jogo:
        for i in idiomas:
            base = Base(i)
            print(f"\n{i}: carregando a IA...", flush=True)
            try:
                with motor.Llm(i, pasta / f"llama-server-{i}.log") as llm: casos = rodar(base, llm, jogo, lote(base), pasta)
            except motor.PlacaOcupada as e: sys.exit(str(e))
            seguir[i] = criterios(casos)
    print("\nSó seguir se (falta você dizer se tem graça):")
    for i, lista in seguir.items():
        for nome, conta, meta, ok in lista: print(f"  {i}: {nome}: {conta}, e precisa de {meta}: {'atingido' if ok else 'NÃO atingido'}")
    print("Leia:", ", ".join(str(pasta / f"casos-{i}.md") for i in idiomas))


if __name__ == "__main__":
    main()
