"""O que o jogo sorteia antes de chamar a IA. A mesma semente dá sempre os mesmos ingredientes."""
import random
from collections import deque
from dataclasses import asdict, dataclass

from .base import LADOS

MEMORIA = 10            # sorteios lembrados, para não repetir a mesma testemunha com o mesmo objeto
UMA_SUPREMA_EM = 3
MESMA_CENA = ({"02", "11"},)  # o pombo e a praça da estátua aparecem nos dois casos


@dataclass(frozen=True)
class Sorteio:
    semente: int
    testemunha: str     # número do caso de onde vem o desenho
    objeto: str
    cenario: str
    juiz: str
    absurdo: int
    lado: str           # da testemunha oculta
    falsa: int          # qual das 4 provas é a falsa
    suprema: bool
    exemplo: str        # caso aprovado que a IA lê como exemplo de tom
    exemplo2: str       # outro, só na etapa do crime
    mentira: int        # tipo de contradição do depoimento, em "mentiras" das direções
    mentiraOculta: int  # o da testemunha oculta, sempre diferente

    def dados(self):
        return asdict(self)


def do_mesmo_caso(a, b):
    return a == b or any({a, b} <= grupo for grupo in MESMA_CENA)


def sortear(quantos, juizes, absurdos=20, semente=1, mentiras=8):
    """Lista de sorteios. Os primeiros são iguais para qualquer quantidade: o caso 7 de um lote pode ser refeito sozinho."""
    rnd, lembrados, saida = random.Random(f"tribunal-{semente}"), deque(maxlen=MEMORIA), []
    casos = [f"{n:02}" for n in range(1, 21)]
    while len(saida) < quantos:
        testemunha, objeto, cenario, exemplo, exemplo2 = (rnd.choice(casos) for _ in range(5))
        # Dois desenhos do mesmo caso contariam de novo a história dele, e o exemplo não pode dar a resposta pronta.
        usados = (testemunha, objeto, cenario, exemplo, exemplo2)
        if any(do_mesmo_caso(a, b) for i, a in enumerate(usados) for b in usados[i + 1:]) or (testemunha, objeto) in lembrados: continue
        lembrados.append((testemunha, objeto))
        saida.append(Sorteio(len(saida) + 1, testemunha, objeto, cenario, rnd.choice(juizes), rnd.randrange(absurdos),
                             rnd.choice(LADOS), rnd.randint(1, 4), rnd.randrange(UMA_SUPREMA_EM) == 0, exemplo, exemplo2,
                             *rnd.sample(range(mentiras), 2)))
    return saida
