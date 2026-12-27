#!/usr/bin/env bash
# Mede os juízes com a Maritaca, pelo código e pelos textos da pasta em que este arquivo está. Usa a GPU.
#   bash scripts/testes-ia/medir-juizes.sh reacoes  [pasta de saída]   os 17 juízes (e os 3 primeiros): reações e falas
#   bash scripts/testes-ia/medir-juizes.sh dramelio [pasta de saída]   partidas do Dramélio, contando "balde" e "pano"
set -euo pipefail
cd "$(dirname "$0")/../.."
modo=${1:-}; saida=${2:-/tmp/tribunal-zureta-juizes}
[[ $modo == reacoes || $modo == dramelio ]] || { sed -n '2,4p' "scripts/testes-ia/medir-juizes.sh"; exit 2; }
mkdir -p "$saida"; saida=$(realpath "$saida")
# Fora da pasta comum de compilação, para nunca rodar o programa de outra cópia do repositório.
dotnet build scripts/motor -v q -nologo -p:BaseOutputPath="$saida/bin/" -p:BaseIntermediateOutputPath="$saida/obj/" -o "$saida/programa"
t=scripts/testes-ia

medir() { # nome, argumentos do motor
    local nome=$1; shift
    "$saida/programa/motor" "$1" "$2" "$saida/$nome.md" "${@:3}" > "$saida/$nome.log" 2>&1 || { tail -20 "$saida/$nome.log"; exit 1; }
    echo; echo "== $nome ($saida/$nome.md)"
}

if [[ $modo == reacoes ]]; then
    for versao in jogo reacao-linhas reacao-linhas-e-exemplos; do
        candidata=(); [[ $versao == jogo ]] || candidata=(--direcao "$t/candidatas/$versao.json")
        medir "reacoes-$versao" reacoes $t/situacoes-dos-juizes.txt "${candidata[@]}"
        sed -n '/^## Contas/,$p' "$saida/reacoes-$versao.md"
    done
    medir falas reacoes $t/situacoes-dos-juizes.txt --grupo conferencia --rodadas 1
    echo "Leia as falas no arquivo."
else
    for versao in sem-palavras-gastas jogo instrucoes-imagem-nova; do
        candidata=(); [[ $versao == jogo ]] || candidata=(--direcao "$t/candidatas/$versao.json")
        for caso in 02-pombo-aluguel 07-sofa-velocidade; do
            roteiro=pombo; [[ $caso == 02* ]] || roteiro=sofa
            medir "dramelio-$roteiro-$versao" partida $t/partida-do-$roteiro.txt --juiz dramelio-faniquito --caso $caso --rodadas 2 --palavras balde,pano "${candidata[@]}"
            grep -E '^(Repetidas|Procuradas)' "$saida/dramelio-$roteiro-$versao.md"
        done
    done
fi
