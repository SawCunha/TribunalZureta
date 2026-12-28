"""As 6 etapas: pede, confere, refaz uma vez o que falhou e monta o caso no formato do jogo."""
import random
import re
import time
from dataclasses import dataclass, field

from . import formato
from .base import FINAIS, frases, simples
from .conferencia import AVISO, ERRO, FRACO, Achado, Conferencia, cabeca

SEM_REFAZER = 45.0      # s: daqui em diante, nada é refeito
LIMITE = 60.0           # s: daqui em diante, entra um caso de reserva
ETAPAS = ("crime", "provas", "narracao", "depoimento", "oculta", "finais")
NOME_DA_ETAPA = {"crime": "1. Crime, fatos e segredo", "provas": "2. Provas", "narracao": "3. Narração", "depoimento": "4. Depoimento e contradição",
                 "oculta": "5. Testemunha oculta", "finais": "6. Perguntas, juiz e finais"}
# Quanto a IA pode inventar em cada pedido, e um teto de tamanho para o caso de ela se perder.
GERACAO = {"crime": (.7, 800), "provas": (.7, 800), "narracao": (.7, 600), "contradicao": (.7, 180), "depoimento": (.7, 550),
           "oculta": (.7, 220), "entrada": (.7, 160), "depoimentoOculto": (.7, 400), "finais": (.7, 800)}
TOP_P = .95


class Demorou(Exception):
    """Passou do limite no meio da resposta. Leva o que já tinha sido gasto."""

    def __init__(self, resposta):
        super().__init__("passou do limite de tempo")
        self.resposta = resposta


@dataclass
class Resposta:
    texto: str
    segundos: float = 0
    tokens: int = 0         # escritos
    lidos: int = 0          # do pedido, sem os que a LLM ainda tinha na memória
    completa: bool = True   # False: bateu no teto de tokens


@dataclass
class Tentativa:
    achados: list = field(default_factory=list)
    chamadas: list = field(default_factory=list)    # (pedido, Resposta)
    segundos: float = 0
    valores: dict = None

    @property
    def nota(self):
        """Menor é melhor: primeiro os erros, depois os defeitos leves."""
        return (sum(a.nivel == ERRO for a in self.achados), sum(a.nivel == FRACO for a in self.achados))

    @property
    def serve(self):
        return self.valores is not None and self.nota[0] == 0


@dataclass
class Caso:
    sorteio: object
    idioma: str
    etapas: dict = field(default_factory=dict)      # nome -> [Tentativa]
    escolhidas: dict = field(default_factory=dict)  # nome -> Tentativa
    segundos: float = 0
    falha: str = None       # por que entraria um caso de reserva
    pronto: dict = None     # como CasoInventado, do jogo

    @property
    def passou(self):
        return self.falha is None

    @property
    def tokens(self):
        return sum(r.tokens for ts in self.etapas.values() for t in ts for _, r in t.chamadas)

    @property
    def refeitas(self):
        return [n for n, ts in self.etapas.items() if len(ts) > 1]

    def achados(self, *niveis):
        return [a for t in self.escolhidas.values() for a in t.achados if a.nivel in niveis]

    @property
    def contradicao_justa(self):
        """Os dois trechos estão no depoimento, e a segunda leitura da IA concorda que eles se contradizem."""
        t = self.escolhidas.get("depoimento")
        return bool(t and t.serve and not any(a.codigo == "sem_contradicao" for a in t.achados))


def preencher(modelo, **valores):
    # Uma passada só: um texto da IA com "{fatos}" não vira outro campo.
    return re.sub(r"\{(\w+)\}", lambda m: str(valores[m[1]]) if m[1] in valores else m[0], modelo)


class Criador:
    def __init__(self, base, llm, barrados, relogio=time.monotonic):
        self.base, self.d, self.llm, self.relogio = base, base.direcao, llm, relogio
        self.conferencia = Conferencia(base, barrados)

    # --- o caso inteiro ---
    def criar(self, sorteio, ao_terminar=lambda etapa, tentativa: None):
        caso = Caso(sorteio, self.base.idioma)
        self.caso, self.inicio = caso, self.relogio()
        dados = self.dados = self.do_sorteio(sorteio)
        for etapa in ETAPAS:
            melhor = None
            for vez in range(2):
                if vez and self.decorrido() >= SEM_REFAZER: break
                tentativa = Tentativa()
                caso.etapas.setdefault(etapa, []).append(tentativa)
                comeco = self.relogio()
                try:
                    getattr(self, "etapa_" + etapa)(tentativa, vez, melhor.achados if vez else [])
                except formato.ForaDoFormato as e:
                    tentativa.achados.append(Achado("formato", f"formato errado: {e}"))
                except Demorou as e:
                    tentativa.chamadas.append(("interrompida", e.resposta))
                    caso.falha = f"passou de {LIMITE:.0f} segundos na etapa {NOME_DA_ETAPA[etapa]}"
                tentativa.segundos = self.relogio() - comeco
                ao_terminar(etapa, tentativa)
                if caso.falha: break
                if melhor is None or tentativa.valores and (not melhor.valores or tentativa.nota < melhor.nota): melhor = tentativa
                if tentativa.nota == (0, 0): break
            if melhor: caso.escolhidas[etapa] = melhor
            if caso.falha: break
            if not melhor.serve:
                caso.falha = f"a etapa {NOME_DA_ETAPA[etapa]} não passou na conferência"
                break
            dados.update(melhor.valores)
        caso.segundos = self.decorrido()
        if caso.passou and caso.segundos > LIMITE: caso.falha = f"passou de {LIMITE:.0f} segundos"
        if len(caso.escolhidas) == len(ETAPAS) and all(t.serve for t in caso.escolhidas.values()): caso.pronto = self.montar(sorteio)
        return caso

    def decorrido(self):
        return self.relogio() - self.inicio

    def do_sorteio(self, s):
        b, i = self.base, self.base.ingredientes
        ficha = b.ficha(s.juiz)
        return {"testemunha": b.testemunha(s.testemunha), "desenhoDaTestemunha": i["testemunhas"][s.testemunha], "objeto": i["objetos"][s.objeto][0],
                "desenhoDoObjeto": i["objetos"][s.objeto][1], "cenario": i["cenarios"][s.cenario], "absurdo": i["absurdos"][s.absurdo][1],
                "juiz": f'{ficha["nome"]}, {ficha["cargo"]}', "ficha": "\n".join([ficha["ficha"].splitlines()[0], *re.findall(r"^- Improvis.*$", ficha["ficha"], re.M)])}

    # --- pedir ---
    def pedir(self, tentativa, pedido, linhas, vez, recusados=(), exemplo="", **extras):
        """Devolve os campos lidos. O que há de errado neles vai para a tentativa."""
        valores = {**self.dados, **extras, "exemplo": exemplo}
        texto = preencher(self.d["pedidos"][pedido], **valores)
        correcoes = dict.fromkeys(self.d["correcoes"][a.codigo] for a in recusados if a.nivel != AVISO)
        if correcoes: texto += "\n\n" + self.d["correcao"] + "\n" + "\n".join("- " + c for c in correcoes)
        temperatura, teto = GERACAO[pedido]
        # Semente fixa por caso, pedido e tentativa: rodar de novo dá o mesmo caso.
        semente = self.caso.sorteio.semente * 1000 + list(GERACAO).index(pedido) * 10 + vez
        r = self.gerar([("system", self.d["instrucoes"]), ("user", texto)], formato.gramatica(linhas), teto, temperatura, semente)
        tentativa.chamadas.append((pedido, r))
        if not r.completa: tentativa.achados.append(Achado("cortada", "a resposta bateu no teto de tamanho"))
        lidos = formato.ler(r.texto, linhas)
        tentativa.achados += [Achado("cortada", f'frase cortada no limite: "…{t[-60:]}"') for t in formato.cortadas(lidos, linhas)]
        return lidos

    def gerar(self, mensagens, gramatica, teto, temperatura, semente):
        falta = LIMITE - self.decorrido()
        if falta <= 0: raise Demorou(Resposta(""))
        return self.llm.gerar(mensagens, gramatica, teto, temperatura, TOP_P, semente, falta)

    def contradiz(self, tentativa):
        def perguntar(a, b):
            # O motivo vem antes, e a conclusão, em palavras: respondendo só um número, a IA errava metade dos pares conhecidos.
            r = self.gerar([("user", preencher(self.d["haContradicao"], a=a, b=b))], formato.veredito(self.d), 120, 0, 1)
            tentativa.chamadas.append(("haContradicao", r))
            return r.texto.strip().endswith(self.d["conclusoes"]["contradiz"])
        return perguntar

    def exemplo(self):
        return self.base.casos[self.caso.sorteio.exemplo]

    def mentira(self, qual):
        """(tipo de contradição sorteado, o exemplo dele escrito no formato da resposta)"""
        tipo, *trechos = self.d["mentiras"][qual]
        return tipo, "\n".join(f'{self.d["rotulos"]["trecho"].replace("{n}", str(n))}: {t}' for n, t in enumerate(trechos, 1))

    # --- as etapas ---
    def etapa_crime(self, t, vez, recusados):
        linhas = formato.crime(self.d)
        exemplo, exemplo2 = (formato.escrever({"crime": [e["crime"]], "fato": e["fatos"][:5], "segredo": [e["segredo"]], "minima": [e["penaMinima"]], "maxima": [e["penaMaxima"]],
                                               "titulo": [self.base.nomes[n]]}, linhas)
                             for n in (self.caso.sorteio.exemplo, self.caso.sorteio.exemplo2) for e in (self.base.casos[n],))
        v = self.pedir(t, "crime", linhas, vez, recusados, exemplo, exemplo2=exemplo2, usado=self.base.casos[self.caso.sorteio.objeto]["crime"])
        novo = {"fatos": v["fato"], **{k: v[k][0].rstrip(" .") for k in ("crime", "minima", "maxima", "titulo")}, "segredo": v["segredo"][0]}
        novo["crime"] = novo["crime"][0].lower() + novo["crime"][1:]
        t.achados += self.conferencia.crime({**self.dados, **novo})
        t.achados += self.conferencia.geral([novo["crime"], novo["minima"], novo["maxima"], novo["segredo"], *novo["fatos"]], [novo["crime"], novo["minima"], novo["maxima"]], exemplo + "\n" + exemplo2)
        # O título vai à parte: as maiúsculas dele não são nome de gente, mas o filtro vale igual.
        t.achados += [a for a in self.conferencia.geral([novo["titulo"]], []) if a.codigo != "nome_a_conferir"]
        t.valores = novo

    def etapa_provas(self, t, vez, recusados):
        s, e = self.caso.sorteio, self.exemplo()
        falsa = [p["falsa"] for p in e["provas"]].index(True) + 1
        exemplo = formato.escrever({"prova": [p["nome"] for p in e["provas"]], "acusacao": [p["acusacao"] for p in e["provas"]], "brecha": [p["brecha"] for p in e["provas"]]}, formato.provas(self.d, falsa))
        linhas = formato.provas(self.d, s.falsa)
        v = self.pedir(t, "provas", linhas, vez, recusados, exemplo, falsa=s.falsa, fatos=self.fatos())
        # O rótulo diz qual é a falsa. Na lista de rótulos da linha, a verdadeira vem primeiro, menos na sorteada.
        provas = [{"nome": n, "acusacao": a, "falsa": (qual == 0) == (i + 1 == s.falsa), "brecha": b}
                  for i, (n, a, b, qual) in enumerate(zip(v["prova"], v["acusacao"], v["brecha"], v["rotulo:prova"]))]
        t.achados += self.conferencia.provas(provas, self.dados["crime"]) + self.conferencia.geral([p[k] for p in provas for k in ("nome", "acusacao", "brecha")], [], exemplo)
        t.valores = {"provas": provas}

    def etapa_narracao(self, t, vez, recusados):
        exemplo = "\n".join(self.exemplo()["narracao"])
        v = self.pedir(t, "narracao", formato.narracao(), vez, recusados, exemplo, fatos=self.fatos())["narracao"]
        t.achados += self.conferencia.narracao(v, self.dados) + self.conferencia.geral(v, v, exemplo)
        t.valores = {"paragrafos": v, "narracao": "\n".join(v)}

    def etapa_depoimento(self, t, vez, recusados):
        tipo, exemplo_da_mentira = self.mentira(self.caso.sorteio.mentira)
        c = self.pedir(t, "contradicao", formato.contradicao(self.d), vez, recusados, fatos=self.fatos(), tipo=tipo, exemploDaMentira=exemplo_da_mentira)
        exemplo = "\n".join(self.exemplo()["depoimento"])
        v = self.pedir(t, "depoimento", formato.carta("depoimento", c["trecho"]), vez, recusados, exemplo, fatos=self.fatos(), trechos="\n".join(c["trecho"]))["depoimento"]
        t.achados += self.conferencia.depoimento(v, c["trecho"], self.dados, self.contradiz(t)) + self.conferencia.geral([*v, c["mentira"][0]], v, exemplo + "\n" + exemplo_da_mentira)
        t.achados += self.conferencia.repetidas(v, self.dados["paragrafos"])
        t.valores = {"depoimento": v, "trechos": c["trecho"], "brecha": c["mentira"][0]}

    def etapa_oculta(self, t, vez, recusados):
        lado = self.caso.sorteio.lado
        textos = {k: "\n".join(v) if isinstance(v, list) else v for k, v in self.d["lados"][lado].items()}
        if lado == "Contra": textos["lado"] += f' ({self.mentira(self.caso.sorteio.mentiraOculta)[0].rstrip(".")})'
        o = self.pedir(t, "oculta", formato.oculta(self.d, lado), vez, recusados, textos["exemplo"], fatos=self.fatos(), lado=textos["lado"], campos=textos["campos"])
        quem = o["quem"][0].rstrip(" .")
        e = self.pedir(t, "entrada", formato.entrada(self.d), vez, recusados, quem=quem, palavra=cabeca(quem))
        entrada = self.sem_a_palavra(e["entrada"][0], cabeca(quem), self.d["pedidos"]["entrada"])
        v = self.pedir(t, "depoimentoOculto", formato.carta("texto", o["trecho"], 1, 1, 130, 2, False), vez, recusados, fatos=self.fatos(), lado=textos["lado"], quem=quem, palavra=cabeca(quem), trechos="\n".join(o["trecho"]))["texto"]
        nova = {"quem": quem, "entrada": entrada, "texto": v, "chave": o["chave"][0], "lado": lado}
        t.achados += self.conferencia.oculta(nova, o["trecho"], self.dados, self.contradiz(t))
        t.achados += self.conferencia.geral([quem, nova["entrada"], nova["chave"], *v], [nova["entrada"], *v], textos["exemplo"])
        t.achados += self.conferencia.repetidas([nova["entrada"], *v], [*self.dados["paragrafos"], *self.dados["depoimento"]])
        t.valores = {"oculta": nova, "trechosDaOculta": o["trecho"]}

    def etapa_finais(self, t, vez, recusados):
        s, e, linhas = self.caso.sorteio, self.exemplo(), formato.finais(self.d)
        # Dois interesses deste juiz em outros casos, sem os do sorteio.
        outros = [n for n in self.base.casos if n not in (s.testemunha, s.objeto, s.cenario, s.exemplo)]
        ganchos = "\n".join("- " + self.base.casos[n]["ganchos"][s.juiz] for n in random.Random(s.semente).sample(outros, 2))
        exemplo = formato.escrever({"pergunta": e["perguntas"], "gancho": [e["ganchos"][s.juiz]], **{f: [e["desfechos"][f]] for f in FINAIS}}, linhas)
        v = self.pedir(t, "finais", linhas, vez, recusados, exemplo, ganchos=ganchos)
        desfechos, gancho = {f: v[f][0] for f in FINAIS}, v["gancho"][0]
        t.achados += self.conferencia.finais(v["pergunta"], gancho, desfechos, self.dados)
        t.achados += self.conferencia.geral([*v["pergunta"], gancho, *desfechos.values()], list(desfechos.values()), exemplo + "\n" + ganchos)
        t.valores = {"perguntas": v["pergunta"], "gancho": gancho, "desfechos": desfechos}

    @staticmethod
    def sem_a_palavra(texto, palavra, exemplo):
        """Tira da entrada a frase que diz quem é a testemunha, ou que veio do exemplo, se sobrar entrada. Mais barato do que pedir tudo de novo."""
        boas = [f for f in frases(texto) if not re.search(rf"\b{palavra}(?:e?s)?\b", simples(f))
                 and (simples(f) not in simples(exemplo) or "biombo" in simples(f) or "screen" in simples(f) or f == frases(texto)[0])]
        return " ".join(boas) if len(boas) >= 2 else texto

    def fatos(self):
        return "\n".join("- " + f for f in self.dados["fatos"])

    # --- o resultado ---
    def montar(self, s):
        """O mesmo formato de CasoInventado e TextosDoCaso. O que a partida não usa ("defesas" e "jornal") fica de fora."""
        d, o, ids = self.dados, self.dados["oculta"], self.base.ids
        return {
            "nome": d["titulo"], "testemunha": ids[s.testemunha], "objeto": ids[s.objeto], "cenario": ids[s.cenario],
            "textos": {
                "crime": d["crime"], "penaMinima": d["minima"], "penaMaxima": d["maxima"], "penaSuprema": s.suprema,
                "narracao": d["paragrafos"], "testemunha": d["testemunha"], "depoimento": d["depoimento"], "brecha": d["brecha"],
                "ocultas": [{"quem": o["quem"], "entrada": o["entrada"], "versoes": {o["lado"]: {"texto": o["texto"], "chave": o["chave"]}}}],
                "fatos": d["fatos"], "provas": d["provas"], "segredo": d["segredo"], "defesas": [],
                "perguntas": d["perguntas"], "ganchos": {s.juiz: d["gancho"]}, "desfechos": d["desfechos"], "jornal": None}}


def medir_segunda_leitura(criador):
    """Quantos pares conhecidos a IA que confere contradição acerta, e onde erra. Sem isto, a nota dela não quer dizer nada."""
    contradiz, erros, total = criador.contradiz(Tentativa()), [], 0
    for par in criador.base.pares:
        for outra, esperado in ((par["b"], True), (par["c"], False)):
            total, criador.inicio = total + 1, criador.relogio()  # o limite de tempo é do caso, não desta medida
            if contradiz(par["a"], outra) != esperado: erros.append(f'"{par["a"]}" / "{outra}": {"não viu a contradição" if esperado else "viu contradição onde não há"}')
    return total - len(erros), total, erros
