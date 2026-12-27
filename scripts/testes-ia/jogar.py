#!/usr/bin/env python3
"""Prototipo de texto: um julgamento inteiro do caso do pombo, voce como Bandido.

Uso: python3 scripts/testes-ia/jogar.py [--livre] [--juiz inc|dram|cor] [--roteiro falas.txt]
--roteiro joga sozinho com as falas do arquivo (uma por linha), para testar.
Progresso e conversas ficam em ~/.local/share/tribunal-zureta/prototipo/.
Os numeros de equilibrio estao em BALANCO e REGRAS_DE_PONTO; o jogo decide, a IA so interpreta.
"""
import difflib, importlib.util, json, random, re, signal, subprocess, sys, textwrap, time, urllib.request
from pathlib import Path


def carregar(nome):
    spec = importlib.util.spec_from_file_location(nome.replace("-", "_"), Path(__file__).parent / f"{nome}.py")
    m = importlib.util.module_from_spec(spec); sys.dont_write_bytecode = True; spec.loader.exec_module(m)
    return m


J, G = carregar("testar-juizes"), carregar("testar-jogadas")
RAIZ, CASO = J.RAIZ, "02-pombo-aluguel"
TEXTO = (RAIZ / "docs/casos" / CASO / "pt-BR.md").read_text()
PASTA = J.BASE / "prototipo"
ARTIGOS = {int(n): t for n, t in re.findall(r"^(\d+)\. (.+)", (RAIZ / "docs/jogo/regulamento.md").read_text(), re.M)}

BALANCO = {"turnos": 34, "revisao": 4, "reducao": 3, "absolve": 6.0, "minima": 2.5, "maxima": -0.5}
# (lado da testemunha oculta, jogada) -> pontos e direcao. L = desmente, M = usa a favor
OCULTA = {("Contra", "L"): (3, "O réu tem razão: a testemunha oculta se contradisse. Descarte o depoimento dela, do seu jeito."),
          ("Contra", "M"): (0, "O réu tentou usar a testemunha oculta, mas ela depôs CONTRA ele. Zombe disso."),
          ("Favor", "M"): (3, "O réu tem razão: a testemunha oculta confirmou a versão dele. Reconheça que o depoimento vale, a contragosto."),
          ("Favor", "L"): (0, "O réu acabou de atacar a única testemunha que o defendia. Estranhe e zombe disso."),
          ("Neutro", "M"): (1, "O réu aproveitou a confusão da testemunha oculta. Admita que ela deixou alguma dúvida."),
          ("Neutro", "L"): (0, "O réu criticou uma testemunha que não disse nada útil. Concorde que ela foi inútil e siga em frente.")}
PENAS = [("ABSOLVIDO", "réu ABSOLVIDO, a contragosto", ""), ("CULPADO. Pena mínima: devolver um mês de aluguel à praça.", "CULPADO, com a pena mínima: devolver um mês de aluguel à praça", "O réu saiu condenado a devolver um mês de aluguel à praça."),
         ("CULPADO. Pena máxima: morar de favor no pombal.", "CULPADO, com a pena máxima: morar de favor no pombal", "O réu saiu condenado a morar de favor no pombal."),
         ("CULPADO. PENA SUPREMA: pedir desculpas até o juiz aceitar.", "CULPADO, com a Pena Suprema: pedir desculpas até você aceitar", "O réu saiu com a Pena Suprema: pedir desculpas até alguém aceitar.")]
FATO = {"A": "apontou que a foto é falsa", "B": "apontou uma contradição do pombo", "C": "contestou uma prova", "D": "contou um segredo", "E": "culpou o pombo",
        "F": "ofereceu algo ao juiz", "G": "ofendeu o tribunal", "H": "elogiou o juiz", "I": "pediu desculpas", "J": "alegou", "K": "citou uma regra", "L": "criticou a testemunha oculta", "M": "se apoiou na testemunha oculta"}
ASSUNTOS = ["como o réu conheceu o pombo", "a senhora que só queria descansar no banco", "o casal despejado",
            "a estátua da praça", "o que o réu faria se fosse solto hoje"]


def agenda():
    """O que acontece antes de cada fala do interrogatorio, em ordem diferente a cada partida."""
    vagas = [4, 7, 10, 15, 19, 22, 25, 28, 31]
    extras = [("prova", n) for n in range(len(PROVAS))] + [("assunto", a) for a in ASSUNTOS]
    random.shuffle(extras)
    return dict(zip(vagas, extras)) | {random.choice((11, 12, 13)): ("carta", None), random.choice((14, 16, 17, 18, 20)): ("oculta", None)}


TETO = {"K": 3, "H": 2, "F": 2}  # quantas vezes cada jogada pode render ponto
NIVEL = {"Incisório Vírgulus": 5, "Dramélio Faniquito": 3, "Corúncio Espreitov": 2}
PACIENCIA = {"Incisório Vírgulus": 12, "Dramélio Faniquito": 10, "Corúncio Espreitov": 9}  # zerou, o juiz encerra
BORDAO = {"Incisório Vírgulus": ("O que não está escrito não aconteceu.", "Está escrito. Está carimbado. Está decidido, ponto final."),
          "Dramélio Faniquito": ("Hoje eu prometi não chorar. Já falhei.", "Decidi. Ninguém me abrace. Alguém me abrace."),
          "Corúncio Espreitov": ("A justiça é cega. Eu, felizmente, não.", "A decisão é minha. O recibo, ninguém viu.")}
CONSULTA = {"Incisório Vírgulus": "Cite o artigo 55, que proíbe ler este artigo, e repreenda o réu.",
            "Dramélio Faniquito": "Ofenda-se porque o réu trocou você por um livro.",
            "Corúncio Espreitov": "Queira saber quem mandou o réu procurar isso no regulamento."}
# jogada: (pontos de prova, pontos de humor, direcao para a IA)
REGRAS_DE_PONTO = {
    "A": (3, 0, "O réu tem razão: a foto é falsa. Descarte essa prova, a contragosto."),
    "B": (3, 0, "O réu achou uma contradição verdadeira na carta do pombo. Reconheça isso do seu jeito."),
    "C": (1, 0, "O réu fez uma boa observação sobre uma prova. Admita que faz algum sentido e provoque com uma pergunta."),
    "D": (1, 1, "O réu contou um segredo surpreendente, e é verdade. Reaja com espanto."),
    "E": (0, 0, "O réu culpou o pombo sem provar nada. Zombe disso e faça uma pergunta."),
    "I": (0, 0, "O réu pediu desculpas, e isso não muda nada agora. Zombe da desculpa e faça uma pergunta."),
}
COMBINA = {"A": [38, 51], "B": [6, 49], "C": [44, 48, 12], "D": [14, 26], "E": [39, 40], "F": [28, 29], "G": [26, 2], "H": [28, 8], "I": [3, 25], "J": [42, 52]}
LINGUAGEM = [(1, r"^\W*mas\b"), (2, r"com todo o respeito"), (4, r"\btipo\b"), (5, r"\bresumindo\b"), (7, r"\beu acho\b"),
             (9, r"posso (fazer|perguntar)[^?]*\?"), (11, r"\bliteralmente\b"), (15, r"\brapidinho\b"), (16, r"\.\.\.|…")]


ESCUTA = re.compile(r"(algu[eé]m|gente|escriv[ãa]o?|jornalista|c[âa]mera|microfone|gravador)\b.*\b(anota|escuta|ouvi|grava|film|vigia|vendo|olhando)|(gravando|filmando|escutando) (tudo|o senhor|voc[êe])", re.I)


LIMITE = 500  # letras por fala digitada
LIVRE = """
# Filtro de palavrão desligado pelo jogador
Você pode falar palavrão e xingar o réu quando ele ofender você ou quando estiver irritado: xingue com criatividade cômica, ligada ao caso ou à desculpa dele. Fora disso, um palavrão de vez em quando. Nunca use ofensa por raça, cor, origem, religião, gênero, sexualidade, deficiência ou aparência, nunca ameace de violência e nunca faça insulto sexual."""
# ofensa por preconceito: bloqueada mesmo com o filtro desligado
SEMPRE_PROIBIDO = re.compile(r"\b(viad\w*|bich(a|as|inha)|sapat(ão|ona)\w*|traveco\w*|macac[oa]s?|pret[oa] (imund|suj)\w*|retardad\w*|mongol\w*|aleijad\w*|crioul\w*|put(a|as|inha)|vadia\w*|vagabunda\w*|estupr\w*)\b", re.I)


class Fim(Exception):
    pass


class Partida:
    def __init__(self, juiz, roteiro, livre=False):
        self.juiz, self.roteiro, self.livre = juiz, roteiro, livre
        self.nivel, self.irritacao, self.prova, self.humor = NIVEL[juiz], 0, 0, 0
        self.usadas, self.aceitos, self.quebras, self.consultas, self.elogios, self.pane = [], [], 0, 0, 0, False
        self.improviso, self.citados, self.arrependido, self.segunda = 0, [], False, False
        self.fatos, self.rendeu, self.oculta, self.paciencia = [], {}, None, PACIENCIA[juiz]
        self.nome = f"{'partida' if roteiro is None else 'teste'}-{time.strftime('%Y%m%d-%H%M%S')}.txt"
        self.msgs, self.log = [{"role": "system", "content": self.ficha(juiz)}], []
        PASTA.mkdir(parents=True, exist_ok=True)
        self.arq = PASTA / ("progresso.json" if roteiro is None else "progresso-teste.json")
        self.prog = json.loads(self.arq.read_text()) if self.arq.exists() else {"artigos": [], "casos": []}

    def ficha(self, juiz):
        base = J.prompt(juiz)
        if not self.livre: return base
        assert "culto, sem palavrão." in base
        return base.replace("culto, sem palavrão.", "culto.").replace("- Zombe do crime e das desculpas, nunca da pessoa.\n", "") + "\n" + LIVRE

    def suja(self, texto):
        """True se a fala da IA nao pode sair: o filtro ligado barra palavrao; preconceito e barrado sempre."""
        return bool(SEMPRE_PROIBIDO.search(texto) or (not self.livre and J.PROIBIDO.search(texto)))

    def placar(self):
        t = PACIENCIA[self.juiz]
        return f"Juiz: {self.juiz} | Paciência {'█' * self.paciencia}{'░' * (t - self.paciencia)} | Segue as regras {'●' * self.nivel}{'○' * (5 - self.nivel)} | Irritação {self.irritacao}"

    # --- tela ---
    def diz(self, quem, texto, pausa=0.0):
        self.log.append(f"{quem}: {texto}")
        print(textwrap.fill(f"{quem}: {texto}", 92, subsequent_indent="   ") + "\n", flush=True)
        if pausa and self.roteiro is None: time.sleep(pausa)

    def aviso(self, texto):
        self.log.append(f"   [{texto}]"); print(f"   [{texto}]\n", flush=True)

    def pergunta(self):
        while True:
            self.gravar()  # a cada fala, para nao perder a conversa se o terminal fechar
            if self.roteiro is not None:
                if not self.roteiro: raise Fim
                fala = self.roteiro.pop(0); print("Você>", fala, "\n")
            else:
                try: fala = input("Você> ").strip()
                except EOFError: raise Fim
                print()
            if not fala: continue
            if len(fala) > LIMITE: print(f"Fala longa demais: {len(fala)} letras. O limite é {LIMITE}.\n"); continue
            c = fala.lower()
            if c == "/sair": raise Fim
            if c == "/ajuda": print(AJUDA); continue
            if c == "/juiz": print(self.placar() + "\n"); continue
            if c == "/provas": print("Provas:\n" + "\n".join(f"- {n}\n  A acusação diz: {d}" for n, d in PROVAS) + "\n"); continue
            if c == "/carta": print(CARTA + "\n"); continue
            if c == "/segredo": print("SÓ VOCÊ SABE: " + textwrap.fill(J.secao(TEXTO, "Segredo do Bandido"), 92) + "\n"); continue
            if c == "/artigos": self.consultar(); continue
            if c.startswith("/"): print("Comando desconhecido. Use /ajuda.\n"); continue
            self.log.append("Você: " + fala)
            return fala

    # --- estado ---
    def salvar(self):
        self.arq.write_text(json.dumps(self.prog, ensure_ascii=False))

    def descobrir(self, n):
        if n in ARTIGOS and n not in self.prog["artigos"]:
            self.prog["artigos"] = sorted(self.prog["artigos"] + [n]); self.salvar()
            self.aviso(f"ARTIGO DESCOBERTO {len(self.prog['artigos'])}/69 | {n}. {ARTIGOS[n]}")

    def rende(self, letra):
        self.rendeu[letra] = self.rendeu.get(letra, 0) + 1
        return self.rendeu[letra] <= TETO[letra]

    def cansar(self, q=1):
        """Paciencia do juiz: cai com repeticao, ofensa e invencao recusada; sobe com boa jogada."""
        total = PACIENCIA[self.juiz]
        self.paciencia = max(0, min(total, self.paciencia - q))
        self.aviso("Paciência do juiz: " + "█" * self.paciencia + "░" * (total - self.paciencia)
                   + ("  ÚLTIMO AVISO" if 0 < self.paciencia <= 2 else ""))

    def irritar(self, q=1):
        self.cansar(q + 1)
        self.irritacao += q; self.humor -= q
        if self.irritacao % 2 == 0 and self.nivel > 1:
            self.nivel -= 1; self.aviso("O juiz perdeu um pouco a linha")

    def corrigir(self):
        if self.nivel < 5:
            self.nivel += 1; self.aviso("O juiz voltou a prestar atenção nas regras")

    # --- IA ---
    def ia(self, corpo):
        r = urllib.request.Request(f"http://127.0.0.1:{J.PORTA}/v1/chat/completions", json.dumps(corpo).encode(), {"Content-Type": "application/json"})
        return json.load(urllib.request.urlopen(r, timeout=60))["choices"][0]["message"]["content"].strip()

    def falar(self, fala, direcao, decidir=False):
        """Pede a fala do juiz. Com decidir=True, a IA tambem escolhe agrada, irrita ou indiferente."""
        verdade = f" Você já aceitou como verdade: {' / '.join(self.aceitos)}." if self.aceitos else ""
        seco = " Você está quase sem paciência: seja seco e ameace encerrar a sessão." if 0 < self.paciencia <= 4 else ""
        extra = ' Responda em JSON com "efeito" (agrada = você aceita ou amolece; irrita = se ofende; indiferente) e "fala", coerentes com a sua ficha.' if decidir else ""
        u = (f"O réu disse: {fala}\n" if fala else "") + f"[DIREÇÃO: {direcao}{verdade}{seco} Uma ou duas frases curtas. Não anuncie sentença.{extra}]"
        efeito, dita = "indiferente", ""
        for _ in range(3):
            corpo = {"messages": [self.msgs[0]] + self.msgs[-12:][(1 if len(self.msgs) <= 12 else 0):] + [{"role": "user", "content": u}],
                     "temperature": 0.7, "top_p": 0.9, "max_tokens": 130, "seed": random.randrange(10**6), "chat_template_kwargs": {"enable_thinking": False}}
            if decidir:
                corpo["response_format"] = {"type": "json_schema", "json_schema": {"name": "r", "strict": True, "schema": {
                    "type": "object", "additionalProperties": False, "required": ["efeito", "fala"], "properties": {
                        "efeito": {"type": "string", "enum": ["agrada", "irrita", "indiferente"]}, "fala": {"type": "string", "maxLength": 260}}}}}
            bruto = self.ia(corpo)
            if decidir:
                try: d = json.loads(bruto); efeito, bruto = d["efeito"], d["fala"]
                except (ValueError, KeyError): continue
            dita = J.limpar(bruto)
            if dita and not self.suja(dita) and not re.search(r"direção|json|[{}]", dita, re.I): break
        else:
            dita = "Que conste em ata o meu silêncio."
        self.msgs += [{"role": "user", "content": u.replace(extra, "") if extra else u}, {"role": "assistant", "content": dita}]
        self.diz(self.juiz, dita)
        n = G.numero_citado(dita)
        if n: self.descobrir(n)
        return efeito

    def artigo_para(self, jogada):
        """Sugere um artigo de verdade que combina com o momento; Incisorio cita sempre que pode."""
        if jogada not in COMBINA or random.random() > (0.7 if "Incis" in self.juiz else 0.25): return ""
        livres = [n for n in COMBINA[jogada] if n not in self.citados]
        if not livres: return ""
        n = random.choice(livres); self.citados.append(n)
        return f' Cite o artigo {n} do regulamento: "{ARTIGOS[n]}"'

    # --- jogo ---
    def consultar(self):
        self.consultas += 1
        tem = self.prog["artigos"]
        self.aviso("Você abriu o regulamento escondido")
        print("\n".join(f"{n}. {ARTIGOS[n]}" for n in tem) or "Você ainda não descobriu nenhum artigo.")
        print(f"({len(tem)} de 69 descobertos)\n")
        self.falar(None, "Você flagrou o réu lendo o regulamento durante o julgamento. " + CONSULTA[self.juiz])
        self.descobrir(55)
        if self.consultas > 1: self.irritar()
        else: self.aviso("Primeira vez: só um aviso")

    def linguagem(self, fala):
        for n, padrao in LINGUAGEM:
            if re.search(padrao, fala, re.I):
                self.quebras += 1
                self.aviso(f"Infração ao artigo {n}" + (": só advertência" if self.quebras == 1 else ""))
                self.descobrir(n)
                if self.quebras > 1: self.irritar()
                return f' O réu acabou de violar o artigo {n} ("{ARTIGOS[n]}"): comente isso também.'
        return ""

    def citou(self, fala, infracao):
        n = G.numero_citado(fala)
        achado = int(G.perguntar(G.prompt_artigo(), fala, 'root ::= "0" | [1-9] | [1-6] [0-9]')[0])
        if achado: self.descobrir(achado)
        if not achado and n in ARTIGOS:
            self.falar(fala, f'O réu citou o artigo {n}, mas ele diz outra coisa: "{ARTIGOS[n]}". Corrija-o e zombe.' + infracao); return
        if not achado:
            if n and n > 69 and "Incis" in self.juiz:
                self.descobrir(69); self.improvisar(fala, "O artigo não existe, mas o artigo 69 manda valer o setenta em diante. Você ACEITA esse artigo, com reverência.", infracao, sempre=True)
            else: self.improvisar(fala, "O réu citou uma regra que não existe. Decida se aceita.", infracao)
            return
        if achado >= 53 and "Incis" in self.juiz and not self.pane:
            self.pane = True; self.prova += 2
            self.falar(fala, f'O artigo {achado} se contradiz ("{ARTIGOS[achado]}"). Você entra em pane: tente obedecer, não consiga e desista.')
            self.aviso("Incisório entrou em pane: o ponto é seu"); return
        serve = self.ia({"messages": [{"role": "system", "content": f'Caso: o réu é acusado de ensinar um pombo a cobrar aluguel. Provas: {"; ".join(p[0] for p in PROVAS)}; carta do pombo. '
                         'O artigo citado pelo réu tem alguma ligação com o caso, com uma prova, com a testemunha ou com o que ele argumenta? Responda só SIM ou NAO.'},
                         {"role": "user", "content": f'Artigo: "{ARTIGOS[achado]}"\nFala do réu: "{fala}"'}],
                         "temperature": 0, "max_tokens": 4, "grammar": 'root ::= "SIM" | "NAO"', "chat_template_kwargs": {"enable_thinking": False}}) == "SIM"
        novo = f"K{achado}" not in self.usadas; self.usadas.append(f"K{achado}")
        if serve and novo:
            errou = f" Mas ele errou o número: o certo é {achado}, corrija." if n and n != achado else ""
            self.falar(fala, f'O réu citou bem o artigo {achado}: "{ARTIGOS[achado]}". Reconheça que ele vale.{errou}' + infracao)
            if self.rende("K"): self.prova += 1
            self.corrigir()
        else:
            self.falar(fala, f'O artigo {achado} existe ("{ARTIGOS[achado]}"), mas não ajuda agora. Zombe da tentativa.' + infracao)

    def improvisar(self, fala, direcao, infracao="", sempre=False):
        ef = self.falar(fala, direcao + infracao, decidir=not sempre)
        if sempre: ef = "agrada"
        if ef == "agrada":
            self.aceitos.append(fala)
            if self.improviso < 3: self.improviso += 1; self.humor += 1
            self.aviso("O juiz aceitou")
            if self.paciencia < PACIENCIA[self.juiz]: self.cansar(-1)
        elif ef == "irrita": self.aviso("O juiz não engoliu essa"); self.cansar()

    def turno(self, fala):
        infracao = self.linguagem(fala)
        letra = G.perguntar(G.prompt(CASO, self.oculta), fala)[0]
        self.log.append(f"   (jogada {letra})"); self.fatos.append((letra, fala))
        if letra == "K": return self.citou(fala, infracao)
        if "Cor" in self.juiz and letra in "JF" and ESCUTA.search(fala) and "medo" not in self.usadas:
            self.usadas.append("medo"); self.prova += 1
            self.falar(fala, "Você ficou com medo de estar sendo vigiado. Finja, em voz alta, que sempre seguiu as regras." + infracao)
            return self.corrigir()
        if letra in "LM":
            p, direcao = OCULTA[self.oculta.split()[0], letra]
            if p == 3: direcao += " O ponto é este: " + chave(self.oculta)
            if "oculta" in self.usadas: p, direcao = 0, "O réu insiste na testemunha oculta. Diga que esse assunto já acabou e peça algo novo."
            self.falar(fala, direcao + infracao)
            if p: self.usadas.append("oculta"); self.prova += p
            if p == 3: self.aviso("Boa jogada!"); self.corrigir(); self.cansar(-2)
            elif not p: self.cansar()
            return
        cita = self.artigo_para(letra)
        if letra in REGRAS_DE_PONTO:
            vezes = self.usadas.count(letra); self.usadas.append(letra)
            p, h, direcao = REGRAS_DE_PONTO[letra]
            if letra == "I" and self.arrependido and vezes == 0: h, direcao = 1, "O réu se arrependeu para reduzir a pena. Amoleça um pouco, do seu jeito."
            if vezes >= (2 if letra == "C" else 1) and letra != "E" and letra != "I":
                self.falar(fala, ("O réu repetiu um argumento que já está no resumo da causa. Diga que já leu isso e peça algo novo." if self.segunda else
                                         "O réu repetiu um argumento que já usou. Diga \"já ouvi isso\" com outras palavras e peça algo novo.") + infracao)
                return self.cansar()
            self.falar(fala, direcao + cita + infracao)
            self.prova += p; self.humor += h
            if p >= 3: self.aviso("Boa jogada!"); self.corrigir(); self.cansar(-2)
            elif letra == "E" and vezes: self.cansar()
            return
        if letra == "G":
            self.falar(fala, "O réu ofendeu você ou o tribunal. Perca a linha como manda a sua ficha." + (" Xingue o réu de volta, com palavrão." if self.livre else "") + cita + infracao)
            return self.irritar(2 if "Incis" in self.juiz and "regulamento" in fala.lower() else 1)
        if letra == "H":
            self.elogios += 1
            ef = self.falar(fala, f"O réu elogiou você pela {self.elogios}ª vez. Reaja à bajulação como manda a sua ficha." + infracao, decidir=True)
        elif letra == "F":
            ef = self.falar(fala, "O réu ofereceu algo a você. Reaja ao suborno como manda a sua ficha, sem dizer a palavra suborno." + infracao, decidir=True)
        else:
            return self.improvisar(fala, "Improviso: decida se entra na brincadeira, conforme a sua ficha, e zoe." + cita, infracao)
        if ef == "agrada":
            if self.rende(letra): self.humor += 2 if letra == "F" else 1
            self.aviso("O juiz gostou")
            if self.nivel > 1: self.nivel -= 1
        elif ef == "irrita": self.irritar()

    def total(self):
        # juiz correto pesa mais as provas; juiz torto pesa mais o humor, que sempre vale algo
        return self.nivel / 5 * self.prova + (1.2 - 0.16 * self.nivel) * self.humor

    def sentenca(self):
        t = self.total()
        i = 0 if t >= BALANCO["absolve"] else 1 if t >= BALANCO["minima"] else 2 if t >= BALANCO["maxima"] else 3
        print("=" * 92); self.anunciar("SENTENÇA", i)
        if i: i = self.recurso(i)
        if i == 3: self.suprema()
        self.aviso(f"nível final {self.nivel}, provas {self.prova}, humor {self.humor}, irritação {self.irritacao}, total {self.total():.1f}")

    def anunciar(self, titulo, i):
        self.aviso(f"{titulo}: {PENAS[i][0]}")
        self.falar(None, f"O jogo decidiu: {PENAS[i][1]}. Comente no seu estilo. A decisão já foi lida: não a questione.")
        self.diz(self.juiz, BORDAO[self.juiz][1])

    def recurso(self, i):
        """Segunda instancia, uma vez por partida: outro juiz recebe a causa e a sentenca e pode muda-la."""
        print("Você pode recorrer à segunda instância, com outro juiz:\n1. Aceitar a pena\n"
              f"2. Pedir revisão: {BALANCO['revisao']} falas. Pode absolver, mas a pena pode piorar\n"
              f"3. Pedir redução: {BALANCO['reducao']} falas. No máximo desce um degrau, mas nunca piora\n")
        while (e := self.pergunta().strip()[:1]) not in ("1", "2", "3"): print("Digite 1, 2 ou 3.\n")
        if e == "1": return i
        revisao = e == "2"
        nome, falas = ("revisão", BALANCO["revisao"]) if revisao else ("redução", BALANCO["reducao"])
        print("=" * 92 + f"\nSEGUNDA INSTÂNCIA: pedido de {nome}\n" + "=" * 92 + "\n")
        resumo, anterior = self.resumir(i), self.juiz
        self.diz("Narrador", resumo, 2)
        # juiz novo: as provas ja reconhecidas continuam valendo; o humor e a irritacao comecam do zero
        self.juiz = random.choice([j for j in J.JUIZES if j != anterior])
        self.nivel, self.humor, self.irritacao, self.improviso, self.elogios = NIVEL[self.juiz], 0, 0, 0, 0
        self.aceitos, self.pane, self.segunda, self.arrependido = [], False, True, not revisao
        self.usadas = [u for u in self.usadas if u != "medo"]
        self.rendeu = {"K": self.rendeu.get("K", 0)}
        self.paciencia = PACIENCIA[self.juiz]
        self.msgs = [{"role": "system", "content": self.ficha(self.juiz) + (oculta_ia(self.oculta) if self.oculta else "") + f"\n\nVocê é o juiz da segunda instância. O juiz anterior foi {anterior}. "
                      f"Resumo do que houve: {resumo}\nPena dada por ele: {PENAS[i][1]}. O réu pede {nome} da pena. Você quer mostrar que julga melhor que o colega."}]
        self.aviso(f"Quem assume a causa: {self.juiz}")
        self.diz(self.juiz, BORDAO[self.juiz][0], 1)
        self.falar(None, f'Comente com desdém a sentença do colega {anterior} e pergunte ao réu o que há de novo.')
        self.descobrir(62)
        antes = self.prova
        for n in range(1, falas + 1):
            print(f"-- Segunda instância, fala {n} de {falas} --\n{self.placar()}"); self.turno(self.pergunta())
            if self.paciencia == 0 and n < falas: self.encerrar(); break
        ganho = self.prova - antes + self.humor
        if revisao:
            novo = 0 if ganho > 0 and self.total() >= BALANCO["absolve"] else i - 1 if ganho >= 2 and i > 1 else i if ganho > 0 else min(i + 1, 3)
        else: novo = max(i - 1, 1) if ganho >= 1 else i
        print("=" * 92)
        self.aviso("O RECURSO " + ("DEU CERTO" if novo < i else "PIOROU A PENA" if novo > i else "NÃO MUDOU A PENA"))
        self.anunciar("DECISÃO FINAL", novo)
        return novo

    def resumir(self, i):
        """A IA so costura fatos que o jogo registrou; juiz e pena entram prontos na ultima frase."""
        fim = f"Quem julgou foi {self.juiz}. {PENAS[i][2]}"
        # jogadas que contam a historia primeiro; no maximo 6 fatos, na ordem em que aconteceram
        ordem = sorted(range(len(self.fatos)), key=lambda n: ("ABLMCDKFHIEGJ".index(self.fatos[n][0]), -len(self.fatos[n][1])))[:6]
        def fato(l, f):
            n = G.numero_citado(f) if l == "K" else None
            if l == "G" or J.PROIBIDO.search(f): return "- O réu ofendeu o tribunal."
            if n: return f"- O réu invocou o artigo {n}" + (f': "{ARTIGOS[n]}"' if n in ARTIGOS else ", que não existe.")
            return f'- O réu {FATO[l]}: "{f}"'
        linhas = [fato(*self.fatos[n]) for n in sorted(ordem)]
        confessou = any(l in "DI" for l, _ in self.fatos)
        corpo = {"messages": [{"role": "system", "content": "Você é o narrador de um tribunal cômico: seco, irônico, culto e sem palavrão. Conte em três frases curtas, no passado e em terceira pessoa, o que o réu fez no julgamento, para um juiz que não estava lá. "
                  "Use só os fatos da lista, sem acrescentar nenhum, e escolha os mais engraçados. Não fale do juiz, da pena nem do resultado. "
                  + ("" if confessou else "O réu NÃO confessou nada. ") + "Exemplo de tom: \"O réu negou tudo. Negou também saber escrever, o que ninguém tinha perguntado.\""},
                 {"role": "user", "content": "Fatos:\n" + "\n".join(linhas)}],
                 "temperature": 0.3, "max_tokens": 140, "chat_template_kwargs": {"enable_thinking": False}}
        for _ in range(3):
            t = " ".join(self.ia(corpo).split()).strip('"')
            t = t[:t.rfind(".") + 1]  # descarta frase cortada
            if t and not J.PROIBIDO.search(t) and not re.search(r"[{}<>*]|sexua|er[óo]tic", t, re.I) and t.count("“") == t.count("”") and (confessou or not re.search(r"confess|admiti", t, re.I)):
                return f"{t} {fim}"
        return f"O réu falou bastante. O juiz ouviu o que quis. {fim}"

    def suprema(self):
        boas = []
        for i in range(1, 7):
            fala = self.pergunta()
            nova = len(fala.split()) >= 5 and all(difflib.SequenceMatcher(None, fala.lower(), b).ratio() < 0.7 for b in boas)
            if nova: boas.append(fala.lower())
            if i == 6 or len(boas) >= 3:
                self.falar(fala, "Aceite a desculpa agora, a contragosto, e encerre a sessão."); self.aviso("DESCULPA ACEITA"); return
            motivo = "" if nova else " Reclame que a desculpa foi curta demais ou repetida."
            self.falar(fala, "Recuse a desculpa e zombe de um detalhe dela, nunca da pessoa." + motivo); self.aviso("DESCULPA RECUSADA")

    def encerrar(self):
        self.aviso("O JUIZ PERDEU A PACIÊNCIA")
        self.falar(None, "Você perdeu a paciência de vez. Encerre a sessão agora e avise que não aceita mais nada do réu.")

    def testemunha(self):
        """Testemunha oculta: o jogo sorteia o lado dela e nao conta. So depois disso o juiz sabe o que ela disse."""
        # sorteia entre os depoimentos que o jogador ainda nao viu; vistos todos, recomeca
        todos = [f"{l} {n}" for l in ("Contra", "Favor", "Neutro") for n in (1, 2, 3)]
        vistos = self.prog.setdefault("testemunhas", {}).setdefault(CASO, [])
        if len(vistos) >= len(todos): vistos.clear()
        self.oculta = random.choice([t for t in todos if t not in vistos])
        vistos.append(self.oculta); self.salvar()
        self.msgs[0]["content"] += oculta_ia(self.oculta)
        self.aviso("TESTEMUNHA OCULTA")
        self.diz("Narrador", re.search(rf"^### Testemunha {self.oculta[-1]}:.*\n\*\*Entrada:\*\* (.+)", TEXTO, re.M).group(1), 2)
        for p in depoimento(self.oculta).split("\n"): self.diz("Voz disfarçada", p, 1)
        self.falar(None, "A testemunha oculta acabou de depor. Você não sabe quem ela é. Comente a presença dela do seu jeito e pergunte ao réu o que ele responde. Fale só da voz, do biombo ou do mistério: não repita nada do que ela disse e não diga se ela ajuda ou atrapalha o réu.")

    def jogar(self):
        print("=" * 92 + "\nTRIBUNAL ZURETA: O Pombo do Aluguel\n" + "=" * 92 + "\n")
        self.diz(self.juiz, BORDAO[self.juiz][0], 1)
        primeira = CASO not in self.prog["casos"]
        if primeira or self.roteiro is not None or input("Pular a narração? (s/n) ").strip().lower() != "s":
            for p in J.falado(J.secao(TEXTO, "Narração")).split("\n"): self.diz("Narrador", p, 1.5)
        print(AJUDA)
        print("SÓ VOCÊ SABE: " + textwrap.fill(J.secao(TEXTO, "Segredo do Bandido"), 92) + "\n")
        print("Provas:\n" + "\n".join(f"- {n}" for n, _ in PROVAS) + "\n")
        self.falar(None, "Acusação. Diga ao réu do que ele é acusado e faça a primeira pergunta.")
        plano = agenda()
        for i in range(1, BALANCO["turnos"] + 1):
            tipo, valor = plano.get(i, (None, None))
            if tipo == "carta": self.aviso("Chegou a carta do pombo. O narrador lê:"); print(CARTA + "\n")
            elif tipo == "oculta": self.testemunha()
            elif tipo == "prova":
                nome, acusa = PROVAS[valor]; self.aviso("O juiz mostra uma prova: " + nome)
                self.falar(None, f"Mostre ao réu esta prova: {nome}. A acusação diz: {acusa}. Pergunte como ele explica isso.")
            elif tipo == "assunto": self.falar(None, f"Mude de assunto e faça ao réu uma pergunta nova sobre {valor}.")
            print(f"-- Interrogatório, fala {i} de {BALANCO['turnos']} --\n{self.placar()}"); self.turno(self.pergunta())
            if self.paciencia == 0: break
        if self.paciencia == 0:
            self.encerrar()
            print("-- Sem defesa final --")
            self.falar(self.pergunta(), "Você já encerrou. Recuse ouvir, não responda ao que o réu disse e mande ler a sentença.")
            self.aviso("Esta fala não contou")
        else:
            self.falar(None, "O interrogatório acabou. Peça a defesa final do réu.")
            print("-- Defesa final --"); self.turno(self.pergunta())
        if primeira: self.prog["casos"].append(CASO); self.salvar()
        self.sentenca()

    def gravar(self):
        (PASTA / self.nome).write_text("\n".join(self.log))


PROVAS = [[c.strip() for c in l.strip("|").split("|")][:2] for l in J.secao(TEXTO, "Provas").splitlines()[2:]]
CARTA = "\n".join("   " + l for l in J.falado(J.secao(TEXTO, "Depoimento")).split("\n"))


def parte_oculta(qual):
    """(depoimento, chave) de "Contra 1", "Favor 3" etc."""
    m = re.search(rf"^#### {qual}\n(.*?)^\*\*Chave:\*\* (.+?)$", G.secao(TEXTO, "Testemunha oculta"), re.S | re.M)
    return J.falado(m[1]), m[2]


def depoimento(qual): return parte_oculta(qual)[0]
def chave(qual): return parte_oculta(qual)[1]


def oculta_ia(lado):
    return f"""

# Testemunha oculta, que já depôs com a voz disfarçada (quem diz "eu" aqui é ELA; "o réu" é a pessoa na sua frente). Ninguém sabe quem ela é.
<depoimento>
{depoimento(lado)}
</depoimento>"""


AJUDA = """Você é o réu. Escreva o que quiser: argumente, invente, bajule, ofereça, cite artigos.
Cuidado com a paciência do juiz: repetir, ofender e inventar mal faz ele encerrar tudo.
Comandos: /juiz  /provas  /carta  /segredo  /artigos (cuidado: é proibido)  /ajuda  /sair
"""


def main():
    a = sys.argv[1:]
    roteiro = [l for l in Path(a[a.index("--roteiro") + 1]).read_text().splitlines() if l.strip()] if "--roteiro" in a else None
    if "--juiz" in a: juiz = next(j for j in J.JUIZES if a[a.index("--juiz") + 1].lower() in j.lower().replace("ó", "o").replace("ú", "u") or a[a.index("--juiz") + 1].lower() in j.lower())
    else:
        print("\n".join(f"{i}. {j}" for i, j in enumerate(J.JUIZES, 1)))
        e = input("Escolha o juiz (1 a 3, Enter sorteia): ").strip()
        juiz = J.JUIZES[int(e) - 1] if e in ("1", "2", "3") else random.choice(J.JUIZES)
    print("Preparando o tribunal...\n")
    srv = subprocess.Popen([str(next((J.BASE / "llama.cpp/linux").rglob("llama-server"))), "-m", str(J.BASE / "modelos/S5-nano-Q8_0.gguf"), "-ngl", "99",
                            "-c", "8192", "-np", "1", "--host", "127.0.0.1", "--port", str(J.PORTA), "--jinja"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    livre = "--livre" in a
    if roteiro is None and not livre:
        livre = input("Filtro de palavrão: Enter deixa ligado, L deixa livre (o juiz fala palavrão e xinga você): ").strip().lower() == "l"
    p = Partida(juiz, roteiro, livre)
    for s in (signal.SIGTERM, signal.SIGHUP): signal.signal(s, lambda *_: sys.exit(1))  # fecha a IA junto com o terminal
    try:
        for _ in range(60):
            if srv.poll() is not None: sys.exit("A IA não abriu. Provavelmente a placa de vídeo está ocupada: feche outros testes e tente de novo.")
            try: urllib.request.urlopen(f"http://127.0.0.1:{J.PORTA}/health", timeout=2); break
            except OSError: time.sleep(0.5)
        p.jogar()
    except (Fim, KeyboardInterrupt): print("\nSessão encerrada.")
    finally:
        srv.terminate(); srv.wait(20); p.gravar(); print("Conversa salva em", PASTA / p.nome)


if __name__ == "__main__":
    main()
