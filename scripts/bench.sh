#!/usr/bin/env bash
# Runs the benchmark with every tokenizer (fetching the optional Mistral vocab files first)
# and writes the results into docs/ for the README and the GitHub Pages site.
set -euo pipefail
repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo"
export TOKENVERGISI_VOCAB_DIR="${TOKENVERGISI_VOCAB_DIR:-$repo/.cache/vocab}"

dotnet build src/TokenVergisi.Cli -c Release --nologo -v quiet
cli=(dotnet src/TokenVergisi.Cli/bin/Release/net10.0/tokenvergisi.dll)

if [[ "${SKIP_FETCH:-0}" != "1" ]]; then
  "${cli[@]}" fetch-vocab
fi

"${cli[@]}" bench --out docs "$@"
cp data/corpus/tr-en.tsv docs/tr-en.tsv
