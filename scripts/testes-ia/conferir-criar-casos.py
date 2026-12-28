#!/usr/bin/env python3
"""Testes da conferência e das etapas de criar-casos.py, com respostas prontas. Não usa LLM nem placa de vídeo.

Uso: python3 scripts/testes-ia/conferir-criar-casos.py
"""
import http.server, json, re, sys, threading, time, unittest
from pathlib import Path

sys.dont_write_bytecode = True
from criacao import formato, motor
from criacao.base import FINAIS, IDIOMAS, LADOS, Base, ler_json, simples, textos_de
from criacao.conferencia import AVISO, ERRO, FRACO, NIVEIS, PADROES, Conferencia
from criacao.criador import GERACAO, Criador, Demorou, medir_segunda_leitura
from criacao.relatorio import criterios, relatorio
from criacao.simulacao import ORDEM, SORTEIO, LlmFalsa, pronta
from criacao.sorteio import Sorteio, do_mesmo_caso, sortear

BASES = {i: Base(i) for i in IDIOMAS}


def criar(trocas=None, segundos=4.0, sorteio=SORTEIO, veredito="contradiz", barrados=lambda t: []):
    """Um caso com as respostas prontas. `trocas` põe outras no lugar: {pedido: [primeira, segunda...]}."""
    respostas = [r for p in ORDEM for r in (trocas or {}).get(p, [pronta(p)])]
    llm = LlmFalsa(respostas, segundos, veredito)
    return Criador(BASES["pt-BR"], llm, barrados, llm.relogio).criar(sorteio), llm


def codigos(caso, etapa, vez=0):
    return [a.codigo for a in caso.etapas[etapa][vez].achados]


def trocar(pedido, antes, depois):
    texto = pronta(pedido)
    assert antes in texto, antes
    return texto.replace(antes, depois)


def como_regex(gramatica):
    """As gramáticas daqui não têm recursão, então viram uma expressão regular. Regra que falta ou aspas abertas dão erro."""
    regras = dict(l.split(" ::= ", 1) for l in gramatica.split("\n"))

    def corpo(texto):
        saida, i = "", 0
        while i < len(texto):
            if texto[i] == " ": i += 1
            elif m := re.compile(r'"((?:\\.|[^"\\])*)"').match(texto, i):
                saida += "(?:" + re.escape(re.sub(r"\\(.)", lambda e: {"n": "\n"}.get(e[1], e[1]), m[1])) + ")"; i = m.end()
            elif m := re.compile(r"\[(?:\\.|[^\]\\])*\]").match(texto, i): saida += m[0]; i = m.end()
            elif m := re.compile(r"\{\d+,\d+\}|[()|?]").match(texto, i): saida += "(?:" if m[0] == "(" else m[0]; i = m.end()
            elif m := re.compile(r"[a-z][a-z0-9-]*").match(texto, i): saida += "(?:" + corpo(regras[m[0]]) + ")"; i = m.end()
            else: raise ValueError(f"não entendi a gramática em: {texto[i:i + 30]}")
        return saida

    return re.compile(corpo(regras["root"]))


class Caminho(unittest.TestCase):
    def test_caso_bom_passa_de_primeira(self):
        caso, llm = criar()
        self.assertTrue(caso.passou, caso.falha)
        self.assertEqual([], caso.refeitas)
        self.assertEqual([], [str(a) for a in caso.achados(ERRO, FRACO)])
        self.assertTrue(caso.contradicao_justa)
        self.assertEqual(9, len(llm.pedidos))
        self.assertGreater(caso.tokens, 0)

    def test_so_a_etapa_que_falhou_e_refeita(self):
        ruim = trocar("provas", "PROVA 1, VERDADEIRA", "PROVA 1, FALSA")
        caso, llm = criar({"provas": [ruim, pronta("provas")]})
        self.assertTrue(caso.passou, caso.falha)
        self.assertEqual(["provas"], caso.refeitas)
        self.assertEqual(10, len(llm.pedidos))
        # A segunda tentativa diz o que corrigir e usa outra semente; a primeira, não.
        d = BASES["pt-BR"].direcao
        primeira, segunda = llm.pedidos[1], llm.pedidos[2]
        self.assertNotIn(d["correcao"], primeira[0][1][1])
        self.assertIn(d["correcoes"]["falsas"], segunda[0][1][1])
        self.assertNotEqual(primeira[2], segunda[2])

    def test_falhou_duas_vezes_vira_reserva(self):
        ruim = trocar("provas", "PROVA 1, VERDADEIRA", "PROVA 1, FALSA")
        caso, llm = criar({"provas": [ruim, ruim]})
        self.assertFalse(caso.passou)
        self.assertIn("Provas", caso.falha)
        self.assertIsNone(caso.pronto)
        self.assertEqual(3, len(llm.pedidos), "não pede as etapas seguintes")

    def test_defeito_leve_refaz_mas_nao_derruba(self):
        leve = trocar("crime", "promover um sofá a chefe", "a promoção de um sofá a chefe")
        caso, _ = criar({"crime": [leve, leve]})
        self.assertIn("crime_forma", codigos(caso, "crime"))
        self.assertEqual(["crime"], caso.refeitas)
        self.assertTrue(caso.passou, caso.falha)

    def test_fica_com_a_melhor_das_duas(self):
        leve = trocar("crime", "promover um sofá a chefe", "a promoção de um sofá a chefe")
        caso, _ = criar({"crime": [leve, "CRIME: nada"]})
        self.assertIn("formato", codigos(caso, "crime", 1))
        self.assertTrue(caso.passou, caso.falha)
        self.assertIn("a promoção de um sofá", caso.pronto["textos"]["crime"])


class Tempo(unittest.TestCase):
    def test_depois_de_45_segundos_nada_e_refeito(self):
        ruim = trocar("provas", "PROVA 1, VERDADEIRA", "PROVA 1, FALSA")
        caso, llm = criar({"crime": [(pronta("crime"), 44)], "provas": [(ruim, 2)]})
        self.assertFalse(caso.passou)
        self.assertEqual(1, len(caso.etapas["provas"]))
        self.assertEqual(2, len(llm.pedidos))

    def test_etapa_que_demora_e_cortada_aos_60(self):
        caso, _ = criar({"narracao": [(pronta("narracao"), 300)]})
        self.assertFalse(caso.passou)
        self.assertIn("60 segundos", caso.falha)
        self.assertAlmostEqual(60, caso.segundos, places=3)
        self.assertEqual(["crime", "provas", "narracao"], list(caso.etapas))
        self.assertIsNone(caso.pronto)

    def test_todas_lentas_tambem_param_aos_60(self):
        caso, _ = criar(segundos=9)
        self.assertFalse(caso.passou)
        self.assertLessEqual(caso.segundos, 60)

    def test_o_tempo_de_cada_etapa_e_guardado(self):
        caso, _ = criar(segundos=3)
        self.assertAlmostEqual(3, caso.etapas["narracao"][0].segundos)
        self.assertAlmostEqual(6.2, caso.etapas["depoimento"][0].segundos)  # duas respostas e a segunda leitura
        self.assertAlmostEqual(caso.segundos, sum(t.segundos for ts in caso.etapas.values() for t in ts))


class Conferir(unittest.TestCase):
    def achou(self, codigo, etapa, trocas, **outros):
        caso, _ = criar(trocas, **outros)
        self.assertIn(codigo, codigos(caso, etapa), [str(a) for a in caso.etapas[etapa][0].achados])
        return caso

    def ruim(self, codigo, etapa, pedido, antes, depois):
        texto = trocar(pedido, antes, depois)
        return self.achou(codigo, etapa, {pedido: [texto, texto]})

    def test_formato_errado(self):
        for texto in ("Claro! Aqui está o caso.", pronta("crime").replace("SEGREDO:", "Segredinho:"), pronta("crime").rsplit("\n", 1)[0], ""):
            caso = self.achou("formato", "crime", {"crime": [texto, texto]})
            self.assertFalse(caso.passou)

    def test_contradicao_ausente_do_depoimento(self):
        texto = trocar("depoimento", "Passei a reunião inteira virado para a parede, de castigo, sem ver ninguém. ", "")
        caso = self.achou("sem_trecho", "depoimento", {"contradicao": [pronta("contradicao")], "depoimento": [texto, pronta("contradicao"), texto]})
        self.assertFalse(caso.passou)
        self.assertFalse(caso.contradicao_justa)

    def test_trechos_que_nao_se_contradizem(self):
        # A segunda leitura da IA pode errar: refaz, mas não derruba o caso. Só a conta das contradições justas cai.
        dobro = {p: [pronta(p)] for p in ORDEM}
        dobro["contradicao"], dobro["depoimento"] = [pronta("contradicao")], [pronta("depoimento"), pronta("contradicao"), pronta("depoimento")]
        dobro["depoimentoOculto"] = [pronta("depoimentoOculto"), pronta("oculta"), pronta("entrada"), pronta("depoimentoOculto")]
        caso = self.achou("sem_contradicao", "depoimento", dobro, veredito="naoContradiz")
        self.assertTrue(caso.passou, caso.falha)
        self.assertFalse(caso.contradicao_justa)

    def test_duas_provas_falsas(self):
        self.assertFalse(self.ruim("falsas", "provas", "provas", "PROVA 1, VERDADEIRA", "PROVA 1, FALSA").passou)

    def test_nenhuma_prova_falsa(self):
        self.ruim("falsas", "provas", "provas", "PROVA 3, FALSA", "PROVA 3, VERDADEIRA")

    def test_prova_verdadeira_com_brecha_de_falsa(self):
        self.ruim("falsas", "provas", "provas", "Foi assinado pela sala inteira, menos pelo réu", "O crachá é uma montagem malfeita")

    def test_provas_repetidas(self):
        self.ruim("provas_iguais", "provas", "provas", "Marca de rodinha no carpete, da porta até a cabeceira", "Crachá do sofá: \"Chefia. Não sentar sem hora marcada\"")

    def oculta(self, codigo, pedido, antes, depois):
        texto = trocar(pedido, antes, depois)
        a, e, b = (texto if p == pedido else pronta(p) for p in ("oculta", "entrada", "depoimentoOculto"))
        caso = self.achou(codigo, "oculta", {"oculta": [a], "entrada": [e], "depoimentoOculto": [b, a, e, b]})
        self.assertFalse(caso.passou)

    def test_testemunha_oculta_que_entrega_o_lado(self):
        self.oculta("entrega_lado", "depoimentoOculto", "Não digo o meu nome.", "Vim aqui para acusar o réu.")
        self.oculta("entrega_lado", "depoimentoOculto", "Não digo o meu nome.", "Sou testemunha de acusação.")
        self.oculta("entrega_lado", "entrada", "Chegou quente e já está esfriando com a demora.", "Ela vai depor contra o réu, e vai com gosto.")

    def test_testemunha_oculta_que_diz_quem_e(self):
        self.oculta("entrega_quem", "depoimentoOculto", "Não digo o meu nome.", "Eu sou a garrafa de café.")
        self.oculta("entrega_quem", "entrada", pronta("entrada"), "ENTRADA: A garrafa está atrás de um biombo, com a voz disfarçada, e já esfria com a demora de vocês.")

    def test_a_frase_da_entrada_que_diz_quem_ela_e_sai(self):
        caso, _ = criar({"entrada": [trocar("entrada", "Chegou quente e já está esfriando com a demora.", "É uma garrafa. Chegou quente e já está esfriando.")]})
        self.assertTrue(caso.passou, caso.falha)
        self.assertEqual([], caso.refeitas)
        self.assertNotIn("garrafa", caso.pronto["textos"]["ocultas"][0]["entrada"])

    def test_testemunha_oculta_igual_a_outra(self):
        self.oculta("oculta_igual", "oculta", "QUEM É: a garrafa de café", "QUEM É: o espelho da parede")
        self.oculta("oculta_igual", "oculta", "QUEM É: a garrafa de café", "QUEM É: o biombo do fundo")

    def test_assunto_grave_e_grupo_de_pessoas(self):
        self.assertFalse(self.ruim("grave", "narracao", "narracao", "A firma parou.", "O chefe morreu.").passou)
        self.ruim("grupo", "crime", "crime", "a firma inteira passou a trabalhar deitada", "os gordos da firma passaram a trabalhar deitados")

    def test_pena_que_prende(self):
        self.assertFalse(self.ruim("pena", "crime", "crime", "marcar todas as reuniões do sofá até ele se aposentar", "passar dez anos na prisão das almofadas").passou)

    def test_crime_sem_o_objeto_desenhado_ou_repetido(self):
        self.ruim("sem_objeto", "crime", "crime", "promover um sofá a chefe", "promover um abajur a chefe")
        self.ruim("crime_usado", "crime", "crime", "promover um sofá a chefe sem que ele nunca tenha se levantado", "dirigir um sofá acima da velocidade da sala")

    def test_narracao_de_outro_crime(self):
        outra = "\n".join(BASES["pt-BR"].casos["08"]["narracao"][:6])
        self.assertFalse(self.achou("sem_crime", "narracao", {"narracao": [outra, outra]}).passou)

    def test_num_crime_de_falsidade_falso_nao_e_aviso(self):
        c = Conferencia(BASES["pt-BR"], lambda t: [])
        provas = [{"nome": n, "acusacao": "a", "falsa": n == "foto", "brecha": b} for n, b in (("ata", "Bocejo falso não pega"), ("foto", "A sombra está do lado errado"))]
        self.assertEqual([], c.provas(provas, "falsificar o próprio bocejo"))
        self.assertEqual(["falsas"], [a.codigo for a in c.provas(provas, "multar um bocejo")])
        provas[0]["brecha"] = "É uma montagem"
        self.assertEqual(["falsas"], [a.codigo for a in c.provas(provas, "falsificar o próprio bocejo")])

    def test_segredo_contado_na_narracao(self):
        self.ruim("segredo", "narracao", "narracao", "Ninguém estranhou.", "O réu era o estagiário do sofá, contratado em período de experiência, como almofada.")

    def test_frase_copiada_de_caso_aprovado(self):
        self.ruim("copiada", "narracao", "narracao", "Ninguém estranhou. Ele parecia descansado.", "Ela assinou sem ler, como todo mundo.")

    def test_frase_cortada_no_limite(self):
        self.ruim("cortada", "narracao", "narracao", "A firma parou.", "A firma parou " + "de tanto sentar " * 20 + ".")

    def test_perguntas(self):
        self.ruim("perguntas", "finais", "finais", "Quantas almofadas valem um voto?", "O sofá pediu aumento ou só reclinou?")
        self.ruim("entrega_prova", "finais", "finais", "Quantas almofadas valem um voto?", "Por que a foto da coroa é falsa?")

    def test_outro_idioma(self):
        ingles = "\n".join(BASES["en"].casos["07"]["narracao"][:6])
        caso, _ = criar({"narracao": [ingles, ingles]})
        self.assertIn("idioma", codigos(caso, "narracao"))


class NoJogo(unittest.TestCase):
    """Com o filtro e as classes do jogo, em C#."""

    @classmethod
    def setUpClass(cls):
        cls.jogo = motor.CodigoDoJogo().__enter__()
        cls.addClassCleanup(cls.jogo.__exit__)

    def test_palavrao_derruba(self):
        ruim = trocar("narracao", "A firma parou.", "Que merda de firma.")
        caso, _ = criar({"narracao": [ruim, ruim]}, barrados=self.jogo.barrados)
        self.assertIn("palavrao", codigos(caso, "narracao"))
        self.assertFalse(caso.passou)

    def test_palavrao_disfarcado_no_titulo(self):
        ruim = trocar("crime", "O Chefe Estofado", "O Chefe de M3rda")
        caso, _ = criar({"crime": [ruim, ruim]}, barrados=self.jogo.barrados)
        self.assertIn("palavrao", codigos(caso, "crime"))

    def test_o_jogo_abre_o_caso(self):
        for lado in LADOS:
            caso, _ = criar(barrados=self.jogo.barrados)
            self.assertTrue(caso.passou, caso.falha)
            oculta = caso.pronto["textos"]["ocultas"][0]
            oculta["versoes"] = {lado: oculta["versoes"]["Contra"]}
            self.assertIsNone(self.jogo.abrir_caso(caso.pronto, "pt-BR", lado))
            self.assertIsNotNone(self.jogo.abrir_caso(caso.pronto, "pt-BR", next(l for l in LADOS if l != lado)))

    def test_o_jogo_recusa_caso_incompleto(self):
        caso, _ = criar()
        del caso.pronto["textos"]["desfechos"]["recurso"]
        self.assertIsNotNone(self.jogo.abrir_caso(caso.pronto, "pt-BR", "Contra"))


class Direcoes(unittest.TestCase):
    def test_os_tres_idiomas_tem_as_mesmas_chaves(self):
        chaves = lambda d, antes="": {antes + k for k in d} | {c for k, v in d.items() if isinstance(v, dict) for c in chaves(v, f"{antes}{k}.")}
        brutas = {i: ler_json(motor.AQUI / f"direcao-{i}.json") for i in IDIOMAS}
        campos = lambda v: sorted(set(re.findall(r"\{(\w+)\}", textos_de(v))))
        for i in IDIOMAS:
            self.assertEqual(chaves(brutas["pt-BR"]), chaves(brutas[i]), i)
            for p in GERACAO: self.assertEqual(campos(brutas["pt-BR"]["pedidos"][p]), campos(brutas[i]["pedidos"][p]), (i, p))

    def test_todo_defeito_que_refaz_tem_correcao(self):
        for i, base in BASES.items():
            for codigo, nivel in NIVEIS.items():
                if nivel != AVISO: self.assertIn(codigo, base.direcao["correcoes"], i)

    def test_ingredientes_completos(self):
        casos = {f"{n:02}" for n in range(1, 21)}
        for i, base in BASES.items():
            for parte in ("testemunhas", "objetos", "cenarios"): self.assertEqual(casos, set(base.ingredientes[parte]), (i, parte))
            self.assertEqual([a[0] for a in BASES["pt-BR"].ingredientes["absurdos"]], [a[0] for a in base.ingredientes["absurdos"]], i)

    def test_nenhum_campo_fica_por_preencher_e_o_segredo_nao_vaza(self):
        caso, llm = criar()
        for n, (mensagens, _, _) in enumerate(llm.pedidos):
            pedido = mensagens[1][1]
            self.assertNotRegex(pedido, r"\{\w+\}")
            if n: self.assertNotIn(caso.pronto["textos"]["segredo"], pedido, "quem escreve as outras partes não sabe o segredo")

    def test_pedidos_cabem_na_memoria(self):
        _, llm = criar()
        for mensagens, _, _ in llm.pedidos: self.assertLess(sum(len(m[1]) for m in mensagens), 9000)

    def test_pares_da_contradicao_sao_dos_casos_aprovados(self):
        for i, base in BASES.items():
            self.assertEqual(8, len(base.pares))
            for par in base.pares:
                texto = simples(" ".join(base.casos[par["caso"]]["depoimento"]))
                for k in "abc": self.assertIn(simples(par[k]), texto, (i, par["caso"], k))


class Gramaticas(unittest.TestCase):
    def test_aceitam_as_respostas_prontas(self):
        _, llm = criar()
        for pedido, (_, gramatica, _) in zip(ORDEM, llm.pedidos): self.assertTrue(como_regex(gramatica).fullmatch(pronta(pedido)), pedido)

    def test_recusam_o_que_nao_presta(self):
        _, llm = criar()
        por = {p: como_regex(g) for p, (_, g, _) in zip(ORDEM, llm.pedidos)}
        self.assertFalse(por["provas"].fullmatch(trocar("provas", "PROVA 1, VERDADEIRA", "PROVA 1, FALSA")))
        self.assertFalse(por["narracao"].fullmatch(trocar("narracao", "Dezoito", "18")))
        self.assertFalse(por["narracao"].fullmatch(trocar("narracao", "A firma parou.", "A firma parou 😀.")))
        self.assertFalse(por["depoimento"].fullmatch(trocar("depoimento", "e piscar para ele", "e sorrir para ele")))

    def test_valem_nos_tres_idiomas(self):
        for i, base in BASES.items():
            d = base.direcao
            todas = [formato.crime(d), *(formato.provas(d, n) for n in range(1, 5)), formato.narracao(), formato.contradicao(d), formato.finais(d), *(formato.oculta(d, l) for l in LADOS)]
            for linhas in todas: como_regex(formato.gramatica(linhas))
            narracao = como_regex(formato.gramatica(formato.narracao()))
            aceitas = sum(bool(narracao.fullmatch("\n".join(c["narracao"]))) for c in base.casos.values() if len(c["narracao"]) <= 7)
            self.assertGreater(aceitas, 5, i)

    def test_aspas_e_barras_do_trecho_nao_quebram(self):
        trecho = 'Ele disse "boa noite" e saiu\\voltou.'
        g = como_regex(formato.gramatica(formato.carta("depoimento", [trecho])))
        self.assertTrue(g.fullmatch(f"Uma linha qualquer.\nOutra linha qualquer.\n{trecho}\nMais uma linha."))


class Sortear(unittest.TestCase):
    JUIZES = BASES["pt-BR"].juizes

    def test_mesma_semente_mesmo_lote(self):
        self.assertEqual(sortear(20, self.JUIZES), sortear(20, self.JUIZES))
        self.assertEqual(sortear(20, self.JUIZES)[:2], sortear(2, self.JUIZES))
        self.assertNotEqual(sortear(20, self.JUIZES), sortear(20, self.JUIZES, semente=2))

    def test_nunca_remonta_um_caso_pronto_nem_repete_o_par(self):
        lote = sortear(2000, self.JUIZES)
        for s in lote:
            self.assertNotEqual(s.mentira, s.mentiraOculta)
            usados = (s.testemunha, s.objeto, s.cenario, s.exemplo, s.exemplo2)
            self.assertFalse(any(do_mesmo_caso(a, b) for i, a in enumerate(usados) for b in usados[i + 1:]), s)
        pares = [(s.testemunha, s.objeto) for s in lote]
        for i in range(len(pares)): self.assertNotIn(pares[i], pares[max(0, i - 10):i])
        self.assertAlmostEqual(1 / 3, sum(s.suprema for s in lote) / len(lote), delta=.05)
        self.assertEqual({1, 2, 3, 4}, {s.falsa for s in lote})
        self.assertEqual(set(LADOS), {s.lado for s in lote})


class Servidor(unittest.TestCase):
    """O pedido por HTTP, contra um servidor de mentira que fala como o llama-server."""

    def gerar(self, pausa, prazo):
        class Resposta(http.server.BaseHTTPRequestHandler):
            def log_message(self, *_): pass

            def do_POST(self):
                self.server.corpo = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
                self.send_response(200); self.end_headers()
                try:
                    for p in ("Era ", "uma ", "vez."):
                        self.wfile.write(f"data: {json.dumps({'choices': [{'delta': {'content': p}, 'finish_reason': None}]})}\n\n".encode()); self.wfile.flush()
                        time.sleep(pausa)
                    fim = {"choices": [{"delta": {}, "finish_reason": "stop"}], "timings": {"predicted_n": 5, "prompt_n": 70}}
                    self.wfile.write(f"data: {json.dumps(fim)}\n\ndata: [DONE]\n\n".encode())
                except OSError: pass

        servidor = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Resposta)
        threading.Thread(target=servidor.serve_forever, daemon=True).start()
        llm = motor.Llm("pt-BR", None)
        llm.porta = servidor.server_address[1]
        try: return llm.gerar([("user", "oi")], "root ::= [a-z]", 50, .8, .95, 7, prazo), servidor.corpo
        finally: servidor.shutdown(); servidor.server_close()

    def test_junta_os_pedacos_e_conta_os_tokens(self):
        r, corpo = self.gerar(0, 5)
        self.assertEqual(("Era uma vez.", 5, 70, True), (r.texto, r.tokens, r.lidos, r.completa))
        self.assertEqual("root ::= [a-z]", corpo["grammar"])

    def test_passou_do_prazo_no_meio_para_e_guarda_o_que_veio(self):
        comeco = time.monotonic()
        with self.assertRaises(Demorou) as e: self.gerar(1, .4)
        self.assertLess(time.monotonic() - comeco, 1.5)
        self.assertEqual("Era ", e.exception.resposta.texto)
        self.assertGreater(e.exception.resposta.segundos, .3)

    def test_a_segunda_leitura_e_medida_com_pares_conhecidos(self):
        for veredito in ("contradiz", "naoContradiz"):
            llm = LlmFalsa([], veredito=veredito, idioma="en")
            certos, total, erros = medir_segunda_leitura(Criador(BASES["en"], llm, lambda t: [], llm.relogio))
            self.assertEqual((8, 16, 8), (certos, total, len(erros)), "responder sempre a mesma coisa acerta só a metade")


class IgualAoJogo(unittest.TestCase):
    FONTE = motor.RAIZ / "jogo/Assets/TribunalZureta"

    def test_a_llm_abre_como_no_jogo(self):
        codigo = (self.FONTE / "Motor/ServidorLlm.cs").read_text(encoding="utf-8")
        lista = re.sub(r"//.*", "", re.search(r"porta => new\[\]\s*\{(.*?)\}\);", codigo, re.S)[1])
        do_jogo = [a for a in re.findall(r'"([^"]*)"', lista) if a not in ("-m", "--port")]
        self.assertEqual(do_jogo, motor.ARGUMENTOS)
        corpo = motor.corpo_do_pedido([("user", "oi")], "root", 1, 1, 1, 1)
        self.assertEqual(set(re.findall(r'(?:corpo)?\["(\w+)"\] = ', codigo)) - {"role", "content", "enable_thinking"}, set(corpo))
        self.assertEqual({"enable_thinking": False}, corpo["chat_template_kwargs"])

    def test_os_modelos_sao_os_do_jogo(self):
        codigo = (self.FONTE / "Motor/ArquivosDeIA.cs").read_text(encoding="utf-8")
        portugues, outros = re.search(r'Idioma\.Portugues \? "([^"]+)" : "([^"]+)"', codigo).groups()
        self.assertEqual({"pt-BR": portugues, "en": outros, "es": outros}, motor.MODELOS)


class CasosAprovados(unittest.TestCase):
    """A conferência não pode recusar o que o usuário aprovou: mede os enganos dela nos 20 casos, em cada idioma."""

    def test_quase_nenhum_engano(self):
        sim = lambda *_: True
        for i, base in BASES.items():
            base = Base(i)
            base.__dict__["frases_aprovadas"] = set()  # senão, todas seriam "copiadas"
            c, erros = Conferencia(base, lambda t: []), {}
            for n, k in base.casos.items():
                caso = {"crime": k["crime"], "minima": k["penaMinima"], "maxima": k["penaMaxima"], "testemunha": k["testemunha"], "fatos": k["fatos"], "segredo": k["segredo"],
                        "objeto": base.ingredientes["objetos"][n][0], "cenario": base.ingredientes["cenarios"][n]}
                achados = [a for a in c.crime(caso) if a.codigo not in ("crime_usado", "sem_objeto")]  # nem todo caso feito à mão cita o objeto
                achados += c.provas(k["provas"], k["crime"]) + c.narracao(k["narracao"], caso) + c.depoimento(k["depoimento"], k["depoimento"][:2], caso, sim)
                achados += c.finais(k["perguntas"], k["ganchos"][base.juizes[0]], k["desfechos"], caso) + c.geral([textos_de(k)], [])
                o = k["ocultas"][0]
                for v in o["versoes"].values(): achados += c.oculta({"quem": o["quem"], "entrada": o["entrada"], "texto": v["texto"]}, v["texto"][:1], caso, sim)
                if graves := sorted({a.codigo for a in achados if a.nivel == ERRO and a.codigo != "sem_crime"}): erros[n] = graves
            self.assertLessEqual(set(erros), {"11"}, (i, erros))  # cita uma "arma das cócegas", e essa regra protege: fica assim
            print(f"  {i}: a conferência recusaria {len(erros)} dos 20 casos aprovados: {erros}")


class Relatorio(unittest.TestCase):
    def test_mostra_o_que_importa(self):
        import tempfile
        bom, _ = criar()
        ruim, _ = criar({"narracao": [(pronta("narracao"), 300)]}, sorteio=Sorteio(**{**SORTEIO.dados(), "semente": 2}))
        with tempfile.TemporaryDirectory() as pasta:
            texto = relatorio([bom, ruim], BASES["pt-BR"], Path(pasta), (15, 16, ["um par"]))
            for figura in re.findall(r'src="([^"]+)"', texto): self.assertTrue((Path(pasta) / figura).exists(), figura)
        for parte in ("O Chefe Estofado", "**esta é a falsa**", "** ①", "** ②", "a garrafa de café", "Segredo do réu", "15 de 16", "Achei graça", "passou de 60 segundos"): self.assertIn(parte, texto)

    def test_criterios_do_plano(self):
        bom, _ = criar()
        lento, _ = criar(segundos=9)
        self.assertEqual([16, 16], [c[2] for c in criterios([bom] * 20)])
        self.assertTrue(all(c[3] for c in criterios([bom] * 16 + [lento] * 4)))
        self.assertFalse(criterios([bom] * 15 + [lento] * 5)[0][3])


if __name__ == "__main__":
    unittest.main()
