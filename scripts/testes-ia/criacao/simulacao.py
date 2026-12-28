"""Uma LLM de mentira, com respostas prontas e relógio próprio: para os testes e para ver o relatório sem usar a placa."""
from . import motor
from .base import AQUI, Base, ler_json
from .criador import Demorou, Resposta
from .sorteio import Sorteio

PRONTAS = ler_json(AQUI / "respostas-prontas.json")
SORTEIO = Sorteio(**PRONTAS["sorteio"])
ORDEM = ("crime", "provas", "narracao", "contradicao", "depoimento", "oculta", "entrada", "depoimentoOculto", "finais")


def pronta(pedido):
    return "\n".join(PRONTAS["respostas"][pedido])


class LlmFalsa:
    """Devolve as respostas na ordem, e o relógio anda o tempo de cada uma. À pergunta da contradição, responde sempre "sim"."""

    def __init__(self, respostas, segundos=4.0, veredito="contradiz", idioma="pt-BR"):
        self.conclusoes = Base(idioma).direcao["conclusoes"]
        self.respostas, self.segundos, self.veredito, self.agora, self.pedidos = list(respostas), segundos, veredito, 0.0, []

    def relogio(self):
        return self.agora

    def gerar(self, mensagens, gramatica, teto, temperatura, top_p, semente, prazo):
        if gramatica.startswith("root ::= [^"):  # só a da leitura que confere começa assim
            self.agora += .2
            return Resposta("Motivo qualquer.\n" + self.conclusoes[self.veredito], .2, 1, 120)
        self.pedidos.append((mensagens, gramatica, semente))
        resposta = self.respostas.pop(0)
        texto, dura = resposta if isinstance(resposta, tuple) else (resposta, self.segundos)
        if dura > prazo:
            self.agora += prazo
            raise Demorou(Resposta(texto[:40], prazo, 10, 900, False))
        self.agora += dura
        return Resposta(texto, dura, len(texto) // 4, 900)


def simular(pasta, rodar):
    """Um caso que passa, com uma etapa refeita, e um que entraria na reserva por demora."""
    duas_falsas = pronta("provas").replace("PROVA 1, VERDADEIRA", "PROVA 1, FALSA")
    boas = [pronta(p) for p in ORDEM]
    llm = LlmFalsa([boas[0], duas_falsas, *boas[1:], boas[0], boas[1], (boas[2], 70)], 3.1)
    demorado = Sorteio(**{**PRONTAS["sorteio"], "semente": 2})
    with motor.CodigoDoJogo() as jogo: return rodar(Base("pt-BR"), llm, jogo, [SORTEIO, demorado], pasta, True, llm.relogio)
