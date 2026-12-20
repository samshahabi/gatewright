#!/usr/bin/env bash
# Gate 1: alle Tests (Kern und Oberflaechenlogik). Exit Code 0 nur wenn alles gruen ist.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet run -c Release --project sim-core/tests/Gatewright.Core.Tests
dotnet run -c Release --project sim-core/tests/Gatewright.Game.Logic.Tests
