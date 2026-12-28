#!/usr/bin/env bash
# Mede as fichas candidatas do item 10 da 1.1.0 (candidatas/fichas/), uma de cada vez. Usa a GPU. Só em português.
#   bash scripts/testes-ia/medir-fichas.sh PASTA base                 os 20 juízes com as fichas do jogo; uma vez só
#   bash scripts/testes-ia/medir-fichas.sh PASTA CANDIDATA[+OUTRA]    o juiz dela; com "+", duas juntas (dubitonio-improviso+dubitonio-volta)
#   bash scripts/testes-ia/medir-fichas.sh PASTA prova CANDIDATA      as frases novas, antes e depois; só no fim, sem voltar a ajustar
# A reação não tem sorteio, e a ficha de um juiz não entra no pedido dos outros: basta medir de novo o juiz que mudou.
set -euo pipefail
cd "$(dirname "$0")/../.."
[[ $# -ge 2 ]] || { sed -n '2,6p' scripts/testes-ia/medir-fichas.sh; exit 2; }
mkdir -p "$1"; saida=$(realpath "$1"); t=scripts/testes-ia
# Fora da pasta comum de compilação, para nunca rodar o programa de outra cópia do repositório.
dotnet build scripts/motor -v q -nologo -p:BaseOutputPath="$saida/bin/" -p:BaseIntermediateOutputPath="$saida/obj/" -o "$saida/programa"

medir() { # nome, arquivo de frases, opções
    local nome=$1 frases=$2; shift 2
    "$saida/programa/motor" reacoes "$t/$frases" "$saida/$nome.md" "$@" > "$saida/$nome.log" 2>&1 || { tail -20 "$saida/$nome.log"; exit 1; }
    echo; echo "== $nome ($saida/$nome.md)"; sed -n '/^## Contas/,$p' "$saida/$nome.md"; grep -F '**ERROU**' "$saida/$nome.md" || true
}
fichas() { local lista=""; for c in ${1//+/ }; do lista+="${lista:+,}$t/candidatas/fichas/$c.json"; done; echo "$lista"; }
juiz() { python3 -c 'import json,sys; print(next(iter(json.load(open(sys.argv[1])))))' "$(fichas "${1%%+*}")"; }

case $2 in
    base) medir base situacoes-dos-juizes.txt ;;
    prova)
        medir "prova-$3-antes" situacoes-dos-juizes-prova.txt --juiz "$(juiz "$3")"
        medir "prova-$3-depois" situacoes-dos-juizes-prova.txt --juiz "$(juiz "$3")" --ficha "$(fichas "$3")" ;;
    *) medir "$2" situacoes-dos-juizes.txt --juiz "$(juiz "$2")" --ficha "$(fichas "$2")" ;;
esac
