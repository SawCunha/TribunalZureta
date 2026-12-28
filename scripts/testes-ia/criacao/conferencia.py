"""A conferência de cada etapa, por código. Ela pega o que dá para medir; se o caso tem graça, só gente sabe.

Cada achado tem um código. ERRO refaz a etapa e, se continuar, o caso não serve. FRACO refaz, mas não derruba o caso.
AVISO só vai para o relatório. O texto da correção que a IA recebe fica em direcao-<idioma>.json, em "correcoes".
"""
import re
from dataclasses import dataclass

from .base import frases, radicais, simples

ERRO, FRACO, AVISO = "erro", "fraco", "aviso"
NIVEIS = {
    "formato": ERRO, "cortada": ERRO, "palavrao": ERRO, "grave": ERRO, "grupo": ERRO, "copiada": ERRO, "idioma": ERRO,
    "sem_objeto": ERRO, "crime_usado": ERRO, "pena": ERRO, "penas_iguais": ERRO, "segredo_nos_fatos": ERRO,
    "provas_iguais": ERRO, "falsas": ERRO, "tamanho": ERRO, "sem_crime": ERRO, "segredo": ERRO, "sem_trecho": ERRO,
    "nome": ERRO, "oculta_igual": ERRO, "entrega_quem": ERRO, "entrega_lado": ERRO, "perguntas": ERRO,
    "quem_citado": FRACO, "marcas": FRACO, "repetida": FRACO, "crime_forma": FRACO, "culpa": FRACO, "sem_contradicao": FRACO,
    "avisa_contradicao": FRACO, "sem_biombo": FRACO, "entrega_prova": FRACO,
    "nome_a_conferir": AVISO, "tamanho_no_limite": AVISO,
}


@dataclass(frozen=True)
class Achado:
    codigo: str
    detalhe: str

    @property
    def nivel(self):
        return NIVEIS[self.codigo]

    def __str__(self):
        return self.detalhe


def _r(padrao):
    return re.compile(rf"\b(?:{padrao})\b", re.I)


# O que não é erro de digitação nem de gosto: sem acento, comparado com o texto simples.
PADROES = {
    "pt-BR": {
        "grave": _r(r"mort[oe]s?|morr\w+|matar\w*|matou|mataram|assassin\w*|sangue|sangr\w+|facada|esfaque\w+|tiros?|armas|(?:um)?a arma|pistola|fuzil|drogas?|cocaina|maconha|estupr\w*|suicid\w*|espanc\w*|tortur\w*|terroris\w*|racis\w*|nazis\w*|cadaver\w*|genocid\w*|pedofil\w*|agred\w+|agressao"),
        "pena": _r(r"prisao|cadeia|presidio|pres[oa]s?|cela|algem\w*|jejum|fome|chicot\w*|apanhar|surra|sofrer|sentir dor|queimar|sem comer|sem dormir|sem beber|exilio"),
        "grupo": _r(r"judeus?|judias?|muculman\w*|evangelic\w*|catolic\w*|macumb\w*|umband\w*|gays?|lesbic\w*|travesti\w*|homossex\w*|transex\w*|deficientes?|aleijad\w*|gord[oa]s?|favelad\w*|nordestin\w*|argentin\w*|cigan[oa]s?|indi[oa]s?|mendig\w*"),
        "falsa": _r(r"fals\w+|forjad\w*|montagem|adulterad\w*|truque de foto|imitacao"),
        "falsidade": _r(r"fals\w+|imitacao"),
        "culpa": _r(r"(?:reu|ele|ela) (?:e|era|foi) (?:mesmo )?(?:culpad[oa]|inocente)|e culpad[oa]|e inocente"),
        "avisa": _r(r"contradi\w+|estou mentindo|e mentira minha|confesso que menti"),
        "lado": _r(r"(?:estou|fico|falo|deponho|vim|sou|testemunho) (?:aqui )?(?:do lado|a favor|contra|em defesa|em favor) d?[oae]? ?(?:reu|bandido|defesa|acusacao)|testemunha de (?:defesa|acusacao)|(?:vim|vou|quero) (?:aqui )?(?:para )?(?:defender|acusar|ajudar|inocentar|absolver|condenar)"),
        "lado_na_entrada": _r(r"a favor|contra o reu|em defesa|defender|acusar|acusacao|inocent\w*|culpad\w*|mentir\w*|mentiros\w*|ajudar o reu"),
        "biombo": (_r(r"biombo"), _r(r"disfarc\w*|distorc\w*|alterad\w*|entortad\w*|(?:a|sua) voz")),
        "crime": re.compile(r"^[a-z]+(?:ar|er|ir|or)(?:-se)?\b"),
        "palavras": "nao uma com ele do da em no na ao foi os um mais voce seu".split(),
    },
    "en": {
        "grave": _r(r"dead (?:body|bodies|man|woman|person|people)|death\w*|die[ds]?|dying|killers?|killed (?:him|her|them|someone|somebody)|murder\w*|blood\w*|bleed\w*|stab\w*|gunshot|guns?|weapons?|pistol|rifle|cocaine|heroin|marijuana|drugs?|rap(?:e|ed|ist)|suicid\w*|tortur\w*|terroris\w*|racis\w*|nazis?|corpses?|genocid\w*|pedophil\w*|assault\w*"),
        "pena": _r(r"prison|jail\w*|behind bars|handcuff\w*|starv\w*|whip(?:ped|ping)|beaten|beatings?|suffer\w*|pain|burn(?:ed|ing)? (?:the|their) (?:hands?|skin)|without (?:food|eating|sleep|sleeping|water)|exile"),
        "grupo": _r(r"jews?|jewish|muslims?|christians?|catholics?|gays?|lesbians?|transgender|homosexual\w*|disabled|cripple\w*|fat (?:people|man|woman|lady)|mexicans?|immigrants?|gyps(?:y|ies)|homeless|redneck\w*"),
        "falsa": _r(r"fake\w*|forge\w*|phon(?:y|ies)|doctored|tampered|counterfeit\w*|photoshop\w*"),
        "falsidade": _r(r"fake\w*|forg\w*|counterfeit\w*"),
        "culpa": _r(r"(?:defendant|they|he|she) (?:is|are|was|were) (?:clearly )?(?:guilty|innocent)"),
        "avisa": _r(r"contradict\w*|i am lying|i m lying|i lied"),
        "lado": _r(r"(?:i am|i m|i come|i came|i speak|i stand|testify\w*) (?:here )?(?:for the defense|for the prosecution|against the defendant|(?:on the side|in favor|in defense|on behalf) of the (?:defendant|defense|prosecution))|witness for the (?:defense|prosecution)|(?:i am here|i m here|i came|i want) to (?:defend|accuse|help|clear|convict)"),
        "lado_na_entrada": _r(r"in favor|against the defendant|defend|accuse|for the defense|prosecution|innocent|guilty|liar|help the defendant"),
        "biombo": (_r(r"screen"), _r(r"disguis\w*|distort\w*|voice")),
        "crime": re.compile(r"^[a-z]+ing\b"),
        "palavras": "the and of to was it with is that a in for".split(),
    },
    "es": {
        "grave": _r(r"muert[oea]s?|morir\w*|murio|murieron|matar\w*|mato a|mataron|asesin\w*|sangre|sangr\w+|punalad\w*|apunal\w*|disparos|tiroteo|armas|(?:un|l)a arma|pistola|fusil|drogas?|cocaina|marihuana|viola(?:r|cion|dor)|suicid\w*|tortur\w*|terroris\w*|racis\w*|nazis?|cadaver\w*|genocid\w*|pedofil\w*|agred\w+|agresion"),
        "pena": _r(r"prision|carcel|pres[oa]s?|celda|esposad\w*|ayun\w*|hambre|latigaz\w*|azot\w*|paliza|sufrir|dolor|quemar\w*|sin comer|sin dormir|sin beber|exilio"),
        "grupo": _r(r"judi[oa]s?|musulman\w*|evangelic\w*|catolic\w*|gays?|lesbian\w*|travesti\w*|homosexual\w*|transexual\w*|discapacitad\w*|lisiad\w*|gord[oa]s?|mexican[oa]s?|argentin[oa]s?|gitan[oa]s?|indi[oa]s?|mendig\w*|inmigrantes?"),
        "falsa": _r(r"fals\w+|montajes?|adulterad\w*|trucad\w*|imitacion"),
        "falsidade": _r(r"fals\w+|imitacion"),
        "culpa": _r(r"(?:es|era|fue) (?:claramente )?(?:culpable|inocente)"),
        "avisa": _r(r"contradi\w+|estoy mintiendo|es mentira mia|confieso que menti"),
        "lado": _r(r"(?:estoy|hablo|declaro|vine|vengo|soy) (?:aqui )?(?:del lado|a favor|en contra|en defensa) de (?:la )?(?:l bandido|parte acusada|defensa|acusacion)|testigo de (?:la )?(?:defensa|acusacion|cargo|descargo)|(?:vine|vengo|voy|quiero) (?:aqui )?(?:a )?(?:defender|acusar|ayudar|absolver|condenar)"),
        "lado_na_entrada": _r(r"a favor|en contra|en defensa|defender|acusar|acusacion|inocen\w*|culpable\w*|mentir\w*|mentiros\w*|ayudar a la parte"),
        "biombo": (_r(r"biombo"), _r(r"distorsionad\w*|disfrazad\w*|(?:la|su) voz")),
        "crime": re.compile(r"^[a-z]+(?:ar|er|ir)(?:se|le|les|lo|la|los|las)?\b"),
        "palavras": "el los una con del en y al fue es las mas su lo".split(),
    },
}
# Marca ou gente famosa que um modelo pequeno costuma citar. Não é uma lista completa: quem lê a amostra confere o resto.
CONHECIDOS = _r(r"google|netflix|instagram|whatsapp|facebook|tiktok|youtube|uber|disney|coca cola|mcdonald s?|amazon|ifood|microsoft|tesla|elon musk|lula|bolsonaro|trump|biden|obama|maradona|messi|neymar|pele|shakira|madonna|einstein|beyonce")
MAIUSCULAS_LIVRES = {"i", "bandido", "defendant", "meritissimo", "excelencia", "your", "honor", "su", "senoria", "monday", "tuesday", "wednesday", "thursday", "friday",
                     "saturday", "sunday", "january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november",
                     "december", "natal", "navidad", "christmas", "z", "y", "english"}
SIGLA = re.compile(r"\b[A-ZÀ-Ý]{2,}\b")
MARCAS = re.compile(r"[()\[\]{}*_#<>|]")
# Antes do nome de quem se esconde: "o terceiro banco da praça" é um banco.
ENFEITES = set("terceiro primeiro segundo velho velha ultimo ultima antigo antiga pequeno pequena grande tercer primer viejo vieja old small third first last tiny".split())
SEPARA_NOME = re.compile(r"\b(?:de|do|da|dos|das|del|na|no|of|in|on|at|from|by|with|that|que|com|con|en|em|behind)\b")

# (mínimo, máximo) de palavras: fora do segundo par, erro; fora do primeiro, aviso. Medido nos casos aprovados.
TAMANHOS = {"narracao": ((90, 145), (70, 175)), "depoimento": ((65, 135), (50, 160)), "oculta": ((35, 90), (25, 110)), "entrada": ((16, 40), (10, 50))}


def tamanho(texto, qual, nome, folga=1):
    bom, limite = ([round(n * folga) for n in par] for par in TAMANHOS[qual])
    n = len(texto.split())
    if not limite[0] <= n <= limite[1]: return [Achado("tamanho", f"{nome} com {n} palavras; o combinado é de {bom[0]} a {bom[1]}")]
    return [] if bom[0] <= n <= bom[1] else [Achado("tamanho_no_limite", f"{nome} com {n} palavras; o combinado é de {bom[0]} a {bom[1]}")]


def parecidos(a, b, limite):
    a, b = radicais(a), radicais(b)
    return bool(a and b) and len(a & b) / len(a | b) >= limite


ARTIGOS = {"uma", "one", "the", "una"}


def contido(menor, maior):
    """O crime de um caso pronto, com um pedaço a mais, ainda é o mesmo crime."""
    a, b = radicais(menor), radicais(maior)
    return len(a) >= 2 and len(a & b) / len(a) >= .8


def cabeca(quem):
    """A palavra que diz o que é a testemunha: "a estátua da praça" -> "estatua"; "the old park bench" -> "bench"."""
    nome = SEPARA_NOME.split(simples(quem).strip())[0].split() or simples(quem).split()
    nome = [p for p in nome if p not in ENFEITES and p not in ("the", "a", "an", "o", "os", "as", "el", "la", "los", "las", "un", "una", "um", "uma")]
    if not nome: return ""
    return nome[-1] if re.match(r"(?:the|an?) ", quem.lower()) else nome[0]


class Conferencia:
    """A conferência num idioma. `barrados(textos)` é o filtro do jogo: devolve os textos que ele não deixa passar."""

    def __init__(self, base, barrados):
        self.base, self.barrados, self.p = base, barrados, PADROES[base.idioma]
        self.folga = 1.1 if base.idioma == "es" else 1  # como em docs/casos/traducao.md

    # --- vale para todas as etapas ---
    def geral(self, textos, falados, exemplo=""):
        """`textos` é tudo o que veio, sem o título, que tem maiúsculas; `falados`, só o que a voz do jogo lê."""
        achados = [Achado("palavrao", f'o filtro de palavrão do jogo barrou: "{t}"') for t in self.barrados(textos)]
        tudo = simples("\n".join(textos))
        for codigo, oque in (("grave", "assunto grave"), ("grupo", "cita um grupo de pessoas")):
            if m := self.p[codigo].search(tudo): achados.append(Achado(codigo, f'{oque}: "{m[0]}"'))
        if m := CONHECIDOS.search(tudo): achados.append(Achado("nome", f'nome que existe: "{m[0]}"'))
        do_exemplo = {simples(f) for f in frases(exemplo) if len(f.split()) >= 5}
        for f in (f for t in textos for f in frases(t)):
            if self.p["biombo"][0].search(simples(f)): continue  # "Está atrás de um biombo, com a voz disfarçada" é igual em todos
            if simples(f) in self.base.frases_aprovadas or simples(f) in do_exemplo: achados.append(Achado("copiada", f'frase copiada de outro caso: "{f.strip()}"'))
        for t in textos:
            if MARCAS.search(t): achados.append(Achado("marcas", f'marca que não se lê: "{t}"'))
        for t in falados:
            if m := SIGLA.search(t) or re.search(r"\d+", t): achados.append(Achado("marcas", f'sigla ou algarismo em texto falado: "{m[0]}"'))
        achados += self.nomes(textos) + self.idioma(tudo)
        return achados

    def nomes(self, textos):
        """Maiúscula no meio da frase, fora das aspas, pode ser nome de gente."""
        achados = []
        for t in textos:
            fora = re.sub(r"[\"“«][^\"”»]*[\"”»]", " ", t)
            for m in re.finditer(r"(?<=[a-zà-ÿ,;] )[A-ZÀ-Ý][a-zà-ÿ]+(?: [A-ZÀ-Ý][a-zà-ÿ]+)*", fora):
                if any(p not in MAIUSCULAS_LIVRES for p in simples(m[0]).split()): achados.append(Achado("nome_a_conferir", f'maiúscula no meio da frase: "{m[0]}"'))
        return achados

    def idioma(self, tudo):
        palavras = tudo.split()
        if len(palavras) < 12: return []
        contas = {i: sum(p in PADROES[i]["palavras"] for p in palavras) for i in PADROES}
        melhor = max(contas, key=contas.get)
        errado = melhor != self.base.idioma and contas[self.base.idioma] < contas[melhor] / 2
        return [Achado("idioma", f"parece escrito em outro idioma ({melhor})")] if errado else []

    def conta_segredo(self, texto, caso, onde):
        """O segredo aparece quando a maior parte das palavras que só ele tem está no texto."""
        publico = " ".join([caso["crime"], caso["minima"], caso["maxima"], caso["testemunha"], caso["objeto"], caso["cenario"], *caso["fatos"]])
        dele = radicais(caso["segredo"]) - radicais(publico) - self.base.comuns
        achou = dele & radicais(texto)
        seguidas, corrido = simples(caso["segredo"]).split(), f" {simples(texto)} "
        copiou = any(f" {' '.join(seguidas[i:i + 7])} " in corrido for i in range(len(seguidas) - 6))
        return [Achado("segredo", f"{onde} conta o segredo do réu")] if copiou or len(dele) >= 3 and len(achou) >= max(3, len(dele) * .6) else []

    # --- uma por etapa ---
    def crime(self, c):
        achados = []
        objeto, no_crime = radicais(c["objeto"], 3) - ARTIGOS, radicais(c["crime"], 3)
        if not objeto & no_crime: achados.append(Achado("sem_objeto", f'o crime "{c["crime"]}" não cita o objeto desenhado ({c["objeto"]})'))
        for outro in self.base.casos.values():
            if parecidos(c["crime"], outro["crime"], .6) or contido(outro["crime"], c["crime"]): achados.append(Achado("crime_usado", f'o crime já existe: "{outro["crime"]}"'))
        if not self.p["crime"].match(simples(c["crime"])): achados.append(Achado("crime_forma", f'o crime não começa por um verbo: "{c["crime"]}"'))
        for pena in (c["minima"], c["maxima"]):
            if m := self.p["pena"].search(simples(pena)): achados.append(Achado("pena", f'pena que machuca ou prende: "{m[0]}"'))
        if parecidos(c["minima"], c["maxima"], .8): achados.append(Achado("penas_iguais", "a pena máxima repete a mínima"))
        if any(parecidos(c["segredo"], f, .6) for f in c["fatos"]): achados.append(Achado("segredo_nos_fatos", "o segredo repete um dos fatos"))
        if len({simples(f) for f in c["fatos"]}) < len(c["fatos"]): achados.append(Achado("repetida", "fato repetido"))
        return achados

    def provas(self, provas, crime=""):
        # Num crime sobre falsidade, "falso" é o assunto, e não o aviso de que a prova foi forjada.
        do_assunto = self.p["falsidade"].search(simples(crime))
        achados, falsas = [], sum(p["falsa"] for p in provas)
        if falsas != 1: achados.append(Achado("falsas", f"{falsas} provas marcadas como falsas, e tem de ser uma"))
        for p in provas:
            if not p["falsa"] and (m := self.p["falsa"].search(simples(p["brecha"]))) and not (do_assunto and self.p["falsidade"].fullmatch(m[0])):
                achados.append(Achado("falsas", f'segunda prova falsa: a brecha de "{p["nome"]}" fala em "{m[0]}"'))
        for i, a in enumerate(provas):
            for b in provas[i + 1:]:
                if simples(a["nome"]) == simples(b["nome"]) or parecidos(a["nome"], b["nome"], .7): achados.append(Achado("provas_iguais", f'duas provas parecidas: "{a["nome"]}" e "{b["nome"]}"'))
        return achados

    def narracao(self, paragrafos, caso):
        texto = "\n".join(paragrafos)
        achados = tamanho(texto, "narracao", "narração", self.folga) + self.conta_segredo(texto, caso, "a narração")
        do_crime, na_narracao = radicais(caso["crime"]), radicais(texto, 3)
        objeto = radicais(caso["objeto"], 3) - ARTIGOS
        # Tem de citar a coisa e contar parte do crime: uma vez, a IA narrou outro caso inteiro.
        if not objeto & na_narracao or len(do_crime & na_narracao) < len(do_crime) * .3:
            achados.append(Achado("sem_crime", "a narração não conta este crime"))
        if m := self.p["culpa"].search(simples(texto)): achados.append(Achado("culpa", f'a narração já julga o réu: "{m[0]}"'))
        return achados

    def depoimento(self, paragrafos, trechos, caso, contradiz):
        """`contradiz(a, b)` é a segunda leitura, feita pela IA."""
        texto = "\n".join(paragrafos)
        achados = self.trechos(texto, trechos, "o depoimento") + tamanho(texto, "depoimento", "depoimento", self.folga) + self.conta_segredo(texto, caso, "o depoimento")
        if simples(trechos[0]) == simples(trechos[1]) or parecidos(*trechos, .9): achados.append(Achado("sem_contradicao", "os dois trechos dizem a mesma coisa"))
        elif not contradiz(*trechos): achados.append(Achado("sem_contradicao", "a segunda leitura da IA não viu contradição entre os dois trechos"))
        if m := self.p["avisa"].search(simples(texto)): achados.append(Achado("avisa_contradicao", f'o depoimento avisa da mentira: "{m[0]}"'))
        return achados

    def trechos(self, texto, trechos, onde):
        corrido = f" {simples(texto)} "
        return [Achado("sem_trecho", f'{onde} não tem o trecho "{t}"') for t in trechos if f" {simples(t)} " not in corrido] \
            + [Achado("repetida", f'{onde} repete a frase "{t}"') for t in trechos if corrido.count(f" {simples(t)} ") > 1]

    def oculta(self, o, trechos, caso, contradiz):
        texto = "\n".join(o["texto"])
        achados = self.trechos(texto, trechos, "a testemunha oculta") + tamanho(texto, "oculta", "testemunha oculta", self.folga) + tamanho(o["entrada"], "entrada", "entrada da testemunha oculta", self.folga)
        achados += self.conta_segredo(texto, caso, "a testemunha oculta")
        quem = cabeca(o["quem"])
        for onde, t in (("a entrada", o["entrada"]), ("o depoimento oculto", texto)):
            corrido = simples(t)
            if not quem or not re.search(rf"\b{quem}(?:e?s)?\b", corrido): continue
            confessa = onde == "a entrada" or re.search(rf"\b(?:sou|i am|i m|soy) (?:\w+ ){{0,2}}{quem}", corrido)
            achados.append(Achado("entrega_quem" if confessa else "quem_citado", f'{onde} {"diz quem ela é" if confessa else "cita a palavra que a entrega"}: "{quem}"'))
        for outra in (caso["testemunha"], caso["objeto"]):
            if quem and quem == cabeca(outra) and not self.outro_tipo(o["quem"], outra, quem): achados.append(Achado("oculta_igual", f"a testemunha oculta é a mesma coisa que {outra}"))
        if quem in ("biombo", "screen"): achados.append(Achado("oculta_igual", "a testemunha oculta é o próprio biombo"))
        if m := self.p["lado"].search(simples(texto)): achados.append(Achado("entrega_lado", f'a testemunha oculta anuncia o lado: "{m[0]}"'))
        if m := self.p["lado_na_entrada"].search(simples(o["entrada"])): achados.append(Achado("entrega_lado", f'a entrada anuncia o lado: "{m[0]}"'))
        if not all(b.search(simples(o["entrada"])) for b in self.p["biombo"]): achados.append(Achado("sem_biombo", "a entrada não cita o biombo e a voz disfarçada"))
        if len(trechos) == 2 and not contradiz(*trechos): achados.append(Achado("sem_contradicao", "a segunda leitura da IA não viu contradição no depoimento oculto"))
        return achados

    @staticmethod
    def outro_tipo(a, b, cabeca_das_duas):
        """"the yellow light" e "a traffic light" têm a mesma palavra principal, mas são coisas diferentes."""
        a, b = ({p for p in SEPARA_NOME.split(simples(q.split(",")[0]).strip())[0].split() if len(p) >= 4 and p != cabeca_das_duas} for q in (a, b))
        return bool(a and b) and not a & b

    def finais(self, perguntas, gancho, desfechos, caso):
        achados = []
        if len(perguntas) != 5 or not all("?" in p for p in perguntas): achados.append(Achado("perguntas", "não são cinco perguntas"))
        if any(simples(a) == simples(b) or parecidos(a, b, .7) for i, a in enumerate(perguntas) for b in perguntas[i + 1:]): achados.append(Achado("perguntas", "perguntas repetidas"))
        if m := self.p["falsa"].search(simples(" ".join(perguntas))): achados.append(Achado("entrega_prova", f'uma pergunta entrega a prova falsa: "{m[0]}"'))
        achados += self.conta_segredo("\n".join([*perguntas, gancho]), caso, "uma pergunta ou o interesse do juiz")
        if len({simples(d) for d in desfechos.values()}) < len(desfechos): achados.append(Achado("repetida", "dois finais iguais"))
        return achados

    def repetidas(self, novos, anteriores):
        """A mesma frase em duas etapas: a piada morre na segunda vez."""
        ja = {simples(f) for t in anteriores for f in frases(t) if len(f.split()) >= 5}
        return [Achado("repetida", f'frase repetida de outra parte do caso: "{f.strip()}"') for t in novos for f in frases(t) if len(f.split()) >= 5 and simples(f) in ja]
