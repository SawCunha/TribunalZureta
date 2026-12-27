#!/usr/bin/env python3
"""Leva os textos de docs/casos/ para o jogo: texto-<idioma>.json na pasta de cada caso, em Resources/Casos/<id>/.

Uso: python3 scripts/gerar-casos.py [--destino PASTA/TribunalZureta]
     python3 scripts/gerar-casos.py --conferir IDIOMA [NN ...]   só confere, sem gravar; ex.: --conferir es-419 01 02
Edite docs/casos/<id>/<idioma>.md e rode de novo; nunca edite o JSON. Para se algum caso em português estiver fora do formato de docs/casos/modelo.md.
Tradução fora do formato de docs/casos/traducao.md não entra no jogo, e o script diz qual foi.
"""
import json, re, sys, uuid
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
DESTINO = RAIZ / "jogo/Assets/TribunalZureta"
# Títulos do arquivo de cada idioma. Em "depoimento", o grupo é a testemunha com artigo, sem a contração.
TERMOS = {
    "pt-BR": dict(crime="Crime", minima="Pena mínima", maxima="Pena máxima", suprema="Pena Suprema", sim="sim", verdadeira="Sim", falsa="Falsa",
        narracao="Narração", depoimento="Depoimento d([ao] [^\n]+)", brecha="Brecha", oculta="Testemunha oculta", testemunha="Testemunha", entrada="Entrada",
        favor="Favor", neutro="Neutro", contra="Contra", chave="Chave", fatos="Fatos", provas="Provas", segredo="Segredo do Bandido",
        jornal="Jornal", defesas="Caminhos de defesa", perguntas="Perguntas do juiz", ganchos="Ganchos por juiz", desfechos="Desfechos",
        finais=("Vitória", "Pena mínima cumprida", "Pena máxima cumprida", "Abertura do recurso", "Vitória no recurso", "Derrota no recurso")),
    "en": dict(crime="Crime", minima="Minimum sentence", maxima="Maximum sentence", suprema="Supreme Sentence", sim="yes", verdadeira="Yes", falsa="False",
        narracao="Narration", depoimento="(The [^\n]+)'s statement", brecha="Loophole", oculta="Hidden witness", testemunha="Witness", entrada="Entrance",
        favor="For", neutro="Neutral", contra="Against", chave="Key", fatos="Facts", provas="Evidence", segredo="The Defendant's secret",
        jornal="Newspaper", defesas="Lines of defense", perguntas="Judge's questions", ganchos="Hooks by judge", desfechos="Endings",
        finais=("Victory", "Minimum sentence served", "Maximum sentence served", "Appeal opening", "Victory on appeal", "Defeat on appeal")),
    "es-419": dict(crime="Delito", minima="Pena mínima", maxima="Pena máxima", suprema="Pena Suprema", sim="sí", verdadeira="Sí", falsa="Falsa",
        narracao="Narración", depoimento="Declaración de((?:l| la| los| las) [^\n]+)", brecha="Grieta", oculta="Testigo oculto", testemunha="Testigo", entrada="Entrada",
        favor="A favor", neutro="Neutral", contra="En contra", chave="Clave", fatos="Hechos", provas="Pruebas", segredo="Secreto del Bandido",
        jornal="Periódico", defesas="Caminos de defensa", perguntas="Preguntas del juez", ganchos="Ganchos por juez", desfechos="Desenlaces",
        finais=("Victoria", "Pena mínima cumplida", "Pena máxima cumplida", "Apertura de la apelación", "Victoria en la apelación", "Derrota en la apelación")),
}
TERMOS["es-ES"] = TERMOS["es-419"]
JUIZES = {p["nome"]: p["id"] for p in json.loads((DESTINO / "Resources/Dados/conteudo.json").read_text())["personagens"] if p["papel"] == "Juiz"}
FINAIS = ("vitoria", "minima", "maxima", "recurso", "vitoria-recurso", "derrota-recurso")   # a ordem de "finais", com os nomes que o jogo usa
LADOS = ("Favor", "Neutro", "Contra")


def exigir(ok, erro):
    if not ok: raise ValueError(erro)


def limpo(texto):
    """Sem o negrito e o código do Markdown."""
    return re.sub(r"\*\*|`", "", texto).strip()


def achar(padrao, texto, oque):
    m = re.search(padrao, texto, re.S | re.M)
    exigir(m, f"falta {oque}")
    return m[1].strip()


def secao(texto, titulo):
    return achar(rf"^## {titulo}\n(.*?)(?=^## |\Z)", texto, f'a seção "{titulo}"')


def falado(texto):
    """Um item por parágrafo: o narrador faz uma pausa maior entre eles."""
    linhas = [limpo(l[1:]) for l in texto.splitlines() if l.startswith(">")]
    return [p for p in linhas if p]


def itens(texto, padrao):
    return [limpo(l) for l in re.findall(padrao, texto, re.M)]


def com_artigo(testemunha):
    """ "The cone" -> "the cone"; "l cono" (de "del cono") -> "el cono"."""
    if testemunha.startswith("l "): return "e" + testemunha
    return testemunha.strip().replace("The ", "the ", 1)


def ler(texto, idioma="pt-BR"):
    t = TERMOS[idioma]
    campo = lambda nome: limpo(achar(rf"^- \*\*{t[nome]}:\*\* (.+?)$", texto, t[nome]))
    parte = lambda nome: secao(texto, t[nome])
    testemunha = re.search(rf"^## {t['depoimento']}$", texto, re.M)
    exigir(testemunha, "falta a seção do depoimento")
    dep = secao(texto, re.escape(testemunha[0][3:]))
    provas = [[limpo(c) for c in l.strip().strip("|").split("|")] for l in parte("provas").splitlines()[2:]]
    exigir(all(len(p) == 4 and all(p) and p[2] in (t["verdadeira"], t["falsa"]) for p in provas), "tabela de provas fora do formato")
    oculta = parte("oculta")
    ganchos = {nome: limpo(g) for nome, g in re.findall(r"^- \*\*(.+?):\*\* (.+)$", parte("ganchos"), re.M)}
    exigir(set(ganchos) == set(JUIZES), f"nos ganchos, falta ou sobra: {sorted(set(ganchos) ^ set(JUIZES))}")

    testemunhas = []
    for n in (1, 2, 3):
        quem, entrada = (achar(rf"^### {t['testemunha']} {n}: {p}", oculta, f"a testemunha {n}") for p in (r"(.+?)$", rf"[^\n]+\n\*\*{t['entrada']}:\*\* (.+?)$"))
        versoes = {}
        for lado in LADOS:
            titulo = t[lado.lower()]
            bloco = achar(rf"^#### {titulo} {n}\n(.*?\*\*{t['chave']}:\*\* .+?)$", oculta, f"{titulo} {n}")
            exigir("####" not in bloco, f"{titulo} {n} sem chave")
            versoes[lado] = {"texto": falado(bloco), "chave": limpo(bloco.split(f"**{t['chave']}:**")[1])}
            exigir(versoes[lado]["texto"], f"{titulo} {n} sem fala")
        testemunhas.append({"quem": limpo(quem), "entrada": limpo(entrada), "versoes": versoes})

    caso = {
        "crime": campo("crime"), "penaMinima": campo("minima"), "penaMaxima": campo("maxima"), "penaSuprema": campo("suprema") == t["sim"],
        "narracao": falado(parte("narracao")),
        "testemunha": com_artigo(limpo(testemunha[1])),
        "depoimento": falado(dep), "brecha": limpo(achar(rf"\*\*{t['brecha']}:\*\* (.+?)$", dep, "a brecha")),
        "ocultas": testemunhas,
        "fatos": itens(parte("fatos"), r"^\d+\. (.+)$"),
        "provas": [{"nome": n, "acusacao": a, "falsa": v == t["falsa"], "brecha": b} for n, a, v, b in provas],
        "segredo": limpo(parte("segredo")),
        "defesas": itens(parte("defesas"), r"^- (.+)$"),
        "perguntas": itens(parte("perguntas"), r"^\d+\. (.+)$"),
        "ganchos": {JUIZES[nome]: g for nome, g in ganchos.items()},
        "desfechos": {id_: limpo(achar(rf"^- \*\*{nome}:\*\* (.+?)$", parte("desfechos"), f'o desfecho "{nome}"')) for id_, nome in zip(FINAIS, t["finais"])},
    }
    # Nas traduções, as manchetes só entram depois de aprovadas em português.
    if idioma == "pt-BR" or re.search(rf"^## {t['jornal']}$", texto, re.M):
        caso["jornal"] = [{"titulo": limpo(a), "linha": limpo(b)} for a, b in re.findall(r"^- \*\*(.+?):\*\* (.+)$", parte("jornal"), re.M)]
        exigir(len(caso["jornal"]) == 4, "devem ser 4 manchetes")
    exigir(len(caso["provas"]) == 4 and sum(p["falsa"] for p in caso["provas"]) == 1, "devem ser 4 provas, 1 falsa")
    exigir(len(caso["perguntas"]) == 5, "devem ser 5 perguntas")
    exigir(all(caso[c] for c in ("narracao", "depoimento", "fatos", "defesas")), "seção vazia")
    return caso


def conferir_traducao(caso, original):
    """Adaptar a piada pode mudar tudo, menos as regras do caso."""
    for lista in ("fatos", "defesas"):
        exigir(len(caso[lista]) == len(original[lista]), f"{lista}: {len(caso[lista])}, e em português são {len(original[lista])}")
    exigir([p["falsa"] for p in caso["provas"]] == [p["falsa"] for p in original["provas"]], "a prova falsa não é a mesma do português")
    exigir(caso["penaSuprema"] == original["penaSuprema"], "Pena Suprema diferente do português")


def conferir_crime(numero, caso):
    """docs/jogo/crimes.md e o caso dizem a mesma coisa."""
    linha = achar(rf"^\| {numero} \| (.+?) \|$", (RAIZ / "docs/jogo/crimes.md").read_text(), f"o crime {numero} em crimes.md")
    crime, minima, maxima, suprema = [c.strip() for c in (linha + " ").split("|")]
    for nome, a, b in (("crime", crime, caso["crime"]), ("penaMinima", minima, caso["penaMinima"]), ("penaMaxima", maxima, caso["penaMaxima"])):
        exigir(a.lower() == b.lower(), f'{nome}: "{b}" no caso e "{a}" em crimes.md')
    exigir((suprema == "Sim") == caso["penaSuprema"], "Pena Suprema diferente de crimes.md")


def gravar(caminho, texto, importador):
    # O .meta vem antes: com o editor aberto, a Unity criaria outro.
    meta = caminho.with_name(caminho.name + ".meta")
    if not meta.exists():
        meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n{importador}  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    if texto is None: caminho.mkdir(exist_ok=True)
    elif not caminho.exists() or caminho.read_text() != texto: caminho.write_text(texto)


def ler_todos(idioma):
    casos, erros = {}, []
    for arquivo in sorted((RAIZ / "docs/casos").glob(f"[0-9][0-9]-*/{idioma}.md")):
        id_ = arquivo.parent.name
        try:
            caso = ler(arquivo.read_text(), idioma)
            if idioma == "pt-BR": conferir_crime(int(id_[:2]), caso)
            else: conferir_traducao(caso, ler((arquivo.parent / "pt-BR.md").read_text()))
            casos[id_] = caso
        except ValueError as e: erros.append(f"{id_} ({idioma}): {e}")
    return casos, erros


def main():
    a = sys.argv[1:]
    if "--conferir" in a:
        idioma, *numeros = a[a.index("--conferir") + 1:]
        casos, erros = ler_todos(idioma)
        do_pedido = lambda x: not numeros or x[:2] in numeros
        erros = [e for e in erros if do_pedido(e)]
        print("\n".join(erros + [f"{sum(map(do_pedido, casos))} casos certos em {idioma}"]))
        sys.exit(bool(erros))
    pasta = (Path(a[a.index("--destino") + 1]) if "--destino" in a else DESTINO) / "Resources/Casos"
    todos = {idioma: ler_todos(idioma) for idioma in TERMOS}
    if todos["pt-BR"][1]: sys.exit("\n".join(todos["pt-BR"][1]) + "\nNada foi gravado.")
    for idioma, (casos, erros) in todos.items():
        for id_, caso in casos.items():
            gravar(pasta / id_, None, "folderAsset: yes\nDefaultImporter:\n")
            gravar(pasta / id_ / f"texto-{idioma}.json", json.dumps(caso, ensure_ascii=False, indent=2) + "\n", "TextScriptImporter:\n")
        print(f"{idioma}: {len(casos)} casos em {pasta}" + "".join(f"\n  fora do jogo: {e}" for e in erros))


if __name__ == "__main__":
    main()
