#!/usr/bin/env python3
"""Desenha o Narrador e os juízes (1000x1100, da cintura para cima) no estilo do logo.
Com --unity, copia para Resources/Personagens/<id>/. Com --previa, monta previa.png, com todos (precisa do Google Chrome).
Cada personagem tem a sua pasta, com desenho.py e svg/. O que é de todos fica em comum/.
Arquivos: <expressao>.svg é o desenho inteiro, de boca fechada e olhos abertos. Para falar, piscar e pensar, o jogo empilha camadas,
sem repetir o corpo: <expressao>-fala.svg (sem a boca), -piscando.svg ou -pensando.svg (os olhos) e -boca-meia.svg ou -boca-aberta.svg.
Só formas simples, sem texto, filtro ou recorte, que o importador de SVG da Unity não garante."""
import hashlib, importlib.util, json, re, shutil, subprocess, sys, tempfile
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
sys.dont_write_bytecode = True
sys.path.insert(0, str(AQUI / "comum"))
import camadas, pecas
from pecas import H, MEIA, VINHO, W

RECURSOS = AQUI.parents[1] / "jogo/Assets/TribunalZureta/Resources"
UNITY = RECURSOS / "Personagens"
IDS = ["narrador"] + [p["id"] for p in json.loads((RECURSOS / "Dados/conteudo.json").read_text())["personagens"]]

# Rosto de peça (tela, relógio, moeda, globo) não pisca. Tirar daqui e rodar o script basta para que pisque.
SEM_PISCAR = {"narrador", "automacio-parafuncio", "cronuncio-ponteirudo", "dubitonio-talvezes", "sortencio-dadivio"}


def carregar(id_):
    spec = importlib.util.spec_from_file_location(id_.replace("-", "_"), AQUI / id_ / "desenho.py")
    modulo = importlib.util.module_from_spec(spec); spec.loader.exec_module(modulo)
    return modulo


def arquivos_de(id_, desenhar, exp):
    """O que vai em cada SVG da expressão, pelo fim do nome."""
    fechada, meia, aberta = (desenhar(exp, fala) for fala in (False, MEIA, True))
    base, meia, aberta = camadas.bocas(fechada, meia, aberta)
    partes = {"-fala": base, "-boca-meia": meia, "-boca-aberta": aberta}
    boca = set(camadas.pecas_de(fechada)) - set(base)
    for momento in ("piscando", "pensando"):
        if id_ == "narrador" or momento == "piscando" and id_ in SEM_PISCAR: continue   # o Narrador só lê: nunca pensa
        pecas.momento = momento
        mudado = desenhar(exp, False)
        pecas.momento = None
        olhos = camadas.olhos(fechada, mudado)
        if olhos is None: continue   # já está de olhos fechados, ou o olho não é de piscar
        assert momento == "pensando" or not boca & set(olhos), f"{id_}/{exp}: a camada dos olhos leva a boca fechada junto."
        partes["-" + momento] = olhos
    return {"": fechada, **{fim: camadas.escrever(lista) for fim, lista in partes.items()}}


def para_unity(id_, nome):
    """Copia o SVG e, se for novo, cria o .meta com a mesma importação dos símbolos das conquistas."""
    meta = lambda p: p.with_name(p.name + ".meta")
    guid = lambda p: hashlib.md5(f"TribunalZureta/Personagens/{p.relative_to(UNITY.parent)}".encode()).hexdigest()
    destino = UNITY / id_ / nome
    for p in (UNITY, destino.parent):
        if p.exists(): continue
        meta(p).write_text(re.sub(r"guid: \w+", f"guid: {guid(p)}", meta(UNITY.parent / "Conquistas").read_text()))
        p.mkdir()
    if not meta(destino).exists():
        modelo = sorted((UNITY.parent / "Conquistas").glob("*.svg.meta"))[0].read_text()
        meta(destino).write_text(re.sub(r"guid: \w+", f"guid: {guid(destino)}", modelo, count=1))
    shutil.copy(AQUI / id_ / "svg" / nome, destino)


if __name__ == "__main__":
    previa = ""
    for lin, id_ in enumerate(IDS):
        personagem = carregar(id_)
        (AQUI / id_ / "svg").mkdir(exist_ok=True)
        for col, exp in enumerate(personagem.EXPRESSOES):
            for fim, corpo in arquivos_de(id_, personagem.desenhar, exp).items():
                nome = f"{exp}{fim}.svg"
                (AQUI / id_ / "svg" / nome).write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">\n{corpo}\n</svg>\n')
                if "--unity" in sys.argv: para_unity(id_, nome)
            for k, corpo in enumerate(personagem.desenhar(exp, fala) for fala in (False, True)):
                previa += f'<svg x="{(col * 2 + k) * 500}" y="{lin * 550}" width="500" height="550" viewBox="0 0 {W} {H}">{corpo}</svg>'
    alto = len(IDS) * 550
    (AQUI / "previa.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="4000" height="{alto}" viewBox="0 0 4000 {alto}"><rect width="4000" height="{alto}" fill="{VINHO}"/>{previa}</svg>')
    if "--previa" in sys.argv:
        quadros = "".join(f'<img src="file://{AQUI}/{id_}/svg/calmo.svg" style="width:260px">' for id_ in IDS)
        with tempfile.TemporaryDirectory() as tmp:
            html = Path(tmp) / "previa.html"
            html.write_text(f'<body style="margin:0;width:1820px;background:{VINHO};font-size:0">{quadros}')
            subprocess.run(["google-chrome", "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files", f"--user-data-dir={tmp}/perfil", "--window-size=1820,858", f"--screenshot={AQUI / 'previa.png'}", f"file://{html}"], check=True, capture_output=True)
