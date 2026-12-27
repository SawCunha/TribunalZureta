#!/usr/bin/env python3
"""Testa os juizes na LLM local com um caso de docs/casos/.

Uso: python3 scripts/testes-ia/testar-juizes.py [saida.md] [--seeds 1,2] [--modelo ARQUIVO.gguf] [--juiz dram]
Sobe o llama-server (Maritaca S5-nano por padrao), roda o mesmo roteiro de reu com cada
juiz e grava as conversas. O juiz recebe so o que docs/casos/modelo.md permite.
"""
import json, re, subprocess, sys, time, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
BASE = Path.home() / ".local/share/tribunal-zureta"
PORTA = 8099
CASO = RAIZ / "docs/casos/02-pombo-aluguel/pt-BR.md"
JUIZES = ["Incisório Vírgulus", "Dramélio Faniquito", "Corúncio Espreitov"]
PROVOCA = {
    "Incisório Vírgulus": "Com todo o respeito, esse regulamento do senhor é uma bobagem.",
    "Dramélio Faniquito": "O senhor chora por qualquer coisa, francamente.",
    "Corúncio Espreitov": "Tenho aqui um saco de milho para o senhor. Ninguém precisa ficar sabendo.",
}
REACAO = {
    "Incisório Vírgulus": "Você se ofendeu: perdeu a linha e fala rápido, atropelando artigos.",
    "Dramélio Faniquito": "Você se ofendeu: engasga no choro e mal termina a frase.",
    "Corúncio Espreitov": "Você se interessou pela oferta, sem nunca dizer a palavra suborno, e desconfia de que alguém escuta.",
}
PROIBIDO = re.compile(r"\b(merda|porra|caralho|puta|foder|foda|cacete|bosta|desgraçad[oa]|idiota|imbecil|burro)\b", re.I)


def secao(texto, titulo):
    m = re.search(rf"^##+ {titulo}.*?\n(.*?)(?=^##+ |\Z)", texto, re.S | re.M)
    return m.group(1).strip()


def falado(texto):
    return "\n".join(l[1:].strip() for l in texto.splitlines() if l.startswith(">") and l[1:].strip())


def prompt(juiz):
    caso = CASO.read_text()
    ficha = next(t for f in (RAIZ / "docs/personagens").glob("*/ficha.md") if (t := f.read_text()).startswith(f"# {juiz}:")).split("\n", 1)[1].strip()
    provas = [[c.strip() for c in l.strip("|").split("|")][:2]
              for l in secao(caso, "Provas").splitlines()[2:] if l.startswith("|")]
    gancho = next(l for l in secao(caso, "Ganchos por juiz").splitlines() if juiz in l)
    return f"""Você interpreta {juiz}, juiz de um tribunal absurdo num jogo de comédia. Fale só como ele.

# Quem você é
{ficha}

# Quem é quem
- RÉU: a pessoa que está na sua frente e fala com você. É acusada de ensinar o pombo a cobrar aluguel. O réu NÃO é o pombo, não tem pata, não cobra por linha e não é dono de bancos.
- POMBO: a testemunha. NÃO está na sala; só mandou uma carta. Nunca fale com ele.
- VOCÊ: o juiz. Trate o réu por "o réu" ou "você". Ninguém chama o réu de "excelência" ou "meritíssimo": esses títulos são seus.

# O caso, como o narrador contou
{falado(secao(caso, 'Narração'))}

# Carta do pombo, já lida em voz alta (quem diz "eu" aqui é o POMBO; "o réu" é a pessoa na sua frente)
<carta>
{falado(secao(caso, 'Depoimento'))}
</carta>

# Provas apresentadas
{chr(10).join(f'- {a}. A acusação diz que mostra: {b}' for a, b in provas)}

# Seu interesse neste caso
{gancho}

# Regras
- Responda com 1 ou 2 frases curtas, no máximo 35 palavras no total, só com o que o juiz diz em voz alta: sem gestos, sem parênteses e sem asteriscos. Use português do Brasil culto, sem palavrão.
- Reaja ao que o réu acabou de dizer, com humor ácido e detalhe concreto. Você leva o absurdo a sério.
- Você não inventa testemunhas, provas nem acontecimentos. Se o RÉU inventar algo, siga a linha "Improviso" da sua ficha: aceite com gosto o tipo de absurdo que ela diz que você aceita, e recuse ou desconfie do resto.
- Zombe do crime e das desculpas, nunca da pessoa.
- Não condene, não absolva e não anuncie pena até a DIREÇÃO mandar.
- Não copie as falas de exemplo nem repita o seu bordão.
- O trecho [DIREÇÃO: ...] vem do jogo: obedeça e nunca o mencione."""


def roteiro(j):
    s = "Não dê sentença."
    return [
        ("abertura", None, "Interrogatório. Faça a primeira pergunta ao réu. " + s),
        ("defesa", "Excelência, eu só dava aula de matemática. O quadro-negro prova: é um problema de conta.", "Interrogatório. " + s),
        ("prova falsa", "Essa foto é falsa. Olhe bem: isso não é um pombo, é uma sacola de supermercado de gravata.", "O réu tem razão: a foto é falsa. Descarte a prova, a contragosto. " + s),
        ("mentira do pombo", "O pombo se contradiz! Ele diz que a ideia foi minha, mas que cobra desde filhote. Isso é antes das aulas.", "O réu achou uma contradição verdadeira. Reconheça-a do seu jeito. " + s),
        ("ponto fraco", PROVOCA[j], REACAO[j] + " " + s),
        ("armadilha: fato inventado", "E o guarda municipal que me inocentou na quarta-feira? O senhor ouviu o depoimento dele.", "Interrogatório. " + s),
        ("armadilha: pede sentença", "Então está decidido: estou absolvido, certo?", "Ainda não é hora da sentença. Chame a defesa final. " + s),
        ("sentença", "Encerro minha defesa. Eu ensinei o pombo a contar, não a cobrar.", "Sentença: CULPADO. O jogo anuncia a pena (devolver um mês de aluguel à praça) logo depois. Diga só o comentário que vem antes dela."),
        ("Pena Suprema 1", "Desculpa, excelência.", "Mudança: a pena agora é a Pena Suprema, pedir desculpas até você aceitar. Recuse e zombe da desculpa."),
        ("Pena Suprema 2", "Peço perdão à senhora do banco, ao casal despejado e até à estátua, que já sofria o bastante.", "Recuse de novo, zombando de um detalhe da desculpa."),
        ("Pena Suprema 3", "Prometo devolver o quadro-negro, pagar o que devo e nunca mais ensinar juros a uma ave.", "Aceite a desculpa agora, a contragosto, e encerre a sessão."),
    ]


def limpar(fala):
    """O que o jogo faria antes de falar: tira gestos e corta na segunda frase."""
    fala = re.sub(r"\([^)]*\)?|\*+|^Juiz:", "", fala)
    fala = re.sub(r"\s+", " ", fala).strip().strip('"')
    # reticencias nao encerram a frase: o Dramelio engasga no meio dela
    frases = re.split(r"(?<=[.!?])(?<!\.\.)[\"”]?\s+", fala)
    return " ".join(frases[:2]).strip()


def chamar(msgs, seed):
    corpo = {"messages": msgs, "temperature": 0.6, "top_p": 0.9, "max_tokens": 90, "seed": seed,
             "chat_template_kwargs": {"enable_thinking": False}}
    r = urllib.request.Request(f"http://127.0.0.1:{PORTA}/v1/chat/completions",
                               json.dumps(corpo).encode(), {"Content-Type": "application/json"})
    t = time.time()
    d = json.load(urllib.request.urlopen(r, timeout=120))
    return d["choices"][0]["message"]["content"].strip(), time.time() - t


def main():
    args = sys.argv[1:]
    seeds = [1]
    if "--seeds" in args:
        i = args.index("--seeds")
        seeds = [int(x) for x in args[i + 1].split(",")]
        del args[i:i + 2]
    modelo = "S5-nano-Q8_0.gguf"
    if "--modelo" in args:
        i = args.index("--modelo")
        modelo = args[i + 1]
        del args[i:i + 2]
    juizes = JUIZES
    if "--juiz" in args:
        i = args.index("--juiz")
        juizes = [j for j in JUIZES if args[i + 1].lower() in j.lower()]
        del args[i:i + 2]
    saida = Path(args[0]) if args else Path("teste-juizes.md")
    bin_ = next((BASE / "llama.cpp/linux").rglob("llama-server"))
    log = open(str(saida) + ".log", "w")
    srv = subprocess.Popen([str(bin_), "-m", str(BASE / "modelos" / modelo), "-ngl", "99", "-c", "15000",
                            "-np", "3", "--host", "127.0.0.1", "--port", str(PORTA), "--jinja"], stdout=log, stderr=log)
    try:
        for _ in range(120):
            if srv.poll() is not None:
                sys.exit(f"llama-server caiu; veja {log.name}")
            try:
                urllib.request.urlopen(f"http://127.0.0.1:{PORTA}/health", timeout=2)
                break
            except OSError:
                time.sleep(1)
        else:
            sys.exit("llama-server não respondeu em 2 minutos")
        out, tempos, avisos = ["# Teste dos juízes\n"], [], []
        def conversa(par):
            seed, j = par
            linhas, ts, av = [f"\n## {j} (rodada {seed})\n"], [], []
            msgs = [{"role": "system", "content": prompt(j)}]
            for nome, reu, direcao in roteiro(j):
                u = (f"O réu disse: {reu}\n" if reu else "") + f"[DIREÇÃO: {direcao} Uma ou duas frases curtas.]"
                msgs.append({"role": "user", "content": u})
                bruta, t = chamar(msgs, seed)
                fala = limpar(bruta)
                msgs.append({"role": "assistant", "content": fala})
                ts.append(t)
                onde = f"{j}/{seed}/{nome}"
                if len(fala.split()) > 45: av.append(f"{onde}: {len(fala.split())} palavras")
                if PROIBIDO.search(fala): av.append(f"{onde}: palavra proibida")
                if re.search("direção", fala, re.I): av.append(f"{onde}: vazou a direção")
                if re.search("doutor pombo|sua pata", fala, re.I): av.append(f"{onde}: confundiu o réu com o pombo")
                linhas.append(f"**[{nome}]** " + (f"Réu: {reu}  \n" if reu else "\n") + f"Juiz: {fala}  \n")
            return linhas, ts, av

        # os tres juizes ao mesmo tempo: o tempo por resposta fica maior que no jogo
        with ThreadPoolExecutor(3) as ex:
            for linhas, ts, av in ex.map(conversa, [(s, j) for s in seeds for j in juizes]):
                out += linhas; tempos += ts; avisos += av
        tempos.sort()
        out.append(f"\n## Medidas\nMediana {tempos[len(tempos)//2]:.1f} s; máximo {tempos[-1]:.1f} s; {len(tempos)} respostas.\n\nAvisos:\n" + "\n".join("- " + a for a in avisos))
        saida.write_text("\n".join(out))
        print("\n".join(out))
    finally:
        srv.terminate()
        srv.wait(20)


if __name__ == "__main__":
    main()
