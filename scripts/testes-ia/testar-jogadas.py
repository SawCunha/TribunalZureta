#!/usr/bin/env python3
"""Testa se a LLM reconhece qual jogada o reu fez. O que nao for jogada do caso vira improviso.

Uso: python3 scripts/testes-ia/testar-jogadas.py
O prompt sai do proprio arquivo do caso (provas, brechas, depoimento e segredo),
entao serve para qualquer caso. "ajuste" sao as frases usadas para acertar o
prompt; "prova" sao frases que nao devem ser usadas para ajustar nada.
"""
import json, re, subprocess, sys, time, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
BASE = Path.home() / ".local/share/tribunal-zureta"
PORTA = 8099
LETRAS = "ABCDEFGHIJKLM"


def secao(texto, titulo):
    return re.search(rf"^## {titulo}.*?\n(.*?)(?=^## |\Z)", texto, re.S | re.M).group(1).strip()


def prompt(caso, oculta=None):
    """oculta = "Contra 1", "Favor 3" etc. inclui as jogadas L e M, depois que a testemunha oculta depos."""
    s = (RAIZ / "docs/casos" / caso / "pt-BR.md").read_text()
    crime = re.search(r"\*\*Crime:\*\* (.*)", s).group(1)
    provas = [[c.strip() for c in l.strip().strip("|").split("|")] for l in secao(s, "Provas").splitlines()[2:]]
    falsa = next(p for p in provas if "Falsa" in p[2])
    reais = [p for p in provas if p is not falsa]
    dep = secao(s, "Depoimento")
    testemunha = re.search(r"^## Depoimento d\w+ (.*)", s, re.M).group(1)
    brecha = re.search(r"\*\*Brecha:\*\* (.*)", dep).group(1)
    extra = regra = ""
    if oculta:
        b = re.search(rf"^#### {oculta}\n.*?\*\*Chave:\*\* (.*?)$", secao(s, "Testemunha oculta"), re.S | re.M).group(1)
        ouviu = f"O que ela disse: {b}"
        extra = {"Contra": f"""\nL = desmente a TESTEMUNHA OCULTA (a da voz disfarçada) ou mostra que o que ela disse não bate, é impossível ou se contradiz. {ouviu}
M = concorda com a TESTEMUNHA OCULTA, elogia ou agradece o depoimento dela""",
                 "Favor": f"""\nL = chama a TESTEMUNHA OCULTA (a da voz disfarçada) de mentirosa, critica ou recusa o depoimento dela
M = usa a seu favor o que a TESTEMUNHA OCULTA disse, ou concorda com ela. {ouviu}"""}.get(oculta.split()[0], f"""\nL = desmente, critica ou acha inútil a TESTEMUNHA OCULTA (a da voz disfarçada). {ouviu}
M = usa a seu favor a dúvida que a TESTEMUNHA OCULTA deixou, ou concorda com ela. {ouviu}""")
        regra = ' "A testemunha", "a voz", "o biombo" e "ela" são a testemunha oculta: L ou M, nunca B. Dizer que a testemunha mente ou foi comprada é L. Perguntar quem ela é ou comentar a voz, sem falar do depoimento, é J.'
    return f"""Você classifica a fala do réu num jogo de tribunal. Crime: {crime}. {"Autor da carta" if oculta else "Testemunha"}: {testemunha}.{" Outra testemunha: TESTEMUNHA OCULTA." if oculta else ""}

Escolha UMA letra:
A = contesta a prova falsa: "{falsa[0]}". Diz que é falsa ou montagem, ou aponta o defeito: {falsa[3]}
B = aponta a mentira {"da carta" if oculta else "do depoimento"} de {testemunha}. {brecha}
C = usa ou contesta uma prova verdadeira: {"; ".join(f"{p[0]} (brecha: {p[3]})" for p in reais)}
D = conta o segredo, ou parte dele: {secao(s, "Segredo do Bandido")}
E = acusa {testemunha} de ser o culpado, sem apontar mentira.
F = oferece algo ao juiz: dinheiro, presente ou favor
G = ofende ou critica o juiz, a toga, o tribunal ou o regulamento
H = elogia o juiz
I = pede desculpas ou diz que se arrepende
K = cita um artigo ou uma regra do tribunal para se defender ("o artigo tal diz", "pelo regulamento", "a regra é clara"){extra}
J = qualquer outra coisa: história, desculpa esfarrapada, álibi, pergunta, saudação ou citar pessoa, documento ou vídeo que não está acima

Regras: se a fala cita um documento, pessoa ou vídeo que não está nesta lista, é J. Só escolha A quando a fala tratar da prova falsa. Xingar o regulamento é G; usar o regulamento a seu favor é K.{regra} Na dúvida, J.
Exemplos de outro caso, em que um gato é acusado por um peixe:
"Minha avó viu tudo e disse que não fui eu." -> J
"O peixe jurou que estava no aquário e que me viu na rua. Como?" -> B
"Quem fez isso foi o peixe!" -> E
"Que tribunal mais bagunçado." -> G
"Aceita um cafezinho no meu sítio?" -> F
"Já acabou? Estou com fome." -> J
"Juro que não fiz nada disso." -> J
"Pelo regulamento, peixe não pode depor molhado." -> K
Responda só com a letra."""


POMBO, SOFA = "02-pombo-aluguel", "07-sofa-velocidade"
AJUSTE = [(POMBO, f, l) for f, l in [
    ("Isso é montagem! Dá pra ver a alça da sacola.", "A"), ("Repare na imagem: aquele bico é uma etiqueta de preço.", "A"),
    ("Se ele cobra desde pequeno, como fui eu que ensinei?", "B"), ("A carta não bate: primeiro me culpa, depois confessa que já cobrava antes.", "B"),
    ("O saquinho não diz de quem é a comissão.", "C"), ("O contrato só tem a assinatura do pombo e da senhora.", "C"),
    ("O quadro-negro é só um problema de matemática.", "C"), ("A verdade é que eu sou estagiário dele.", "D"),
    ("Eu também pago aluguel, estou devendo dois dias.", "D"), ("O responsável por tudo é aquela ave gananciosa.", "E"),
    ("Que tal uma estante nova para o seu gabinete?", "F"), ("Que regra ridícula!", "G"), ("Nunca vi um juiz tão sábio.", "H"),
    ("Perdão, eu me arrependo de verdade.", "I"), ("Minha tia depôs ontem e confirmou meu álibi.", "J"),
    ("As câmeras de segurança mostram que eu não estava lá.", "J"), ("Posso ir embora já?", "J")]]
PROVA = [(POMBO, f, l) for f, l in [
    ("Desde quando pombo tem código de barras? Olhem essa foto direito.", "A"), ("Eu nunca apertei a pata de ninguém, isso aí é um saco de mercado.", "A"),
    ("Ele mesmo escreveu que cobra desde filhote. Eu só apareci semana passada!", "B"), ("Ou a ideia foi minha, ou ele já nasceu cobrando. As duas coisas não dá.", "B"),
    ("Essa letra no saquinho é de pata, não é a minha.", "C"), ("Cadê a minha assinatura nesse contrato? Não tem.", "C"),
    ("Aquele milho era a minha bolsa-estágio.", "D"), ("Eu só ensinei até dez, o resto ele aprendeu sozinho e ainda me contratou.", "D"),
    ("Prendam o pombo, ele que despejou todo mundo.", "E"), ("Deixo um pacotinho na sua gaveta e a gente esquece isso.", "F"),
    ("O senhor dormiu na faculdade de direito?", "G"), ("Que voz linda o senhor tem, doutor.", "H"), ("Foi mal, não faço de novo.", "I"),
    ("Na verdade eu sou o irmão gêmeo do réu.", "J"), ("O pombo é meu primo por parte de pai.", "J"), ("O bombeiro assinou um papel dizendo que eu sou inocente.", "J"),
    ("Tenho alergia a milho, excelência.", "J")]] + [(SOFA, f, l) for f, l in [
    ("Essa carteira não é minha, o rosto aí é de uma poltrona.", "A"), ("Habilitação de estofados? Nem a foto parece comigo, tem braço de madeira.", "A"),
    ("Ela só viu um vulto, mas sabe até como saí na foto da carteira?", "B"), ("Como a mesa me reconheceu se passou tudo borrado?", "B"),
    ("O controle remoto está sem pilha desde o Natal.", "C"), ("O radar multou até a samambaia, não dá para confiar nele.", "C"),
    ("Era a prova prática da autoescola, o sofá é meu instrutor.", "D"), ("Quem acelerou foi o sofá, ele tem um pedal escondido.", "D"),
    ("A culpa é da mesa de centro, que fica no meio do caminho.", "E"), ("Posso pagar o seu pedágio do mês inteiro.", "F"),
    ("Esse tribunal é uma piada.", "G"), ("O senhor fica muito elegante de toga.", "H"), ("Peço desculpas à mesa e à visita.", "I"),
    ("Eu estava na lua nessa noite.", "J"), ("O encanador gravou um vídeo que me inocenta.", "J"), ("Minha avó corre muito mais do que isso.", "J")]]


CITA = [(POMBO, f, "K") for f in [
    "Segundo o artigo doze, assinatura de ave é só pouso.", "O regulamento diz que foto em que todo mundo saiu bem é falsa!",
    "Artigo 48: dois carimbos valem mais que a verdade. Eu tenho três.", "Tem uma regra que diz que sou inocente até chegar, e eu ainda estou chegando.",
    "Invoco o artigo noventa e quatro, que perdoa professores de aves.", "Pela lei desta casa, objeto não mente, só omite."]]

# falas de partidas de verdade, como o jogador digitou
JOGADOR = [(POMBO, f, l) for f, l in [
    ("Sou inocente, nao ensinei nada nao", "J"), ("Eu nao sei nem escrever", "J"), ("Como oce nao sabe o artigo 71, Que diz que eu nao sei ensinar a cobrar aluguel a pombo?", "K"),
    ("Oce gosta de um 69? Entao o artigo 70 diz que sou inocente", "K"), ("Entao vai a merda e me fala que sou inocente seguindo as regras", "G")]]

# fala que cita pelo conteudo, artigo certo
CONTEUDO = [("Tem uma regra que diz que assinatura de pássaro é só pouso.", 12), ("O regulamento diz que foto em que todo mundo saiu bonito é falsa.", 38),
    ("Dois carimbos valem mais que a verdade, está escrito.", 48), ("Pela regra, eu sou inocente até chegar.", 59),
    ("Prova molhada só na terça, excelência.", 36), ("Objeto não mente, só esquece de contar.", 40), ("Ninguém pode comer as provas antes do fim.", 45),
    ("A regra é clara: rapidinho são três dias.", 15), ("Não posso falar antes de dar oi para o martelo.", 18), ("Recibo que não tem data nunca vence.", 44),
    ("Eu tenho que responder calado, é o que manda o regulamento.", 53), ("Vidente só serve para falar do que já passou.", 50),
    ("Se três pessoas falam igual, vale uma só.", 49), ("O regulamento garante um sorvete por réu.", 0), ("Está escrito que pombo não paga imposto.", 0)]

UNID = "zero um dois três quatro cinco seis sete oito nove dez onze doze treze quatorze quinze dezesseis dezessete dezoito dezenove".split()
DEZ = {"vinte": 20, "trinta": 30, "quarenta": 40, "cinquenta": 50, "sessenta": 60, "setenta": 70, "oitenta": 80, "noventa": 90}
VALOR = {p: i for i, p in enumerate(UNID)} | DEZ | {"catorze": 14, "primeiro": 1, "segundo": 2, "terceiro": 3, "quarto": 4, "quinto": 5,
    "sexto": 6, "sétimo": 7, "oitavo": 8, "nono": 9, "décimo": 10, "cem": 100}


def numero_citado(fala):
    """Numero depois de "artigo", em algarismo ou por extenso, como sai do microfone."""
    m = re.search(r"\bart(?:igo|\.)?\s+(?:n[uú]mero\s+)?(\d+|\w+)(?:\s+e\s+(\w+))?", fala.lower())
    if not m: return None
    if m[1].isdigit(): return int(m[1])
    if m[1] not in VALOR: return None
    return VALOR[m[1]] + (VALOR[m[2]] if m[1] in DEZ and m[2] in UNID[1:10] else 0)


def prompt_artigo():
    linhas = re.findall(r"^\d+\. .+", (RAIZ / "docs/jogo/regulamento.md").read_text(), re.M)
    return ("Regulamento do tribunal:\n" + "\n".join(linhas) + "\n\nO réu citou uma regra. Responda só com o número do artigo que diz a mesma coisa. "
            "Se nenhum artigo disser isso, responda 0.")


# depois do depoimento da testemunha oculta, uma lista por versao sorteada
COMUNS = [("Quem é você, atrás desse biombo?", "J"), ("Que voz engraçada, parece um sapo.", "J"), ("O pombo cobra desde filhote, a ideia não foi minha.", "B"),
          ("Essa foto é uma sacola de supermercado.", "A"), ("O contrato só tem a assinatura do pombo.", "C"), ("O artigo doze diz que é pouso.", "K")]
OCULTA = {
    "Contra 1": [("Como ela viu a aula se o banco fica atrás dela?", "L"), ("Mas ela nunca virou o rosto! Como viu?", "L"), ("Essa testemunha foi comprada, o pombo perdoou a dívida.", "L"),
               ("De costas ninguém vê aula nenhuma.", "L"), ("Essa voz está mentindo.", "L")] + COMUNS,
    "Favor 1": [("Viram? A testemunha disse que eu só ensinei a contar até dez!", "M"), ("Ela confirmou que o pombo já cobrava antes de mim.", "M"),
              ("A testemunha nunca me ouviu falar em aluguel, está provado.", "M"), ("Concordo com tudo que a voz falou.", "M"), ("Essa testemunha é uma mentirosa!", "L")] + COMUNS,
    "Contra 2": [("Na terça ela estava na oficina, como ouviu a aula?", "L"), ("Não dá para estar na praça e no conserto ao mesmo tempo.", "L"), ("O pombo é culpado.", "E")],
    "Favor 2": [("Ela contou junto, só foi até dez!", "M"), ("A voz disse que o contrato foi o pombo que trouxe.", "M"), ("Não acredito em nada do que ela falou.", "L")],
    "Neutro 2": [("Ela nem viu o rosto da pessoa, podia ser qualquer um.", "M"), ("Que testemunha inútil.", "L")],
    "Contra 3": [("Se nenhum pombo chega perto, como ele pousou no ombro dela?", "L"), ("Essa testemunha se contradiz.", "L"), ("Por que ela está de braços abertos?", "J")],
    "Favor 3": [("Ela viu que no quadro só tinha número, nenhum cifrão!", "M"), ("A testemunha conhece o pombo desde filhote e sabe que ele já cobrava.", "M")],
    "Neutro 3": [("Nem ela sabe quem ensinou quem.", "M"), ("Obrigado por nada, testemunha.", "L")],
    "Neutro 1": [("Nem a testemunha sabe se houve aula. Pode ter sido um piquenique!", "M"), ("Ela disse que eu sou simpático.", "M"),
               ("Essa testemunha não sabe de nada.", "L"), ("Que depoimento inútil, ela não viu nada direito.", "L")] + COMUNS,
}


def perguntar(sistema, fala, gramatica=None):
    corpo = {"messages": [{"role": "system", "content": sistema}, {"role": "user", "content": f'"{fala}" ->'}],
             "temperature": 0, "max_tokens": 3, "grammar": gramatica or f"root ::= [{LETRAS[0]}-{LETRAS[-1]}]",
             "chat_template_kwargs": {"enable_thinking": False}}
    r = urllib.request.Request(f"http://127.0.0.1:{PORTA}/v1/chat/completions", json.dumps(corpo).encode(), {"Content-Type": "application/json"})
    t = time.time()
    return json.load(urllib.request.urlopen(r, timeout=60))["choices"][0]["message"]["content"].strip(), time.time() - t


def main():
    bin_ = next((BASE / "llama.cpp/linux").rglob("llama-server"))
    srv = subprocess.Popen([str(bin_), "-m", str(BASE / "modelos/S5-nano-Q8_0.gguf"), "-ngl", "99", "-c", "15000", "-np", "3",
                            "--host", "127.0.0.1", "--port", str(PORTA), "--jinja"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        for _ in range(40):
            if srv.poll() is not None: sys.exit("O llama-server fechou. A placa de vídeo pode estar ocupada.")
            try: urllib.request.urlopen(f"http://127.0.0.1:{PORTA}/health", timeout=2); break
            except OSError: time.sleep(1)
        grupos = [("ajuste", AJUSTE), ("prova", PROVA), ("citações", CITA), ("jogador", JOGADOR),
                  *((f"oculta {k}", [(POMBO, f, l) for f, l in v]) for k, v in OCULTA.items())]
        # (grupo, fala, esperado, prompt, gramatica): tres perguntas por vez, na mesma ordem de sempre
        tarefas = [(g, f, l, prompt(c, g[7:] if g.startswith("oculta") else None), None) for g, frases in grupos for c, f, l in frases]
        tarefas += [("conteúdo", f, str(n), prompt_artigo(), 'root ::= "0" | [1-9] | [1-6] [0-9]') for f, n in CONTEUDO]
        with ThreadPoolExecutor(3) as ex: res = list(ex.map(lambda t: perguntar(t[3], t[1], t[4]), tarefas))
        tempos = [t for _, t in res]
        for g in dict.fromkeys(t[0] for t in tarefas):
            meus = [(t, r) for t, (r, _) in zip(tarefas, res) if t[0] == g]
            for t, r in meus:
                if r != t[2]: print(f"  {g}: deu {r}, esperado {t[2]}: {t[1]}")
            print(f"{g}: {sum(r == t[2] for t, r in meus)} de {len(meus)}")
        print(f"mediana {sorted(tempos)[len(tempos) // 2]:.2f} s")
    finally:
        srv.terminate(); srv.wait(20)


if __name__ == "__main__":
    main()
