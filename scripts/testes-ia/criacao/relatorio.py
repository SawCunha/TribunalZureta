"""O relatório para ler com prazer e o resumo dos critérios do "Só seguir se" (docs/plano-1.1.0.md, item 17)."""
import shutil, statistics

from .base import RAIZ, simples
from .conferencia import AVISO, ERRO, FRACO
from .criador import ETAPAS, LIMITE, NOME_DA_ETAPA

IDIOMA = {"pt-BR": "português", "en": "inglês", "es": "espanhol"}
LADO = {"Contra": "contra o réu", "Favor": "a favor do réu", "Neutro": "neutra"}
FINAL = {"vitoria": "Absolvido", "minima": "Pena mínima", "maxima": "Pena máxima", "recurso": "Abre o recurso", "vitoria-recurso": "Ganha o recurso", "derrota-recurso": "Perde o recurso"}
META = .8               # 16 de 20
METADE = .5             # graça em pelo menos 10 de 20: quem diz é o usuário


def segundos(s):
    return f"{s:.1f}".replace(".", ",") + " s"


def citar(paragrafos, destaques=()):
    """Bloco de citação, com cada trecho destacado e numerado."""
    saida = []
    for p in paragrafos:
        for n, t in enumerate(destaques, 1): p = p.replace(t, f"**{t}** {'①②'[n - 1] if len(destaques) > 1 else ''}".rstrip())
        saida.append("> " + p)
    return "\n>\n".join(saida)


def copiar_desenhos(s, base, pasta):
    destino, nomes = pasta / "desenhos", {}
    destino.mkdir(exist_ok=True)
    for peca, numero in (("cenario", s.cenario), ("objeto", s.objeto), ("testemunha", s.testemunha)):
        nomes[peca] = f"desenhos/{peca}-{numero}.svg"
        if not (pasta / nomes[peca]).exists(): shutil.copyfile(RAIZ / "arte/casos" / base.ids[numero] / "svg" / f"{peca}.svg", pasta / nomes[peca])
    return nomes


def situacao(caso):
    return "Passou" if caso.passou else "Entraria um caso de reserva"


def um_caso(caso, base, pasta):
    s, ing = caso.sorteio, base.ingredientes
    d = {}
    for t in caso.escolhidas.values(): d.update(t.valores or {})
    figuras = copiar_desenhos(s, base, pasta)
    ficha = base.ficha(s.juiz)
    out = [f'## {s.semente}. {d.get("titulo", "Sem título")}', "",
           f"**{situacao(caso)}** em {segundos(caso.segundos)}, com {caso.tokens} tokens." + (f" Motivo: {caso.falha}." if caso.falha else ""), "",
           f'<img src="{figuras["cenario"]}" width="300"> <img src="{figuras["objeto"]}" width="150"> <img src="{figuras["testemunha"]}" width="150">', "",
           f'*Sorteado: {base.testemunha(s.testemunha)}, {ing["objetos"][s.objeto][0]}; {ing["cenarios"][s.cenario]}. Absurdo: {ing["absurdos"][s.absurdo][1].split(":")[0]}. Quem julga: {ficha["nome"]}.*', ""]
    if "crime" in d:
        out += [f'- **Crime:** {d["crime"]}', f'- **Pena mínima:** {d["minima"]}', f'- **Pena máxima:** {d["maxima"]}' + (" *(e vale a Pena Suprema)*" if s.suprema else ""), ""]
    if "paragrafos" in d: out += ["### Narração", citar(d["paragrafos"]), ""]
    if "provas" in d:
        out += ["### Provas"]
        for n, p in enumerate(d["provas"], 1):
            out += [f'{n}. {p["nome"]}' + (" — **esta é a falsa**" if p["falsa"] else ""), f'   - Parece mostrar: {p["acusacao"]}', f'   - Brecha: {p["brecha"]}']
        out.append("")
    if "depoimento" in d:
        out += [f'### Depoimento: {base.testemunha(s.testemunha)}', citar(d["depoimento"], d["trechos"]), "", f'**A mentira:** {d["brecha"]}', ""]
    if "oculta" in d:
        o = d["oculta"]
        out += ["### Testemunha oculta", f'*{o["entrada"]}*', "", citar(o["texto"], d["trechosDaOculta"]), "", f'**Quem é:** {o["quem"]}, {LADO[o["lado"]]}. **Chave:** {o["chave"]}', ""]
    if "perguntas" in d:
        out += ["### No julgamento", *[f"{n}. {p}" for n, p in enumerate(d["perguntas"], 1)], "", f'**O que interessa ao juiz:** {d["gancho"]}', "",
                *[f"- **{FINAL[f]}:** {t}" for f, t in d["desfechos"].items()], ""]
    if "segredo" in d:
        out += ["### A verdade", *[f"- {f}" for f in d["fatos"]], "", f'**Segredo do réu:** {d["segredo"]}', ""]
    out += ["### O que a conferência apontou"]
    achados = [(NOME_DA_ETAPA[e], a) for e in ETAPAS if e in caso.escolhidas for a in caso.escolhidas[e].achados]
    nomes = {ERRO: "Erro", FRACO: "Defeito leve", AVISO: "Aviso"}
    out += [f"- {nomes[a.nivel]}, etapa {e}: {a}" for e, a in achados] or ["- Nada."]
    for e in caso.refeitas:
        primeira = caso.etapas[e][0]
        motivos = "; ".join(dict.fromkeys(str(a) for a in primeira.achados if a.nivel != AVISO)) or "resposta interrompida"
        out.append(f"- A etapa {NOME_DA_ETAPA[e]} foi refeita. Na primeira vez: {motivos}")
    out += ["", "| Etapa | Tempo | Tokens lidos | Tokens escritos | Vezes |", "|---|---|---|---|---|"]
    for e, ts in caso.etapas.items():
        chamadas = [r for t in ts for _, r in t.chamadas]
        out.append(f"| {NOME_DA_ETAPA[e]} | {segundos(sum(t.segundos for t in ts))} | {sum(r.lidos for r in chamadas)} | {sum(r.tokens for r in chamadas)} | {len(ts)} |")
    return "\n".join(out + ["", "**Achei graça?** ( ) sim ( ) não", "", "---", ""])


def criterios(casos):
    """[(critério, conta, meta, atingiu)], o que dá para medir sem gente."""
    n = len(casos)
    meta = -(-n * 4 // 5)  # 80%, arredondado para cima
    passaram = sum(c.passou and c.segundos <= LIMITE for c in casos)
    justas = sum(c.contradicao_justa for c in casos)
    return [("Passaram na conferência em até 60 segundos", passaram, meta, passaram >= meta), ("Têm uma contradição justa", justas, meta, justas >= meta)]


def resumo(casos, base, leitura=None, simulado=False):
    n, idioma = len(casos), base.idioma
    tempos = [c.segundos for c in casos]
    out = [f"# Casos criados pela IA em {IDIOMA[idioma]}", ""]
    if simulado: out += ["> **Isto é uma simulação.** O texto foi escrito à mão, para mostrar o formato do relatório; nenhuma IA rodou, e os tempos são inventados.", ""]
    out += ["## Resumo", "", "| Só seguir se | Deu | Precisa | |", "|---|---|---|---|"]
    out += [f"| {nome} | {conta} de {n} | {meta} | {'Atingido' if ok else '**Não atingido**'} |" for nome, conta, meta, ok in criterios(casos)]
    out += [f"| Você achou graça | só você sabe | {-(-n // 2)} | marque no fim de cada caso |", "",
            f"- **Tempo por caso:** {segundos(statistics.median(tempos))} no meio da lista; o mais lento, {segundos(max(tempos))}. **Tokens:** {round(statistics.median(c.tokens for c in casos))} no meio da lista."]
    if leitura:
        certos, total, erros = leitura
        out.append(f"- **Dá para confiar na conta das contradições?** Quem decide se as frases se contradizem é a própria IA. Em pares que já conhecemos, ela acertou {certos} de {total}. Vale conferir lendo os trechos ① e ② de cada caso.")
        out += [f"  - Errou: {e}" for e in erros]
    refeitas, motivos = {}, {}
    for c in casos:
        for e in c.refeitas: refeitas[e] = refeitas.get(e, 0) + 1
        for ts in c.etapas.values():
            for a in {a.codigo: a for t in ts for a in t.achados if a.nivel != AVISO}: motivos[a] = motivos.get(a, 0) + 1
    if refeitas: out.append("- **Etapas refeitas:** " + "; ".join(f"{NOME_DA_ETAPA[e]}, {refeitas[e]} {'vez' if refeitas[e] == 1 else 'vezes'}" for e in ETAPAS if e in refeitas) + ".")
    if motivos: out.append("- **O que mais falhou** (código, em quantas etapas): " + ", ".join(f"`{m}` {q}" for m, q in sorted(motivos.items(), key=lambda x: -x[1])) + ".")
    crimes = [c.escolhidas["crime"].valores["crime"] for c in casos if c.escolhidas.get("crime") and c.escolhidas["crime"].valores]
    if len({simples(c) for c in crimes}) < len(crimes): out.append("- **Atenção:** há crimes iguais no lote.")
    out += ["", "| Etapa | Tempo, no meio da lista | O pior | Tokens escritos |", "|---|---|---|---|"]
    for e in ETAPAS:
        t = [(sum(x.segundos for x in c.etapas[e]), sum(r.tokens for x in c.etapas[e] for _, r in x.chamadas)) for c in casos if e in c.etapas]
        if t: out.append(f"| {NOME_DA_ETAPA[e]} | {segundos(statistics.median(x[0] for x in t))} | {segundos(max(x[0] for x in t))} | {round(statistics.median(x[1] for x in t))} |")
    out += ["", "| # | Caso | Crime | Situação | Tempo | Contradição justa |", "|---|---|---|---|---|---|"]
    for c in casos:
        d = c.escolhidas["crime"].valores if c.escolhidas.get("crime") and c.escolhidas["crime"].valores else {}
        out.append(f'| {c.sorteio.semente} | {d.get("titulo", "-")} | {d.get("crime", "-")} | {situacao(c)} | {segundos(c.segundos)} | {"sim" if c.contradicao_justa else "não"} |')
    return "\n".join(out + ["", "---", ""])


def relatorio(casos, base, pasta, leitura=None, simulado=False):
    return resumo(casos, base, leitura, simulado) + "\n" + "\n".join(um_caso(c, base, pasta) for c in casos)
