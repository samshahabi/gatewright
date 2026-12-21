#!/usr/bin/env bash
# Kompiliert Kern und Unity Dateien gegen Unity Attrappen (LangVersion 9.0), je ein Lauf fuer Ui und Dorfszene.
# Faengt Tipp und Typfehler ohne Unity. Die echten Unity Signaturen prueft erst der Editor.
set -euo pipefail
cd "$(dirname "$0")/.."
for k in ui village; do
  echo "== $k"
  dotnet build scripts/stub/$k/stub.csproj -c Release -o /tmp/gatewright-stub-$k --nologo -v q 2>&1 | grep -v "^$" | tail -15
done
